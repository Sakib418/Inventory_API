using InventoryAPI.Application.Interfaces;
using InventoryAPI.Domain;
using InventoryAPI.Infrastructure.Identity;
using InventoryAPI.Infrastructure.Persistence;
using InventoryAPI.Infrastructure.Reports;
using InventoryAPI.Infrastructure.Reports.Renderers;
using InventoryAPI.Infrastructure.Repositories;
using InventoryAPI.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryAPI.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<InventoryDbContext>(options =>
               options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

            // Register repositories
            // services.AddScoped<IProductRepository, ProductRepository>();

            // Register other external services
            // services.AddScoped<IEmailService, EmailService>();
            services.AddIdentity<ApplicationUser, IdentityRole<Guid>>()
          .AddEntityFrameworkStores<InventoryDbContext>()
          .AddDefaultTokenProviders();

            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ICompanyRepository, CompanyRepository>();
            services.AddScoped<ICompanyService, CompanyService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IBrandService, BrandService>();
            services.AddScoped<ICustomerService, CustomerService>();
            services.AddScoped<ISupplierService, SupplierService>();
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IPurchaseService, PurchaseService>();


            services.AddScoped<ISalesService, SalesService>();
            services.AddScoped<ISalesReturnService, SalesReturnService>();
            services.AddScoped<IReferenceTypeService, ReferenceTypeService>();
            services.AddScoped<IAccountTransactionService, AccountTransactionService>();
            services.AddScoped<IPaymentLedgerService, PaymentLedgerService>();
            services.AddScoped<IPurchseReturnService, PurchaseReturnService>();
            services.AddScoped<IQuotationService, QuotationService>();
            services.AddScoped<IMenuService, MenuService>();


            services.AddScoped<SqlHelper>();
            services.AddScoped(typeof(IStoredProcedureExecutor<>), typeof(StoredProcedureExecutor<>));
            // 🔹 Reports: generated in-process (Excel/PDF/Word); no report server involved.
            services.AddSingleton<IReportCatalog, ReportCatalog>();
            services.AddSingleton<IReportRenderer, ExcelReportRenderer>();
            services.AddSingleton<IReportRenderer, PdfReportRenderer>();
            services.AddSingleton<IReportRenderer, WordReportRenderer>();
            services.AddScoped<IDocumentExportService, DocumentExportService>();
            return services;
        }
    }
}
