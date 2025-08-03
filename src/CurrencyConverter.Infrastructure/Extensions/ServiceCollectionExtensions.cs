using CurrencyConverter.Core.Interfaces;
using CurrencyConverter.Core.Services;
using CurrencyConverter.Infrastructure.Authentication;
using CurrencyConverter.Infrastructure.Services;
using CurrencyConverter.Infrastructure.Configuration;
using CurrencyConverter.Infrastructure.Factories;
using CurrencyConverter.Infrastructure.Providers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using System.Net;

namespace CurrencyConverter.Infrastructure.Extensions
{
    public static class ServiceCollectionExtensions
    {
 
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<FrankfurterApiOptions>(
                configuration.GetSection(FrankfurterApiOptions.SectionName));
            services.Configure<CacheOptions>(
                configuration.GetSection(CacheOptions.SectionName));
            services.Configure<JwtConfiguration>(
                configuration.GetSection(JwtConfiguration.SectionName));

            FrankfurterApiOptions frankfurterOptions = configuration
                .GetSection(FrankfurterApiOptions.SectionName)
                .Get<FrankfurterApiOptions>() ?? new FrankfurterApiOptions();

            services.AddHttpClient<FrankfurterExchangeRateProvider>(client =>
            {
                client.BaseAddress = new Uri(frankfurterOptions.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(frankfurterOptions.TimeoutSeconds);
                client.DefaultRequestHeaders.Add("User-Agent", "CurrencyConverter/1.0");
            })
            .AddStandardResilienceHandler(options =>
            {
                options.Retry.MaxRetryAttempts = frankfurterOptions.MaxRetryAttempts;
                options.Retry.Delay = TimeSpan.FromMilliseconds(frankfurterOptions.RetryDelayMs);
                options.Retry.BackoffType = Polly.DelayBackoffType.Exponential;
                options.Retry.UseJitter = true;

                options.CircuitBreaker.FailureRatio = (double)frankfurterOptions.CircuitBreakerFailureThreshold / 10.0; // Convert threshold to ratio
                options.CircuitBreaker.MinimumThroughput = frankfurterOptions.CircuitBreakerMinimumThroughput;
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(frankfurterOptions.CircuitBreakerSamplingDurationSeconds);
                options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(frankfurterOptions.CircuitBreakerDurationOfBreakSeconds);

                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(frankfurterOptions.TimeoutSeconds);
            });

            CacheOptions cacheOptions = configuration
                .GetSection(CacheOptions.SectionName)
                .Get<CacheOptions>() ?? new CacheOptions();

            if (cacheOptions.UseRedis && !string.IsNullOrEmpty(cacheOptions.RedisConnectionString))
            {
                services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = cacheOptions.RedisConnectionString;
                });
            }
            else
            {
                services.AddDistributedMemoryCache();
            }

            services.AddScoped<IExchangeRateProvider, FrankfurterExchangeRateProvider>();

            services.AddScoped<IExchangeRateProviderFactory, ExchangeRateProviderFactory>();

            services.AddScoped<IAuthService, FakeAuthService>();

            return services;
        }

        private static bool IsTransientFailure(HttpStatusCode statusCode)
        {
            return statusCode switch
            {
                HttpStatusCode.RequestTimeout => true,
                HttpStatusCode.TooManyRequests => true,
                HttpStatusCode.InternalServerError => true,
                HttpStatusCode.BadGateway => true,
                HttpStatusCode.ServiceUnavailable => true,
                HttpStatusCode.GatewayTimeout => true,
                _ => false
            };
        }
    }
}