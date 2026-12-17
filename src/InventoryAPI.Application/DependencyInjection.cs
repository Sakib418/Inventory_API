using Microsoft.Extensions.DependencyInjection;

namespace InventoryAPI.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            // Application-layer service registrations go here.
            // (MediatR/FluentValidation can be wired in if CQRS/validation is adopted later.)

            return services;
        }
    }
}
