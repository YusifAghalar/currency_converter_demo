using CurrencyConverter.Core.DTOs;
using CurrencyConverter.Core.Models;

namespace CurrencyConverter.Core.Interfaces
{
    /// <summary>
    /// Interface for currency conversion service
    /// </summary>
    public interface ICurrencyConversionService
    {
        /// <summary>
        /// Converts an amount from one currency to another
        /// </summary>
        /// <param name="request">Currency conversion request</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Currency conversion result</returns>
        Task<CurrencyConversionResult> ConvertCurrencyAsync(
            CurrencyConversionRequestDto request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the latest exchange rates for a base currency
        /// </summary>
        /// <param name="baseCurrency">Base currency code</param>
        /// <param name="targetCurrencies">Optional target currencies to filter</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Exchange rates DTO</returns>
        Task<ExchangeRateDto> GetLatestRatesAsync(
            string baseCurrency,
            IEnumerable<string>? targetCurrencies = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets historical exchange rates with pagination
        /// </summary>
        /// <param name="request">Historical rates request</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Paginated historical rates response</returns>
        Task<HistoricalRatesResponseDto> GetHistoricalRatesAsync(
            HistoricalRatesRequestDto request,
            CancellationToken cancellationToken = default);
    }
}