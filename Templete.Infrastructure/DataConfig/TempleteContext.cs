using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Linq.Expressions;
using Templete.Core.Consts;
using Templete.Domain.Entities.Logges;
using Templete.Infrastructure.DataConfig.Interceptors;


namespace Templete.Infrastructure.DataConfig;

public class TempleteContext(DbContextOptions<TempleteContext> options, IServiceProvider serviceProvider, IHttpContextAccessor httpContextAccessor)
    : IdentityDbContext<
    User,
    Role,
    int,
    IdentityUserClaim<int>,
    UserRole,
    IdentityUserLogin<int>,
    IdentityRoleClaim<int>,
    IdentityUserToken<int>>(options)
{
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new OverRideSaveChangesInterceptor(_serviceProvider.GetRequiredService<IHttpContextAccessor>()));

        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        #region Identity Configuration
        builder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
        });

        builder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
        });

        builder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");
            entity.HasKey(ur => new { ur.UserId, ur.RoleId });

            entity.HasOne(ur => ur.User)
                  .WithMany(u => u.UserRoles)
                  .HasForeignKey(ur => ur.UserId);

            entity.HasOne(ur => ur.Role)
                  .WithMany(r => r.UserRoles)
                  .HasForeignKey(ur => ur.RoleId);
        });

        builder.Entity<UserRole>()
            .HasQueryFilter(ur =>
                ur.Role.LastAction != LastActionName.Delete &&
                ur.User.LastAction != LastActionName.Delete);


        builder.Entity<IdentityUserClaim<int>>(entity =>
        {
            entity.ToTable("UserClaims");
        });

        builder.Entity<IdentityRoleClaim<int>>(entity =>
        {
            entity.ToTable("RoleClaims");
        });

        builder.Entity<IdentityUserLogin<int>>(entity =>
        {
            entity.ToTable("UserLogins");
        });

        builder.Entity<IdentityUserToken<int>>(entity =>
        {
            entity.ToTable("UserTokens");
        });
        #endregion

        #region Configuration for EntityBase
        builder.Model.GetEntityTypes()
          .Where(entityType => typeof(EntityBase).IsAssignableFrom(entityType.ClrType))
          .ToList()
          .ForEach(entityType =>
          {
              builder.Entity(entityType.ClrType)
                          .HasIndex(nameof(EntityBase.LastAction));

              builder.Entity(entityType.ClrType).HasQueryFilter(ConvertFilterExpression<EntityBase>(entityType.ClrType));
              builder.Entity(entityType.ClrType)
                .HasOne("CreatedBy")
                .WithMany()
                .HasForeignKey("CreatedUserId")
                .OnDelete(DeleteBehavior.Restrict);

              builder.Entity(entityType.ClrType)
                  .HasOne("ModifiedUser")
                  .WithMany()
                  .HasForeignKey("ModifiedUserId")
                  .OnDelete(DeleteBehavior.Restrict);
          });
        builder.Entity<User>().HasQueryFilter(u => u.LastAction != LastActionName.Delete);
        builder.Entity<Role>().HasQueryFilter(u => u.LastAction != LastActionName.Delete);
        #endregion

        #region Confegration
        builder.Entity<User>()
            .HasOne(u => u.Merchant)
            .WithMany()
            .HasForeignKey(u => u.MerchantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<User>()
            .Ignore(x => x.ModifiedUser);

        builder.Entity<User>()
            .Ignore(x => x.CreatedBy);

        builder.Entity<Wallet>()
             .HasOne(u => u.User)
             .WithOne()
             .HasForeignKey<Wallet>(w => w.UserId)
             .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<OrderFinancial>()
            .HasOne(of => of.Order)
            .WithOne(o => o.OrderFinancial)
            .HasForeignKey<OrderFinancial>(of => of.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ReturnOrderFinancial>()
            .HasOne(of => of.ReturnOrder)
            .WithOne(o => o.ReturnOrderFinancial)
            .HasForeignKey<ReturnOrderFinancial>(of => of.ReturnOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Vehicle>()
            .HasOne(v => v.Delivery)
            .WithOne(u => u.Vehicle)
            .HasForeignKey<Vehicle>(v => v.DeliveryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<DeliveryCashCollection>(entity =>
        {
            entity.HasIndex(entry => entry.DeliveryId);
            entity.HasIndex(entry => new { entry.DeliveryId, entry.CollectionDate })
                .HasFilter("[IsSettled] = 0 AND [SettlementId] IS NULL");
            entity.ToTable(table => table.HasCheckConstraint("CK_DeliveryCashCollection_OneOrder",
                "([OrderId] IS NULL AND [ReturnOrderId] IS NOT NULL) OR ([OrderId] IS NOT NULL AND [ReturnOrderId] IS NULL)"));
        });

        builder.Entity<DeliveryShare>()
            .ToTable(table => table.HasCheckConstraint("CK_DeliveryShare_OneFinancial",
                "([OrderFinancialId] IS NULL AND [ReturnOrderFinancialId] IS NOT NULL) OR ([OrderFinancialId] IS NOT NULL AND [ReturnOrderFinancialId] IS NULL)"));

        builder.Entity<Transaction>(entity =>
        {
            entity.HasIndex(entry => entry.WalletId);
            entity.HasIndex(entry => new { entry.WalletId, entry.CreateDate })
                .HasFilter("[IsSettled] = 0 AND [SettlementId] IS NULL");
        });

        builder.Entity<Wallet>().ToTable(table => table.HasCheckConstraint("CK_Wallet_BalanceDirection",
            "([Balance] = 0 AND [BalanceDirection] = 0) OR ([Balance] > 0 AND [BalanceDirection] IN (1, 2))"));
        builder.Entity<Settlement>().ToTable(table => table.HasCheckConstraint("CK_Settlement_AmountDirection",
            "([TotalAmount] = 0 AND [Direction] = 0) OR ([TotalAmount] > 0 AND [Direction] IN (1, 2))"));
        #endregion

        #region Precision Configuration
        builder.Entity<Area>()
            .Property(x => x.DeliveryPrice)
            .HasPrecision(18, 2);

        builder.Entity<DeliveryAttempt>()
            .Property(x => x.DeliveryPrice)
            .HasPrecision(18, 2);

        builder.Entity<Order>(entity =>
        {
            entity.Property(x => x.DeliveryPrice).HasPrecision(18, 2);
            entity.Property(x => x.OrderPrice).HasPrecision(18, 2);
        });

        builder.Entity<OrderFinancial>(entity =>
        {
            entity.Property(x => x.MerchantShare).HasPrecision(18, 2);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
        });

        builder.Entity<Settlement>()
            .Property(x => x.TotalAmount)
            .HasPrecision(18, 2);

        builder.Entity<Transaction>()
            .Property(x => x.Amount)
            .HasPrecision(18, 2);

        builder.Entity<User>()
            .Property(x => x.DeliveryEarningPerOrder)
            .HasPrecision(18, 2);

        builder.Entity<Wallet>()
            .Property(x => x.Balance)
            .HasPrecision(18, 2);
        #endregion

    }
    private LambdaExpression ConvertFilterExpression<TInterface>(Type type) where TInterface : EntityBase
    {
        var parameter = Expression.Parameter(type, "e");
        var property = Expression.Property(parameter, nameof(EntityBase.LastAction));
        var deletedValue = Expression.Constant(LastActionName.Delete); // assuming LastActionName.Delete is a string constant "D"
        var notDeleted = Expression.NotEqual(property, deletedValue);
        var lambda = Expression.Lambda(notDeleted, parameter);
        return lambda;
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries<EntityBase>();
        var request = _httpContextAccessor.HttpContext;
        var currentUserId = request is null ? 1 : request.User.GetUserId(_httpContextAccessor);

        foreach (var entityEntry in entries)
        {
            if (entityEntry.State == EntityState.Added)
            {
                entityEntry.Property(x => x.CreatedUserId).CurrentValue = currentUserId;
                entityEntry.Property(x => x.CreateDate).CurrentValue = DateTime.Now;

            }
            else if (entityEntry.State == EntityState.Modified)
            {
                entityEntry.Property(x => x.ModifiedUserId).CurrentValue = currentUserId;
                entityEntry.Property(x => x.ModifiedDate).CurrentValue = DateTime.Now;
            }
            else if (entityEntry.State == EntityState.Deleted)
            {
                entityEntry.Property(x => x.ModifiedUserId).CurrentValue = currentUserId;
                entityEntry.Property(x => x.ModifiedDate).CurrentValue = DateTime.Now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }


    public DbSet<ExcptionLog> ExcptionLogs { get; set; }
    public DbSet<RequestLog> RequestLogs { get; set; }
    public DbSet<Area> Areas { get; set; }
    public DbSet<City> Cities { get; set; }
    public DbSet<DeliveryAreaAssignment> DeliveryAreaAssignments { get; set; }
    public DbSet<Governorate> Governorates { get; set; }
    public DbSet<Business> Businesses { get; set; }
    public DbSet<BusinessAssignment> BusinessAssignments { get; set; }
    public DbSet<BusinessField> BusinessFields { get; set; }
    public DbSet<UserBusinessField> UserBusinessFields { get; set; }
    public DbSet<Vehicle> Vehicles { get; set; }
    public DbSet<DeliveryAttempt> DeliveryAttempts { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderFinancial> OrderFinancials { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<OrderStatusHistory> OrderStatusHistories { get; set; }
    public DbSet<OrderTransferHistory> OrderTransferHistories { get; set; }
    public DbSet<ReturnOrder> ReturnOrders { get; set; }
    public DbSet<ReturnOrderItem> ReturnOrderItems { get; set; }
    public DbSet<ReturnOrderAttempt> ReturnOrderAttempts { get; set; }
    public DbSet<ReturnOrderFinancial> ReturnOrderFinancials { get; set; }
    public DbSet<ReturnExchangeItem> ReturnExchangeItems { get; set; }
    public DbSet<ReturnOrderStatusHistory> ReturnOrderStatusHistories { get; set; }
    public DbSet<TransferOrder> TransferOrders { get; set; }
    public DbSet<Settlement> Settlements { get; set; }
    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<Wallet> Wallets { get; set; }
}
