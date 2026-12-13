
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models.AdminManagement;
using System.Security.Claims;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/admin/customers")]
[Authorize(Roles = "Admin")]
public class AdminCustomersController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminCustomersController(AppDbContext db)
    {
        _db = db;
    }

    private int AdminId =>
        int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id) ? id : 0;

     
    // ALL CUSTOMERS
     

    [HttpGet]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] string? search,
        [FromQuery] string? filter,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Users
            .AsNoTracking()
            .Where(u =>
                u.Role == "Customer" &&
                !u.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(u =>
                u.FullName.Contains(search) ||
                u.Email.Contains(search) ||
                (u.CustomerCode != null &&
                 u.CustomerCode.Contains(search)) ||
                (u.PhoneNumber != null &&
                 u.PhoneNumber.Contains(search)));
        }

        if (filter == "active")
            query = query.Where(u => u.IsActive);

        if (filter == "blocked")
            query = query.Where(u => !u.IsActive);

        var total = await query.CountAsync(ct);

        var customers = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.CustomerCode,
                u.PhoneNumber,
                u.ProfileImage,
                u.IsActive,
                u.IsEmailVerified,
                u.CreatedAt,
                u.LastLoginAtUtc,

                TotalOrders = _db.Orders.Count(
                    o => o.UserId == u.Id),

                TotalReviews = _db.CustomerReviews.Count(
                    r => r.UserId == u.Id)
            })
            .ToListAsync(ct);

        return Ok(new
        {
            Total = total,
            Page = page,
            PageSize = pageSize,
            Customers = customers
        });
    }

     
    // CUSTOMER STATISTICS
     

    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics(
        CancellationToken ct)
    {
        var customers = _db.Users
            .AsNoTracking()
            .Where(u =>
                u.Role == "Customer" &&
                !u.IsDeleted);

        var total = await customers.CountAsync(ct);

        var active = await customers
            .CountAsync(u => u.IsActive, ct);

        var blocked = await customers
            .CountAsync(u => !u.IsActive, ct);

        var verified = await customers
            .CountAsync(u => u.IsEmailVerified, ct);

        var newThisMonth = await customers
            .CountAsync(u =>
                u.CreatedAt.Year == DateTime.UtcNow.Year &&
                u.CreatedAt.Month == DateTime.UtcNow.Month, ct);

        return Ok(new
        {
            Total = total,
            Active = active,
            Blocked = blocked,
            Verified = verified,
            NewThisMonth = newThisMonth
        });
    }

     
    // CUSTOMER DETAILS
     

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCustomer(
        int id,
        CancellationToken ct)
    {
        var customer = await _db.Users
            .AsNoTracking()
            .Where(u =>
                u.Id == id &&
                u.Role == "Customer" &&
                !u.IsDeleted)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.CustomerCode,
                u.PhoneNumber,
                u.DateOfBirth,
                u.Gender,
                u.ProfileImage,
                u.IsActive,
                u.IsEmailVerified,
                u.CreatedAt,
                u.UpdatedAtUtc,
                u.LastLoginAtUtc
            })
            .FirstOrDefaultAsync(ct);

        if (customer == null)
            return NotFound(new
            {
                message = "Customer not found."
            });

        var orders = await _db.Orders
            .AsNoTracking()
            .Where(o => o.UserId == id)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.TotalAmount,
                o.Status,
                o.CreatedAtUtc
            })
            .ToListAsync(ct);

        var reviews = await _db.CustomerReviews
            .AsNoTracking()
            .Where(r => r.UserId == id)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new
            {
                r.Id,
                r.ProductId,
                ProductName = _db.Products
                    .Where(p => p.Id == r.ProductId)
                    .Select(p => p.Name)
                    .FirstOrDefault(),
                r.Rating,
                r.Comment,
                r.Status,
                r.CreatedAtUtc
            })
            .ToListAsync(ct);

        var groups = await _db.CustomerGroupMembers
            .AsNoTracking()
            .Where(x => x.UserId == id)
            .Join(
                _db.CustomerGroups,
                member => member.CustomerGroupId,
                group => group.Id,
                (member, group) => new
                {
                    group.Id,
                    group.Name
                })
            .ToListAsync(ct);

        var validOrders = orders.Where(o =>
            o.Status != "Cancelled" &&
            o.Status != "Returned");

        return Ok(new
        {
            Customer = customer,
            TotalOrders = orders.Count,
            TotalSpent = validOrders.Sum(o => o.TotalAmount),
            TotalReviews = reviews.Count,
            Orders = orders,
            Reviews = reviews,
            Groups = groups
        });
    }

    // UPDATE CUSTOMER

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCustomer(
        int id,
        CustomerUpdateRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            return BadRequest(new { message = "Full name is required." });

        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Email is required." });

        var customer = await _db.Users
            .FirstOrDefaultAsync(u =>
                u.Id == id &&
                u.Role == "Customer" &&
                !u.IsDeleted, ct);

        if (customer == null)
            return NotFound(new { message = "Customer not found." });

        var fullName = request.FullName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (fullName.Length < 2 || fullName.Length > 100)
            return BadRequest(new { message = "Full name must be between 2 and 100 characters." });

        if (email.Length > 256)
            return BadRequest(new { message = "Email is too long." });

        if (await _db.Users.AnyAsync(u =>
            u.Id != id &&
            u.Email.ToLower() == email &&
            !u.IsDeleted, ct))
        {
            return Conflict(new { message = "Email is already in use." });
        }

        if (request.DateOfBirth.HasValue &&
            request.DateOfBirth.Value.Date > DateTime.UtcNow.Date)
        {
            return BadRequest(new { message = "Date of birth cannot be in the future." });
        }

        var gender = string.IsNullOrWhiteSpace(request.Gender)
            ? null
            : request.Gender.Trim();

        if (gender != null && gender != "Male" && gender != "Female" && gender != "Other")
            return BadRequest(new { message = "Please select a valid gender." });

        customer.FullName = fullName;
        customer.Email = email;
        customer.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
            ? null
            : request.PhoneNumber.Trim();
        customer.DateOfBirth = request.DateOfBirth?.Date;
        customer.Gender = gender;
        customer.IsActive = request.IsActive;
        customer.UpdatedAtUtc = DateTime.UtcNow;

        AddActivity("Customer Updated", "Customers",
            $"Updated customer {customer.Email}");

        await _db.SaveChangesAsync(ct);

        return Ok(new { message = "Customer information updated successfully." });
    }


    // BLOCK CUSTOMER
     

    [HttpPut("{id:int}/block")]
    public async Task<IActionResult> BlockCustomer(
        int id,
        CancellationToken ct)
    {
        var customer = await _db.Users
            .FirstOrDefaultAsync(u =>
                u.Id == id &&
                u.Role == "Customer" &&
                !u.IsDeleted, ct);

        if (customer == null)
            return NotFound(new
            {
                message = "Customer not found."
            });

        if (!customer.IsActive)
            return Ok(new
            {
                message = "Customer is already blocked."
            });

        customer.IsActive = false;
        customer.UpdatedAtUtc = DateTime.UtcNow;

        AddActivity("Customer Blocked", "Customers",
            $"Blocked customer {customer.Email}");

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Customer blocked successfully."
        });
    }

     
    // UNBLOCK CUSTOMER
     

    [HttpPut("{id:int}/unblock")]
    public async Task<IActionResult> UnblockCustomer(
        int id,
        CancellationToken ct)
    {
        var customer = await _db.Users
            .FirstOrDefaultAsync(u =>
                u.Id == id &&
                u.Role == "Customer" &&
                !u.IsDeleted, ct);

        if (customer == null)
            return NotFound(new
            {
                message = "Customer not found."
            });

        if (customer.IsActive)
            return Ok(new
            {
                message = "Customer is already active."
            });

        customer.IsActive = true;
        customer.UpdatedAtUtc = DateTime.UtcNow;

        AddActivity("Customer Unblocked", "Customers",
            $"Unblocked customer {customer.Email}");

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Customer unblocked successfully."
        });
    }

     
    // CUSTOMER GROUPS
     

    [HttpGet("groups")]
    public async Task<IActionResult> GetGroups(
        CancellationToken ct)
    {
        var groups = await _db.CustomerGroups
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Description,
                x.CreatedAtUtc,

                MemberCount = _db.CustomerGroupMembers.Count(
                    m => m.CustomerGroupId == x.Id)
            })
            .ToListAsync(ct);

        return Ok(groups);
    }

    [HttpPost("groups")]
    public async Task<IActionResult> CreateGroup(
        CustomerGroupRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new
            {
                message = "Group name is required."
            });

        var name = request.Name.Trim();

        if (await _db.CustomerGroups.AnyAsync(
            x => x.Name == name, ct))
        {
            return Conflict(new
            {
                message = "Group name already exists."
            });
        }

        var group = new CustomerGroup
        {
            Name = name,
            Description = request.Description?.Trim() ?? ""
        };

        _db.CustomerGroups.Add(group);

        AddActivity("Customer Group Created", "Customers",
            $"Created group {name}");

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Customer group created.",
            group.Id,
            group.Name
        });
    }

    [HttpPut("groups/{id:int}")]
    public async Task<IActionResult> UpdateGroup(
        int id,
        CustomerGroupRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new
            {
                message = "Group name is required."
            });

        var group = await _db.CustomerGroups
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (group == null)
            return NotFound();

        var name = request.Name.Trim();

        if (await _db.CustomerGroups.AnyAsync(
            x => x.Id != id && x.Name == name, ct))
        {
            return Conflict(new
            {
                message = "Group name already exists."
            });
        }

        group.Name = name;
        group.Description = request.Description?.Trim() ?? "";

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Group updated."
        });
    }

    [HttpDelete("groups/{id:int}")]
    public async Task<IActionResult> DeleteGroup(
        int id,
        CancellationToken ct)
    {
        var group = await _db.CustomerGroups
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (group == null)
            return NotFound();

        _db.CustomerGroups.Remove(group);

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Group deleted."
        });
    }

     
    // ADD CUSTOMER TO GROUP
     

    [HttpPost("groups/{groupId:int}/members")]
    public async Task<IActionResult> AddMember(
        int groupId,
        GroupMemberRequest request,
        CancellationToken ct)
    {
        var groupExists = await _db.CustomerGroups
            .AnyAsync(x => x.Id == groupId, ct);

        if (!groupExists)
            return NotFound(new
            {
                message = "Customer group not found."
            });

        var customerExists = await _db.Users
            .AnyAsync(u =>
                u.Id == request.UserId &&
                u.Role == "Customer" &&
                !u.IsDeleted, ct);

        if (!customerExists)
            return NotFound(new
            {
                message = "Customer not found."
            });

        var exists = await _db.CustomerGroupMembers
            .AnyAsync(x =>
                x.CustomerGroupId == groupId &&
                x.UserId == request.UserId, ct);

        if (exists)
            return Conflict(new
            {
                message = "Customer is already in this group."
            });

        _db.CustomerGroupMembers.Add(new CustomerGroupMember
        {
            CustomerGroupId = groupId,
            UserId = request.UserId
        });

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Customer added to group."
        });
    }

    [HttpDelete("groups/{groupId:int}/members/{userId:int}")]
    public async Task<IActionResult> RemoveMember(
        int groupId,
        int userId,
        CancellationToken ct)
    {
        var member = await _db.CustomerGroupMembers
            .FirstOrDefaultAsync(x =>
                x.CustomerGroupId == groupId &&
                x.UserId == userId, ct);

        if (member == null)
            return NotFound();

        _db.CustomerGroupMembers.Remove(member);

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Customer removed from group."
        });
    }

     
    // ALL CUSTOMER REVIEWS
     

    [HttpGet("reviews")]
    public async Task<IActionResult> GetReviews(
        [FromQuery] string? status,
        CancellationToken ct)
    {
        var query = _db.CustomerReviews
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status);

        var reviews = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                CustomerName = _db.Users
                    .Where(u => u.Id == x.UserId)
                    .Select(u => u.FullName)
                    .FirstOrDefault(),
                x.ProductId,
                ProductName = _db.Products
                    .Where(p => p.Id == x.ProductId)
                    .Select(p => p.Name)
                    .FirstOrDefault(),
                x.Rating,
                x.Comment,
                x.Status,
                x.CreatedAtUtc
            })
            .ToListAsync(ct);

        return Ok(reviews);
    }

     
    // REVIEW MODERATION
     

    [HttpPut("reviews/{id:int}/status")]
    public async Task<IActionResult> UpdateReviewStatus(
        int id,
        ReviewStatusRequest request,
        CancellationToken ct)
    {
        if (request.Status != "Approved" &&
            request.Status != "Rejected")
        {
            return BadRequest(new
            {
                message = "Status must be Approved or Rejected."
            });
        }

        var review = await _db.CustomerReviews
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (review == null)
            return NotFound(new
            {
                message = "Review not found."
            });

        review.Status = request.Status;

        AddActivity("Review Moderated", "Customers",
            $"Review #{review.Id} marked {review.Status}");

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Review status updated.",
            review.Status
        });
    }

    private void AddActivity(
        string action,
        string module,
        string description)
    {
        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = AdminId,
            UserRole = "Admin",
            Action = action,
            Module = module,
            Description = description
        });
    }
}

public class CustomerGroupRequest
{
    public string Name { get; set; } = "";

    public string? Description { get; set; }
}

public class GroupMemberRequest
{
    public int UserId { get; set; }
}

public class ReviewStatusRequest
{
    public string Status { get; set; } = "";
}

public class CustomerUpdateRequest
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public bool IsActive { get; set; } = true;
}
