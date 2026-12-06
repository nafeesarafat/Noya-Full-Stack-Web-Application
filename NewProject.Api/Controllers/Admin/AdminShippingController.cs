
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models.AdminManagement;

namespace NewProject.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/shipping")]
[Authorize(Roles = "Admin")]
public class AdminShippingController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminShippingController(AppDbContext db)
    {
        _db = db;
    }

  
    // SHIPPING METHODS
  

    [HttpGet("methods")]
    public async Task<IActionResult> GetMethods(
        CancellationToken ct)
    {
        var methods = await _db.ShippingMethods
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(ct);

        return Ok(methods);
    }

    [HttpPost("methods")]
    public async Task<IActionResult> CreateMethod(
        ShippingMethodRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        if (request.BaseCharge < 0 ||
            request.EstimatedDeliveryDays < 0)
        {
            return BadRequest(new
            {
                message = "Shipping charge and delivery days cannot be negative."
            });
        }

        var method = new ShippingMethod
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? "",
            BaseCharge = request.BaseCharge,
            EstimatedDeliveryDays =
                request.EstimatedDeliveryDays,
            IsActive = request.IsActive
        };

        _db.ShippingMethods.Add(method);

        await _db.SaveChangesAsync(ct);

        return Ok(method);
    }

    [HttpPut("methods/{id:int}")]
    public async Task<IActionResult> UpdateMethod(
        int id,
        ShippingMethodRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        if (request.BaseCharge < 0 ||
            request.EstimatedDeliveryDays < 0)
        {
            return BadRequest(new
            {
                message = "Invalid shipping charge or delivery days."
            });
        }

        var method = await _db.ShippingMethods
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (method == null)
            return NotFound();

        method.Name = request.Name.Trim();
        method.Description =
            request.Description?.Trim() ?? "";
        method.BaseCharge = request.BaseCharge;
        method.EstimatedDeliveryDays =
            request.EstimatedDeliveryDays;
        method.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);

        return Ok(method);
    }

    // =========================================
    // SHIPPING ZONES
    // =========================================

    [HttpGet("zones")]
    public async Task<IActionResult> GetZones(
        CancellationToken ct)
    {
        var zones = await _db.ShippingZones
            .AsNoTracking()
            .OrderBy(x => x.District)
            .ThenBy(x => x.Area)
            .ToListAsync(ct);

        return Ok(zones);
    }

    [HttpPost("zones")]
    public async Task<IActionResult> CreateZone(
        ShippingZoneRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var zone = new ShippingZone
        {
            Name = request.Name.Trim(),
            District = request.District.Trim(),
            Area = request.Area?.Trim(),
            IsActive = request.IsActive
        };

        _db.ShippingZones.Add(zone);

        await _db.SaveChangesAsync(ct);

        return Ok(zone);
    }

    [HttpPut("zones/{id:int}")]
    public async Task<IActionResult> UpdateZone(
        int id,
        ShippingZoneRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var zone = await _db.ShippingZones
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (zone == null)
            return NotFound();

        zone.Name = request.Name.Trim();
        zone.District = request.District.Trim();
        zone.Area = request.Area?.Trim();
        zone.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);

        return Ok(zone);
    }

    // =========================================
    // DELIVERY CHARGES
    // =========================================

    [HttpGet("charges")]
    public async Task<IActionResult> GetCharges(
        CancellationToken ct)
    {
        var charges = await _db.DeliveryCharges
            .AsNoTracking()
            .Include(x => x.ShippingMethod)
            .Include(x => x.ShippingZone)
            .Select(x => new
            {
                x.Id,
                x.ShippingMethodId,
                ShippingMethod = x.ShippingMethod.Name,
                x.ShippingZoneId,
                ShippingZone = x.ShippingZone.Name,
                x.Charge,
                x.FreeShippingMinimum,
                x.IsActive
            })
            .ToListAsync(ct);

        return Ok(charges);
    }

    [HttpPost("charges")]
    public async Task<IActionResult> CreateCharge(
        DeliveryChargeRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        if (request.Charge < 0 ||
            request.FreeShippingMinimum < 0)
        {
            return BadRequest(new
            {
                message = "Invalid delivery charge."
            });
        }

        var methodExists =
            await _db.ShippingMethods.AnyAsync(
                x => x.Id == request.ShippingMethodId,
                ct);

        var zoneExists =
            await _db.ShippingZones.AnyAsync(
                x => x.Id == request.ShippingZoneId,
                ct);

        if (!methodExists || !zoneExists)
            return BadRequest(new
            {
                message = "Invalid shipping method or zone."
            });

        var duplicate =
            await _db.DeliveryCharges.AnyAsync(
                x =>
                    x.ShippingMethodId ==
                        request.ShippingMethodId &&
                    x.ShippingZoneId ==
                        request.ShippingZoneId,
                ct);

        if (duplicate)
            return Conflict(new
            {
                message = "A charge already exists for this method and zone."
            });

        var charge = new DeliveryCharge
        {
            ShippingMethodId = request.ShippingMethodId,
            ShippingZoneId = request.ShippingZoneId,
            Charge = request.Charge,
            FreeShippingMinimum =
                request.FreeShippingMinimum,
            IsActive = request.IsActive
        };

        _db.DeliveryCharges.Add(charge);

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Delivery charge created.",
            charge.Id
        });
    }


    [HttpPut("charges/{id:int}")]
    public async Task<IActionResult> UpdateCharge(
        int id,
        DeliveryChargeRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        if (request.Charge < 0 ||
            request.FreeShippingMinimum < 0)
        {
            return BadRequest(new
            {
                message = "Invalid delivery charge."
            });
        }

        var charge = await _db.DeliveryCharges
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (charge == null)
            return NotFound();

        // STEP 1: Check shipping method exists
        var methodExists = await _db.ShippingMethods
            .AnyAsync(x => x.Id == request.ShippingMethodId, ct);

        // STEP 2: Check shipping zone exists
        var zoneExists = await _db.ShippingZones
            .AnyAsync(x => x.Id == request.ShippingZoneId, ct);

        // STEP 3: Reject invalid references
        if (!methodExists || !zoneExists)
        {
            return BadRequest(new
            {
                message = "Invalid shipping method or zone."
            });
        }

        // STEP 4: Check duplicate charge
        var duplicate = await _db.DeliveryCharges
            .AnyAsync(x =>
                x.Id != id &&
                x.ShippingMethodId == request.ShippingMethodId &&
                x.ShippingZoneId == request.ShippingZoneId,
                ct);

        if (duplicate)
        {
            return Conflict(new
            {
                message = "A charge already exists for this method and zone."
            });
        }

        // STEP 5: Update existing charge
        charge.ShippingMethodId = request.ShippingMethodId;
        charge.ShippingZoneId = request.ShippingZoneId;
        charge.Charge = request.Charge;
        charge.FreeShippingMinimum = request.FreeShippingMinimum;
        charge.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Delivery charge updated successfully."
        });
    }


    [HttpDelete("charges/{id:int}")]
    public async Task<IActionResult> DeleteCharge(
        int id,
        CancellationToken ct)
    {
        var charge = await _db.DeliveryCharges
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (charge == null)
            return NotFound();

        _db.DeliveryCharges.Remove(charge);

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Delivery charge deleted."
        });
    }
}

// =============================================
// REQUEST DTOs
// =============================================

public class ShippingMethodRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(100)]
    public string Name { get; set; } = "";

    [System.ComponentModel.DataAnnotations.StringLength(500)]
    public string? Description { get; set; }

    public decimal BaseCharge { get; set; }

    public int EstimatedDeliveryDays { get; set; }

    public bool IsActive { get; set; } = true;
}

public class ShippingZoneRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(120)]
    public string Name { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(150)]
    public string District { get; set; } = "";

    [System.ComponentModel.DataAnnotations.StringLength(150)]
    public string? Area { get; set; }

    public bool IsActive { get; set; } = true;
}

public class DeliveryChargeRequest
{
    public int ShippingMethodId { get; set; }

    public int ShippingZoneId { get; set; }

    public decimal Charge { get; set; }

    public decimal? FreeShippingMinimum { get; set; }

    public bool IsActive { get; set; } = true;
}
