
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.DTOs;
using NewProject.Api.Models;
using System.Text.RegularExpressions;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/admin/products")]
[Authorize(Roles = "Admin")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProductsController(AppDbContext db)
    {
        _db = db;
    }

    // =====================================================
    // ADMIN: GET ALL PRODUCTS
    // =====================================================

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminProductResponse>>>
        GetAll(CancellationToken ct)
    {
        var products = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(ct);

        return Ok(products.Select(ToAdminResponse).ToList());
    }

    // =====================================================
    // PUBLIC: GET ACTIVE PRODUCTS
    // =====================================================

    [AllowAnonymous]
    [HttpGet("/api/products")]
    public async Task<ActionResult<IReadOnlyList<ProductResponse>>>
        GetPublicProducts(
            [FromQuery] int? categoryId,
            [FromQuery] int? brandId,
            [FromQuery] string? search,
            [FromQuery] bool? newArrivals,
            CancellationToken ct)
    {
        var query = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Where(p => p.IsActive);

        if (categoryId.HasValue)
        {
            query = query.Where(
                p => p.CategoryId == categoryId.Value);
        }

        if (brandId.HasValue)
        {
            query = query.Where(
                p => p.BrandId == brandId.Value);
        }

        if (newArrivals == true)
        {
            query = query.Where(p => p.IsNewArrival);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();

            query = query.Where(p =>
                p.Name.Contains(term) ||
                p.Description.Contains(term) ||
                p.SKU.Contains(term) ||
                p.Category.Name.Contains(term) ||
                p.Brand.Name.Contains(term));
        }

        var products = await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(ct);

        return Ok(products.Select(ToResponse).ToList());
    }

    // =====================================================
    // PUBLIC: GET SINGLE PRODUCT
    // Increments ViewCount atomically.
    // =====================================================

    [AllowAnonymous]
    [HttpGet("/api/products/{id:int}")]
    public async Task<ActionResult<ProductResponse>>
        GetPublicProductById(
            int id,
            CancellationToken ct)
    {
        var affectedRows = await _db.Products
            .Where(p =>
                p.Id == id &&
                p.IsActive &&
                p.StockQuantity > 0)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    p => p.ViewCount,
                    p => p.ViewCount + 1),
                ct);

        if (affectedRows == 0)
        {
            return NotFound(new MessageResponse
            {
                Message = "Product not found."
            });
        }

        var product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        return Ok(ToResponse(product!));
    }

    // =====================================================
    // ADMIN: GET SINGLE PRODUCT
    // =====================================================

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdminProductResponse>>
        GetById(int id, CancellationToken ct)
    {
        var product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (product is null)
        {
            return NotFound(new MessageResponse
            {
                Message = "Product not found."
            });
        }

        return Ok(ToAdminResponse(product));
    }

    // =====================================================
    // ADMIN: CREATE PRODUCT
    // =====================================================

    [HttpPost]
    public async Task<ActionResult<AdminProductResponse>>
        Create(
            [FromBody] ProductInsertRequest request,
            CancellationToken ct)
    {
        string sku = request.SKU.Trim().ToUpperInvariant();

        string slug = string.IsNullOrWhiteSpace(request.Slug)
            ? GenerateSlug(request.Name)
            : NormalizeSlug(request.Slug);

        if (!await CatalogIsValid(
                request.CategoryId,
                request.BrandId,
                ct))
        {
            return BadRequest(new MessageResponse
            {
                Message = "Select a valid active category and brand."
            });
        }

        if (await _db.Products.AnyAsync(
                p => p.SKU == sku, ct))
        {
            return Conflict(new MessageResponse
            {
                Message = "This SKU already exists."
            });
        }

        if (await _db.Products.AnyAsync(
                p => p.Slug == slug, ct))
        {
            return Conflict(new MessageResponse
            {
                Message = "This product slug already exists."
            });
        }

        if (!PriceConfigurationIsValid(request))
        {
            return BadRequest(new MessageResponse
            {
                Message = "Compare price must be greater than selling price. Cost price cannot exceed selling price."
            });
        }

        var product = new Product
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),

            SKU = sku,
            Slug = slug,

            Price = request.Price,
            CompareAtPrice = request.CompareAtPrice,
            CostPrice = request.CostPrice,

            Weight = request.Weight,
            WarrantyMonths = request.WarrantyMonths,

            StockQuantity = request.StockQuantity,
            MinimumStockLevel = request.MinimumStockLevel,

            IsNewArrival = request.IsNewArrival,

            CategoryId = request.CategoryId,
            BrandId = request.BrandId,

            ImageUrl = request.ImageUrl?.Trim(),
            IsActive = request.IsActive,

            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Products.Add(product);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Conflict(new MessageResponse
            {
                Message = "Unable to create product. Check SKU and slug uniqueness."
            });
        }

        await _db.Entry(product)
            .Reference(p => p.Category)
            .LoadAsync(ct);

        await _db.Entry(product)
            .Reference(p => p.Brand)
            .LoadAsync(ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            ToAdminResponse(product));
    }

    // =====================================================
    // ADMIN: UPDATE PRODUCT
    // =====================================================

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AdminProductResponse>>
        Update(
            int id,
            [FromBody] ProductInsertRequest request,
            CancellationToken ct)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (product is null)
        {
            return NotFound(new MessageResponse
            {
                Message = "Product not found."
            });
        }

        string sku = request.SKU.Trim().ToUpperInvariant();

        string slug = string.IsNullOrWhiteSpace(request.Slug)
            ? GenerateSlug(request.Name)
            : NormalizeSlug(request.Slug);

        if (!await CatalogIsValid(
                request.CategoryId,
                request.BrandId,
                ct))
        {
            return BadRequest(new MessageResponse
            {
                Message = "Select a valid active category and brand."
            });
        }

        if (await _db.Products.AnyAsync(
                p => p.Id != id && p.SKU == sku, ct))
        {
            return Conflict(new MessageResponse
            {
                Message = "This SKU already belongs to another product."
            });
        }

        if (await _db.Products.AnyAsync(
                p => p.Id != id && p.Slug == slug, ct))
        {
            return Conflict(new MessageResponse
            {
                Message = "This slug already belongs to another product."
            });
        }

        if (!PriceConfigurationIsValid(request))
        {
            return BadRequest(new MessageResponse
            {
                Message = "Compare price must be greater than selling price. Cost price cannot exceed selling price."
            });
        }

        product.Name = request.Name.Trim();
        product.Description = request.Description.Trim();

        product.SKU = sku;
        product.Slug = slug;

        product.Price = request.Price;
        product.CompareAtPrice = request.CompareAtPrice;
        product.CostPrice = request.CostPrice;

        product.Weight = request.Weight;
        product.WarrantyMonths = request.WarrantyMonths;

        product.StockQuantity = request.StockQuantity;
        product.MinimumStockLevel = request.MinimumStockLevel;

        product.IsNewArrival = request.IsNewArrival;

        product.CategoryId = request.CategoryId;
        product.BrandId = request.BrandId;

        product.ImageUrl = request.ImageUrl?.Trim();

        product.IsActive = request.IsActive;

        product.UpdatedAtUtc = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Conflict(new MessageResponse
            {
                Message = "Unable to update product. Check SKU and slug uniqueness."
            });
        }

        await _db.Entry(product)
            .Reference(p => p.Category)
            .LoadAsync(ct);

        await _db.Entry(product)
            .Reference(p => p.Brand)
            .LoadAsync(ct);

        return Ok(ToAdminResponse(product));
    }

    // =====================================================
    // ADMIN: DELETE PRODUCT
    // =====================================================

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken ct)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (product is null)
        {
            return NotFound(new MessageResponse
            {
                Message = "Product not found."
            });
        }

        _db.Products.Remove(product);

        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // =====================================================
    // VALIDATION HELPERS
    // =====================================================

    private async Task<bool> CatalogIsValid(
        int categoryId,
        int brandId,
        CancellationToken ct)
    {
        bool categoryExists = await _db.Categories
            .AnyAsync(x =>
                x.Id == categoryId &&
                x.IsActive, ct);

        bool brandExists = await _db.Brands
            .AnyAsync(x =>
                x.Id == brandId &&
                x.IsActive, ct);

        return categoryExists && brandExists;
    }

    private static bool PriceConfigurationIsValid(
    ProductInsertRequest request)
    {
        if (request.CompareAtPrice.HasValue &&
            request.CompareAtPrice.Value <= request.Price)
        {
            return false;
        }

        return true;
    }

    // =====================================================
    // SLUG GENERATOR
    // =====================================================

    private static string GenerateSlug(string value)
    {
        string slug = value.Trim().ToLowerInvariant();

        slug = Regex.Replace(
            slug,
            @"[^a-z0-9]+",
            "-");

        slug = slug.Trim('-');

        if (string.IsNullOrWhiteSpace(slug))
        {
            slug = "product";
        }

        return slug;
    }

    private static string NormalizeSlug(string value)
    {
        string slug = value.Trim().ToLowerInvariant();

        slug = Regex.Replace(
            slug,
            @"[^a-z0-9]+",
            "-");

        return slug.Trim('-');
    }

    // =====================================================
    // RESPONSE MAPPING
    // =====================================================

    private static ProductResponse ToResponse(Product p)
    {
        return new ProductResponse
        {
            Id = p.Id,

            Name = p.Name,
            Description = p.Description,

            SKU = p.SKU,
            Slug = p.Slug,

            Price = p.Price,
            CompareAtPrice = p.CompareAtPrice,
            DiscountPercentage = p.DiscountPercentage,

            Weight = p.Weight,
            WarrantyMonths = p.WarrantyMonths,

            StockQuantity = p.StockQuantity,
            MinimumStockLevel = p.MinimumStockLevel,

            IsNewArrival = p.IsNewArrival,

            ViewCount = p.ViewCount,
            SoldCount = p.SoldCount,

            ImageUrl = p.ImageUrl,

            IsActive = p.IsActive,

            CategoryId = p.CategoryId,
            CategoryName = p.Category?.Name ?? "",

            BrandId = p.BrandId,
            BrandName = p.Brand?.Name ?? "",

            CreatedAtUtc = p.CreatedAtUtc,
            UpdatedAtUtc = p.UpdatedAtUtc
        };
    }

    private static AdminProductResponse ToAdminResponse(
        Product p)
    {
        return new AdminProductResponse
        {
            Id = p.Id,

            Name = p.Name,
            Description = p.Description,

            SKU = p.SKU,
            Slug = p.Slug,

            Price = p.Price,
            CompareAtPrice = p.CompareAtPrice,
            CostPrice = p.CostPrice,
            DiscountPercentage = p.DiscountPercentage,

            Weight = p.Weight,
            WarrantyMonths = p.WarrantyMonths,

            StockQuantity = p.StockQuantity,
            MinimumStockLevel = p.MinimumStockLevel,

            IsNewArrival = p.IsNewArrival,

            ViewCount = p.ViewCount,
            SoldCount = p.SoldCount,

            ImageUrl = p.ImageUrl,

            IsActive = p.IsActive,

            CategoryId = p.CategoryId,
            CategoryName = p.Category?.Name ?? "",

            BrandId = p.BrandId,
            BrandName = p.Brand?.Name ?? "",

            CreatedAtUtc = p.CreatedAtUtc,
            UpdatedAtUtc = p.UpdatedAtUtc
        };
    }
}
