using Microsoft.EntityFrameworkCore;
using NewProject.Api.Models;
using NewProject.Api.Models.AdminManagement;

namespace NewProject.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // CORE
    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();

    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    // SUPPORT
    public DbSet<SupportMessage> SupportMessages => Set<SupportMessage>();
    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<SupportConversation> SupportConversations
    => Set<SupportConversation>();

    public DbSet<SupportChatMessage> SupportChatMessages
        => Set<SupportChatMessage>();
    // USER MANAGEMENT
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    // SHIPPING
    public DbSet<ShippingMethod> ShippingMethods => Set<ShippingMethod>();
    public DbSet<ShippingZone> ShippingZones => Set<ShippingZone>();
    public DbSet<DeliveryCharge> DeliveryCharges => Set<DeliveryCharge>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentEvent> ShipmentEvents => Set<ShipmentEvent>();

    // INVENTORY
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    // CUSTOMERS
    public DbSet<CustomerGroup> CustomerGroups => Set<CustomerGroup>();
    public DbSet<CustomerGroupMember> CustomerGroupMembers => Set<CustomerGroupMember>();
    public DbSet<CustomerReview> CustomerReviews => Set<CustomerReview>();

    // REFUNDS
    public DbSet<RefundRequest> RefundRequests => Set<RefundRequest>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // USER
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.FullName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Email)
                .HasMaxLength(256)
                .IsRequired();

            entity.HasIndex(x => x.Email)
                .IsUnique();

            entity.Property(x => x.PasswordHash)
                .IsRequired();

            entity.Property(x => x.Role)
                .HasMaxLength(20)
                .HasDefaultValue("Customer");

            entity.Property(x => x.CustomerCode)
                .HasMaxLength(20);

            entity.HasIndex(x => x.CustomerCode)
                .IsUnique()
                .HasFilter("[CustomerCode] IS NOT NULL");

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(20);

            entity.Property(x => x.DateOfBirth)
                .HasColumnType("date");

            entity.Property(x => x.IsActive)
                .HasDefaultValue(true);

            entity.Property(x => x.IsDeleted)
                .HasDefaultValue(false);

            entity.Property(x => x.IsEmailVerified)
                .HasDefaultValue(false);

            entity.Property(x => x.FailedLoginAttempts)
                .HasDefaultValue(0);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.Property(x => x.Gender)
                .HasMaxLength(20);

            entity.Property(x => x.ProfileImage)
                .HasMaxLength(500);
        });

        // CATEGORY
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.Name).IsUnique();
        });

        // BRAND
        modelBuilder.Entity<Brand>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.Name).IsUnique();
        });

        // PRODUCT
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(x => x.Id);

            // BASIC INFORMATION
            entity.Property(x => x.Name)
                .HasMaxLength(160)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(2000);

            // IDENTIFICATION
            entity.Property(x => x.SKU)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.SKU)
                .IsUnique();

            entity.Property(x => x.Slug)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasIndex(x => x.Slug)
                .IsUnique();

            // PRICING
            entity.Property(x => x.Price)
                .HasPrecision(18, 2);

            entity.Property(x => x.CompareAtPrice)
                .HasPrecision(18, 2);

            entity.Property(x => x.CostPrice)
                .HasPrecision(18, 2);

            // DiscountPercentage is calculated in C#.
            // It is not stored in the database.

            // PHYSICAL INFORMATION
            entity.Property(x => x.Weight)
                .HasPrecision(10, 3);

            // INVENTORY
            entity.Property(x => x.StockQuantity)
                .IsRequired();

            entity.Property(x => x.MinimumStockLevel)
                .HasDefaultValue(5);

            // PERFORMANCE
            entity.Property(x => x.ViewCount)
                .HasDefaultValue(0L);

            entity.Property(x => x.SoldCount)
                .HasDefaultValue(0L);

            entity.Property(x => x.IsNewArrival)
                .HasDefaultValue(false);

            // IMAGE
            entity.Property(x => x.ImageUrl)
                .HasMaxLength(500);

            // CATEGORY RELATIONSHIP
            entity.HasOne(x => x.Category)
                .WithMany(x => x.Products)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // BRAND RELATIONSHIP
            entity.HasOne(x => x.Brand)
                .WithMany(x => x.Products)
                .HasForeignKey(x => x.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            // USEFUL INDEXES
            entity.HasIndex(x => new
            {
                x.IsActive,
                x.IsNewArrival,
                x.CreatedAtUtc
            });

            entity.HasIndex(x => new
            {
                x.IsActive,
                x.StockQuantity
            });
        });

        // CART
        modelBuilder.Entity<Cart>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.UserId)
                .IsUnique();

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // CART ITEM
        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new
            {
                x.CartId,
                x.ProductId
            }).IsUnique();

            entity.HasOne(x => x.Cart)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.CartId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ORDER
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.OrderNumber)
                .IsUnique();

            entity.Property(x => x.TotalAmount)
                .HasPrecision(18, 2);

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ORDER ITEM
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.ProductName)
                .HasMaxLength(160)
                .IsRequired();

            entity.Property(x => x.UnitPrice)
                .HasPrecision(18, 2);

            entity.Property(x => x.Subtotal)
                .HasPrecision(18, 2);

            entity.HasOne(x => x.Order)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // SUPPORT MESSAGES
        modelBuilder.Entity<SupportMessage>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.CreatedAtUtc);

            entity.Property(x => x.Type)
                .HasDefaultValue("Contact");

            entity.Property(x => x.Status)
                .HasDefaultValue("New");
        });

        // SUPPORT CONVERSATIONS
        modelBuilder.Entity<SupportConversation>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.CustomerId)
                .IsUnique();

            entity.HasIndex(x => x.UpdatedAtUtc);

            entity.Property(x => x.Subject)
                .HasMaxLength(150);

            entity.Property(x => x.Status)
                .HasMaxLength(30)
                .HasDefaultValue("New");

            entity.HasOne(x => x.Customer)
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Messages)
                .WithOne(x => x.Conversation)
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // SUPPORT CHAT MESSAGES
        modelBuilder.Entity<SupportChatMessage>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new
            {
                x.ConversationId,
                x.SentAtUtc
            });

            entity.Property(x => x.SenderRole)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.Content)
                .HasMaxLength(4000)
                .IsRequired();

            entity.HasOne(x => x.Sender)
                .WithMany()
                .HasForeignKey(x => x.SenderUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        // NOTIFICATIONS
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.UserId, x.IsRead });
            entity.HasIndex(x => x.CreatedAtUtc);
        });

        // ROLE PERMISSIONS
        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new
            {
                x.RoleName,
                x.PermissionKey
            }).IsUnique();
        });

        // ACTIVITY LOGS
        modelBuilder.Entity<ActivityLog>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.CreatedAtUtc);
            entity.HasIndex(x => x.UserId);

            entity.Property(x => x.Description)
                .HasMaxLength(1000);
        });

        // SHIPPING METHODS
        modelBuilder.Entity<ShippingMethod>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.BaseCharge)
                .HasPrecision(18, 2);
        });

        // SHIPPING ZONES
        modelBuilder.Entity<ShippingZone>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.District, x.Area });
        });

        // DELIVERY CHARGES
        modelBuilder.Entity<DeliveryCharge>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Charge)
                .HasPrecision(18, 2);

            entity.Property(x => x.FreeShippingMinimum)
                .HasPrecision(18, 2);

            entity.HasOne(x => x.ShippingMethod)
                .WithMany()
                .HasForeignKey(x => x.ShippingMethodId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ShippingZone)
                .WithMany()
                .HasForeignKey(x => x.ShippingZoneId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.ShippingMethodId,
                x.ShippingZoneId
            }).IsUnique();
        });

        // SHIPMENTS
        modelBuilder.Entity<Shipment>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.OrderId)
                .IsUnique();

            entity.HasIndex(x => x.TrackingNumber)
                .IsUnique();

            entity.Property(x => x.TrackingNumber)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ShippingMethod>()
                .WithMany()
                .HasForeignKey(x => x.ShippingMethodId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // STOCK MOVEMENTS
        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasOne<Product>()
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.CreatedAtUtc);
            entity.HasIndex(x => x.ProductId);
        });

        // CUSTOMER GROUPS
        modelBuilder.Entity<CustomerGroup>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Name).IsUnique();
        });

        // CUSTOMER GROUP MEMBERS
        modelBuilder.Entity<CustomerGroupMember>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new
            {
                x.CustomerGroupId,
                x.UserId
            }).IsUnique();

            entity.HasOne<CustomerGroup>()
                .WithMany()
                .HasForeignKey(x => x.CustomerGroupId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // CUSTOMER REVIEWS
        modelBuilder.Entity<CustomerReview>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasCheckConstraint(
                "CK_CustomerReviews_Rating",
                "[Rating] >= 1 AND [Rating] <= 5");

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Product>()
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.CreatedAtUtc);
        });

        // REFUND REQUESTS
        modelBuilder.Entity<RefundRequest>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Amount)
                .HasPrecision(18, 2);

            entity.HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.Status);
        });

        // SHIPMENT EVENTS
        modelBuilder.Entity<ShipmentEvent>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasOne(x => x.Shipment)
                .WithMany()
                .HasForeignKey(x => x.ShipmentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new
            {
                x.ShipmentId,
                x.CreatedAtUtc
            });



        });
    }
}