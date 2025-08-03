using CurrencyConverter.Core.Constants;
using CurrencyConverter.Core.DTOs;
using CurrencyConverter.Core.Exceptions;
using CurrencyConverter.Core.Interfaces;
using CurrencyConverter.Core.Models;
using Microsoft.Extensions.Logging;

namespace CurrencyConverter.Core.Services;

public class CurrencyConversionService : ICurrencyConversionService
{
    private readonly IExchangeRateProviderFactory _exchangeRateProviderFactory;
    private readonly ILogger<CurrencyConversionService> _logger;

    private static readonly Action<ILogger, string, string, Exception?> LogConversionStarted =
        LoggerMessage.Define<string, string>(
            LogLevel.Information,
            new EventId(1, nameof(ConvertCurrencyAsync)),
            "Starting currency conversion from {FromCurrency} to {ToCurrency}");

    private static readonly Action<ILogger, string, Exception?> LogUnsupportedCurrency =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            new EventId(2, nameof(ConvertCurrencyAsync)),
            "Unsupported currency: {Currency}");

    private static readonly Action<ILogger, string, string, decimal, decimal, Exception?> LogConversionCompleted =
        LoggerMessage.Define<string, string, decimal, decimal>(
            LogLevel.Information,
            new EventId(3, nameof(ConvertCurrencyAsync)),
            "Converted {FromCurrency} to {ToCurrency}: {Amount} -> {ConvertedAmount}");

    private static readonly Action<ILogger, Exception> LogConversionError =
        LoggerMessage.Define(
            LogLevel.Error,
            new EventId(4, nameof(ConvertCurrencyAsync)),
            "Error during currency conversion");

    private static readonly Action<ILogger, string, DateTime, DateTime, Exception?> LogHistoricalRatesRequest =
        LoggerMessage.Define<string, DateTime, DateTime>(
            LogLevel.Information,
            new EventId(5, nameof(GetHistoricalRatesAsync)),
            "Retrieving historical rates for {BaseCurrency} from {StartDate:yyyy-MM-dd} to {EndDate:yyyy-MM-dd}");

    public CurrencyConversionService(
        IExchangeRateProviderFactory exchangeRateProviderFactory,
        ILogger<CurrencyConversionService> logger)
    {
        _exchangeRateProviderFactory = exchangeRateProviderFactory;
        _logger = logger;
    }

    public async Task<CurrencyConversionResult> ConvertCurrencyAsync(
        CurrencyConversionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        // Validate currencies are supported
        ValidateCurrencySupported(request.FromCurrency);
        ValidateCurrencySupported(request.ToCurrency);

        if (request.FromCurrency == request.ToCurrency)
        {
            return new CurrencyConversionResult
            {
                FromCurrency = request.FromCurrency,
                ToCurrency = request.ToCurrency,
                OriginalAmount = request.Amount,
                ConvertedAmount = request.Amount,
                ExchangeRate = 1m,
                ConversionDate = DateTime.UtcNow,
                Provider = "Internal"
            };
        }

        try
        {
            LogConversionStarted(_logger, request.FromCurrency, request.ToCurrency, null);

            IExchangeRateProvider provider = _exchangeRateProviderFactory.GetDefaultProvider();
            ExchangeRate rate = await provider.GetExchangeRateAsync(request.FromCurrency, request.ToCurrency, cancellationToken);
            
            decimal convertedAmount = request.Amount * rate.Rate;

            CurrencyConversionResult result = new()
            {
                FromCurrency = request.FromCurrency,
                ToCurrency = request.ToCurrency,
                OriginalAmount = request.Amount,
                ConvertedAmount = convertedAmount,
                ExchangeRate = rate.Rate,
                ConversionDate = DateTime.UtcNow,
                Provider = rate.Provider
            };

            LogConversionCompleted(_logger, request.FromCurrency, request.ToCurrency, request.Amount, convertedAmount, null);

            return result;
        }
        catch (UnsupportedCurrencyException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogConversionError(_logger, ex);
            throw;
        }
    }

    public async Task<ExchangeRateDto> GetLatestRatesAsync(
        string baseCurrency,
        IEnumerable<string>? targetCurrencies = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(baseCurrency);
        
        ValidateCurrencySupported(baseCurrency);
        
        if (targetCurrencies != null)
        {
            foreach (string targetCurrency in targetCurrencies)
            {
                ValidateCurrencySupported(targetCurrency);
            }
        }

        try
        {
            IExchangeRateProvider provider = _exchangeRateProviderFactory.GetDefaultProvider();
            IEnumerable<ExchangeRate> rates = await provider.GetLatestRatesAsync(baseCurrency, targetCurrencies, cancellationToken);
            List<ExchangeRate> ratesList = rates.ToList();

            if (ratesList.Count == 0)
            {
                LogUnsupportedCurrency(_logger, baseCurrency, null);
                throw new UnsupportedCurrencyException(baseCurrency);
            }

            ExchangeRate firstRate = ratesList.First();
            return new ExchangeRateDto
            {
                BaseCurrency = baseCurrency,
                Date = firstRate.Timestamp,
                Provider = firstRate.Provider,
                Rates = ratesList.ToDictionary(r => r.TargetCurrency, r => r.Rate)
            };
        }
        catch (Exception ex)
        {
            LogConversionError(_logger, ex);
            throw;
        }
    }

    public async Task<HistoricalRatesResponseDto> GetHistoricalRatesAsync(
        HistoricalRatesRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrEmpty(request.BaseCurrency);
        
        ValidateCurrencySupported(request.BaseCurrency);
        
        if (request.Currencies != null && request.Currencies.Count > 0)
        {
            foreach (string currency in request.Currencies)
            {
                ValidateCurrencySupported(currency);
            }
        }

        if (request.StartDate > request.EndDate)
        {
            throw new ArgumentException("Start date must be before or equal to end date");
        }

        if (request.StartDate > DateTime.UtcNow || request.EndDate > DateTime.UtcNow)
        {
            throw new ArgumentException("Cannot request future dates");
        }

        TimeSpan dateDifference = request.EndDate - request.StartDate;
        if (dateDifference.TotalDays > 365)
        {
            throw new ArgumentException("Date range cannot exceed 365 days");
        }

        if (request.Page < 1)
        {
            throw new ArgumentException("Page must be greater than 0");
        }

        if (request.PageSize < 1 || request.PageSize > 100)
        {
            throw new ArgumentException("Page size must be between 1 and 100");
        }

        try
        {
            LogHistoricalRatesRequest(_logger, request.BaseCurrency, request.StartDate, request.EndDate, null);

            IExchangeRateProvider provider = _exchangeRateProviderFactory.GetDefaultProvider();
            IEnumerable<ExchangeRate> rates = await provider.GetHistoricalRatesAsync(
                request.BaseCurrency,
                request.StartDate,
                request.EndDate,
                request.Currencies,
                cancellationToken);

            List<ExchangeRate> ratesList = rates.ToList();
            Dictionary<DateTime, Dictionary<string, decimal>> ratesByDate = ratesList
                .GroupBy(r => r.Timestamp.Date)
                .ToDictionary(
                    g => g.Key,
                    g => g.ToDictionary(r => r.TargetCurrency, r => r.Rate)
                );

            int totalCount = ratesByDate.Count;
            int totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);
            int skip = (request.Page - 1) * request.PageSize;

            Dictionary<DateTime, Dictionary<string, decimal>> paginatedRates = ratesByDate
                .OrderBy(kvp => kvp.Key)
                .Skip(skip)
                .Take(request.PageSize)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            return new HistoricalRatesResponseDto
            {
                BaseCurrency = request.BaseCurrency,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                Rates = paginatedRates,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                HasNext = request.Page < totalPages,
                HasPrevious = request.Page > 1,
                Provider = ratesList.FirstOrDefault()?.Provider ?? "Unknown"
            };
        }
        catch (Exception ex)
        {
            LogConversionError(_logger, ex);
            throw;
        }
    }

    private static void ValidateCurrencySupported(string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            return; // Let other validators handle null/empty validation
        }

        if (CurrencyConstants.UnsupportedCurrencies.Contains(currencyCode))
        {
            throw new UnsupportedCurrencyException(currencyCode);
        }
    }
}