using InventoryAPI.Domain.Entities;
using InventoryAPI.Infrastructure.Identity;
using InventoryAPI.Infrastructure.Persistence.Configurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Infrastructure.Persistence
{
    /// <summary>
    /// The application's single EF Core context. Every mapping lives in an
    /// <see cref="Microsoft.EntityFrameworkCore.IEntityTypeConfiguration{TEntity}"/> under
    /// <c>Persistence/Configurations</c>, including the keyless types used to materialise
    /// stored-procedure result sets.
    /// </summary>
    public class InventoryDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
    {
        public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
            : base(options)
        {
        }

        public DbSet<Company> Companies => Set<Company>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<CategoryHistory> CategoryHistories => Set<CategoryHistory>();
        public DbSet<Brand> Brands => Set<Brand>();
        public DbSet<Product> Products => Set<Product>();

        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();

        public DbSet<Purchase> Purchases => Set<Purchase>();
        public DbSet<PurchaseDetail> PurchaseDetails => Set<PurchaseDetail>();
        public DbSet<PurchaseReturn> PurchaseReturns => Set<PurchaseReturn>();
        public DbSet<PurchaseReturnDetail> PurchaseReturnDetails => Set<PurchaseReturnDetail>();

        public DbSet<Sale> Sales => Set<Sale>();
        public DbSet<SaleDetail> SaleDetails => Set<SaleDetail>();
        public DbSet<SalesWiseGRNDetail> SalesWiseGRNDetails => Set<SalesWiseGRNDetail>();
        public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
        public DbSet<SalesReturnDetail> SalesReturnDetails => Set<SalesReturnDetail>();

        public DbSet<QuotationHeader> QuotationHeaders => Set<QuotationHeader>();
        public DbSet<QuotationDetail> QuotationDetails => Set<QuotationDetail>();

        public DbSet<AccountTransaction> AccountTransactions => Set<AccountTransaction>();
        public DbSet<DocumentVoucher> DocumentVouchers => Set<DocumentVoucher>();
        public DbSet<GeneralLedger> GeneralLedgers => Set<GeneralLedger>();
        public DbSet<ReferenceType> ReferenceTypes => Set<ReferenceType>();

        public DbSet<Menu> Menus => Set<Menu>();
        public DbSet<MenuRole> MenuRoles => Set<MenuRole>();

        /// <summary>
        /// Money defaults to <c>decimal(18,2)</c>, matching the database. Individual properties
        /// still override this (the ledger opening balance and the customer credit limit do).
        /// Without a default EF picks its own and warns for every decimal in the model.
        /// </summary>
        protected override void ConfigureConventions(ModelConfigurationBuilder builder)
        {
            builder.Properties<decimal>().HavePrecision(18, 2);
            builder.Properties<decimal?>().HavePrecision(18, 2);
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity's own configuration must be applied first, or ours would be overwritten.
            base.OnModelCreating(builder);

            builder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);

            SpResultTypes.Apply(builder);
        }
    }
}
