using CurrencyConverter.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace CurrencyConverter.Infrastructure.Factories
{
    public class ExchangeRateProviderFactory : IExchangeRateProviderFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ExchangeRateProviderFactory> _logger;
        private readonly Dictionary<string, Type> _providerTypes;
        
        public ExchangeRateProviderFactory(
            IServiceProvider serviceProvider,
            ILogger<ExchangeRateProviderFactory> logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            _providerTypes = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
            RegisterProviders();
        }
        
        public IExchangeRateProvider CreateProvider(string providerName)
        {
            if (string.IsNullOrWhiteSpace(providerName))
            {
                throw new ArgumentException("Provider name cannot be null or empty", nameof(providerName));
            }

            if (!_providerTypes.TryGetValue(providerName, out Type? providerType))
            {
                _logger.LogError("Unknown provider requested: {ProviderName}. Available providers: {AvailableProviders}",
                    providerName, string.Join(", ", GetAvailableProviders()));
                throw new NotSupportedException($"Provider '{providerName}' is not supported. Available providers: {string.Join(", ", GetAvailableProviders())}");
            }

            try
            {
                IExchangeRateProvider? provider = _serviceProvider.GetService(providerType) as IExchangeRateProvider;
                if (provider == null)
                {
                    _logger.LogError("Failed to create provider {ProviderName} - service not registered properly", providerName);
                    throw new InvalidOperationException($"Provider '{providerName}' is not properly registered in DI container");
                }

                _logger.LogDebug("Successfully created provider: {ProviderName}", providerName);
                return provider;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating provider {ProviderName}", providerName);
                throw new InvalidOperationException($"Failed to create provider '{providerName}'", ex);
            }
        }
        
        public IExchangeRateProvider GetDefaultProvider()
        {
            const string defaultProviderName = "Frankfurter";

            _logger.LogDebug("Getting default provider: {DefaultProvider}", defaultProviderName);
            return CreateProvider(defaultProviderName);
        }
        
        public IEnumerable<string> GetAvailableProviders()
        {
            return _providerTypes.Keys;
        }

        private void RegisterProviders()
        {
            _providerTypes["Frankfurter"] = typeof(Providers.FrankfurterExchangeRateProvider);

            _logger.LogInformation("Registered {Count} exchange rate providers: {Providers}",
                _providerTypes.Count, string.Join(", ", _providerTypes.Keys));
        }
    }
}