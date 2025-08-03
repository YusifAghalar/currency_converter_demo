using CurrencyConverter.Core.Models;

namespace CurrencyConverter.Core.Interfaces
{
    /// <summary>
    /// Interface for exchange rate providers
    /// </summary>
    public interface IExchangeRateProvider
    {
        /// <summary>
        /// Gets the provider name
        /// </summary>
        string ProviderName { get; }

        /// <summary>
        /// Gets the latest exchange rates for a base currency
        /// </summary>
        /// <param name="baseCurrency">The base currency code</param>
        /// <param name="targetCurrencies">Optional list of target currencies to filter</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>List of exchange rates</returns>
        Task<IEnumerable<ExchangeRate>> GetLatestRatesAsync(
            string baseCurrency,
            IEnumerable<string>? targetCurrencies = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets historical exchange rates for a date range
        /// </summary>
        /// <param name="baseCurrency">The base currency code</param>
        /// <param name="startDate">Start date</param>
        /// <param name="endDate">End date</param>
        /// <param name="targetCurrencies">Optional list of target currencies to filter</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>List of historical exchange rates</returns>
        Task<IEnumerable<ExchangeRate>> GetHistoricalRatesAsync(
            string baseCurrency,
            DateTime startDate,
            DateTime endDate,
            IEnumerable<string>? targetCurrencies = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the exchange rate between two currencies
        /// </summary>
        /// <param name="fromCurrency">Source currency code</param>
        /// <param name="toCurrency">Target currency code</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Exchange rate</returns>
        Task<ExchangeRate> GetExchangeRateAsync(
            string fromCurrency,
            string toCurrency,
            CancellationToken cancellationToken = default);
    }
}