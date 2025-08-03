using CurrencyConverter.Core.Interfaces;
using CurrencyConverter.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CurrencyConverter.Core.Extensions
{
    /// <summary>
    /// Extension methods for IServiceCollection to register core services
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Adds core business services to the service collection
        /// </summary>
        public static IServiceCollection AddCoreServices(this IServiceCollection services)
        {
            // Register business services
            services.AddScoped<ICurrencyConversionService, CurrencyConversionService>();

            return services;
        }
    }
}