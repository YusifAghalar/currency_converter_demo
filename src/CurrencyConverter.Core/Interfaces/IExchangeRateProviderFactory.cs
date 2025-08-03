namespace CurrencyConverter.Core.Interfaces
{
    /// <summary>
    /// Factory interface for creating exchange rate providers
    /// </summary>
    public interface IExchangeRateProviderFactory
    {
        /// <summary>
        /// Creates an exchange rate provider based on the provider name
        /// </summary>
        /// <param name="providerName">The name of the provider to create</param>
        /// <returns>Exchange rate provider instance</returns>
        IExchangeRateProvider CreateProvider(string providerName);

        /// <summary>
        /// Gets the default exchange rate provider
        /// </summary>
        /// <returns>Default exchange rate provider instance</returns>
        IExchangeRateProvider GetDefaultProvider();

        /// <summary>
        /// Gets all available provider names
        /// </summary>
        /// <returns>List of available provider names</returns>
        IEnumerable<string> GetAvailableProviders();
    }
}