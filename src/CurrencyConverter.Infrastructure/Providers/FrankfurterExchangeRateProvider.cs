using System.Globalization;
using System.Text.Json;
using CurrencyConverter.Core.Exceptions;
using CurrencyConverter.Core.Interfaces;
using CurrencyConverter.Core.Models;
using CurrencyConverter.Infrastructure.Configuration;
using CurrencyConverter.Infrastructure.Models;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CurrencyConverter.Infrastructure.Providers;

public class FrankfurterExchangeRateProvider : IExchangeRateProvider
{
    private readonly HttpClient _httpClient;
    private readonly IDistributedCache _cache;
    private readonly ILogger<FrankfurterExchangeRateProvider> _logger;
    private readonly CacheOptions _cacheOptions;
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly Action<ILogger, string, Exception?> LogDebugRequest =
        LoggerMessage.Define<string>(
            LogLevel.Debug,
            new EventId(1, nameof(GetLatestRatesAsync)),
            "Making request to {Url}");

    private static readonly Action<ILogger, string, Exception?> LogInformationRates =
        LoggerMessage.Define<string>(
            LogLevel.Information,
            new EventId(2, nameof(GetLatestRatesAsync)),
            "Retrieved rates for {BaseCurrency}");

    private static readonly Action<ILogger, Exception> LogError =
        LoggerMessage.Define(
            LogLevel.Error,
            new EventId(3, nameof(GetLatestRatesAsync)),
            "Error retrieving exchange rates");

    public string ProviderName => "Frankfurter";

    public FrankfurterExchangeRateProvider(
        HttpClient httpClient,
        IDistributedCache cache,
        ILogger<FrankfurterExchangeRateProvider> logger,
        IOptions<CacheOptions> cacheOptions)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
        _cacheOptions = cacheOptions.Value;
    }

    public async Task<IEnumerable<ExchangeRate>> GetLatestRatesAsync(
        string baseCurrency,
        IEnumerable<string>? targetCurrencies = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(baseCurrency);
        baseCurrency = baseCurrency.ToUpperInvariant();

        string cacheKey = GenerateCacheKey("latest", baseCurrency);
        byte[]? cachedData = await _cache.GetAsync(cacheKey, cancellationToken);

        if (cachedData != null)
        {
            try
            {
                List<ExchangeRate>? cachedRates = JsonSerializer.Deserialize<List<ExchangeRate>>(cachedData, JsonOptions);
                if (cachedRates != null)
                {
                    LogInformationRates(_logger, baseCurrency, null);
                    return FilterRates(cachedRates, targetCurrencies);
                }
            }
            catch (JsonException ex)
            {
                LogError(_logger, ex);
            }
        }

        string url = BuildLatestRatesUrl(baseCurrency);
        LogDebugRequest(_logger, url, null);

        try
        {
            HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken);
            await EnsureSuccessStatusCodeAsync(response);

            string content = await response.Content.ReadAsStringAsync(cancellationToken);
            FrankfurterApiResponse? apiResponse = JsonSerializer.Deserialize<FrankfurterApiResponse>(content, JsonOptions);

            if (apiResponse == null)
            {
                throw new ExchangeRateNotFoundException("Failed to deserialize API response");
            }

            List<ExchangeRate> result = ConvertToExchangeRates(apiResponse);
            await CacheResultAsync(cacheKey, result, cancellationToken);

            LogInformationRates(_logger, baseCurrency, null);
            return FilterRates(result, targetCurrencies);
        }
        catch (HttpRequestException ex)
        {
            LogError(_logger, ex);
            throw new ExchangeRateNotFoundException("Failed to retrieve exchange rates", ex);
        }
        catch (JsonException ex)
        {
            LogError(_logger, ex);
            throw new ExchangeRateNotFoundException("Failed to parse exchange rates", ex);
        }
        catch (Exception ex)
        {
            LogError(_logger, ex);
            throw;
        }
    }

    public async Task<ExchangeRate> GetExchangeRateAsync(
        string fromCurrency,
        string toCurrency,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<ExchangeRate> rates = await GetLatestRatesAsync(fromCurrency, [toCurrency], cancellationToken);
        var rate = rates.FirstOrDefault();

        if (rate == null)
        {
            throw new ExchangeRateNotFoundException($"Exchange rate not found for {fromCurrency} to {toCurrency}");
        }

        return rate;
    }

    public async Task<IEnumerable<ExchangeRate>> GetHistoricalRatesAsync(
        string baseCurrency,
        DateTime startDate,
        DateTime endDate,
        IEnumerable<string>? symbols = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(baseCurrency);
        baseCurrency = baseCurrency.ToUpperInvariant();

        List<string>? symbolsList = symbols?.Select(s => s.ToUpperInvariant()).ToList();
        string cacheKey = GenerateCacheKey("historical", baseCurrency, symbolsList, startDate, endDate);
        byte[]? cachedData = await _cache.GetAsync(cacheKey, cancellationToken);

        if (cachedData != null)
        {
            try
            {
                List<ExchangeRate>? cachedRates = JsonSerializer.Deserialize<List<ExchangeRate>>(cachedData, JsonOptions);
                if (cachedRates != null)
                {
                    LogInformationRates(_logger, baseCurrency, null);
                    return FilterRates(cachedRates, symbols);
                }
            }
            catch (JsonException ex)
            {
                LogError(_logger, ex);
            }
        }

        string url = BuildHistoricalRatesUrl(baseCurrency, startDate, endDate, symbolsList);
        LogDebugRequest(_logger, url, null);

        try
        {
            HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken);
            await EnsureSuccessStatusCodeAsync(response);

            string content = await response.Content.ReadAsStringAsync(cancellationToken);
            FrankfurterHistoricalApiResponse? apiResponse = JsonSerializer.Deserialize<FrankfurterHistoricalApiResponse>(content, JsonOptions);

            if (apiResponse == null)
            {
                throw new ExchangeRateNotFoundException("Failed to deserialize API response");
            }

            List<ExchangeRate> result = ConvertHistoricalToExchangeRates(apiResponse);
            await CacheResultAsync(cacheKey, result, cancellationToken);

            LogInformationRates(_logger, baseCurrency, null);
            return FilterRates(result, symbols);
        }
        catch (HttpRequestException ex)
        {
            LogError(_logger, ex);
            throw new ExchangeRateNotFoundException("Failed to retrieve historical exchange rates", ex);
        }
        catch (JsonException ex)
        {
            LogError(_logger, ex);
            throw new ExchangeRateNotFoundException("Failed to parse historical exchange rates", ex);
        }
        catch (Exception ex)
        {
            LogError(_logger, ex);
            throw;
        }
    }

    private static string BuildLatestRatesUrl(string baseCurrency)
    {
        return $"latest?from={baseCurrency}";
    }

    private static string BuildHistoricalRatesUrl(
        string baseCurrency,
        DateTime startDate,
        DateTime endDate,
        IEnumerable<string>? symbols = null)
    {
        string url = $"{startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}..{endDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}?from={baseCurrency}";

        if (symbols != null && symbols.Any())
        {
            url += $"&to={string.Join(",", symbols)}";
        }

        return url;
    }

    private static string GenerateCacheKey(
        string type,
        string baseCurrency,
        IEnumerable<string>? symbols = null,
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        string key = $"frankfurter:{type}:{baseCurrency.ToUpperInvariant()}";

        if (symbols != null && symbols.Any())
        {
            key += $":{string.Join(",", symbols.Select(s => s.ToUpperInvariant()))}";
        }

        if (startDate.HasValue)
        {
            key += $":{startDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
        }

        if (endDate.HasValue)
        {
            key += $":{endDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
        }

        return key;
    }

    private List<ExchangeRate> ConvertToExchangeRates(FrankfurterApiResponse response)
    {
        return response.Rates.Select(rate => new ExchangeRate
        {
            BaseCurrency = response.Base,
            TargetCurrency = rate.Key,
            Rate = rate.Value,
            Timestamp = response.Date,
            Provider = ProviderName
        }).ToList();
    }

    private List<ExchangeRate> ConvertHistoricalToExchangeRates(FrankfurterHistoricalApiResponse response)
    {
        var result = new List<ExchangeRate>();

        foreach (var dateRates in response.Rates)
        {
            var date = DateTime.Parse(dateRates.Key);
            foreach (var currencyRate in dateRates.Value)
            {
                result.Add(new ExchangeRate
                {
                    BaseCurrency = response.Base,
                    TargetCurrency = currencyRate.Key,
                    Rate = currencyRate.Value,
                    Timestamp = date,
                    Provider = ProviderName
                });
            }
        }

        return result;
    }

    private static IEnumerable<ExchangeRate> FilterRates(IEnumerable<ExchangeRate> rates, IEnumerable<string>? targetCurrencies)
    {
        if (targetCurrencies == null || !targetCurrencies.Any())
        {
            return rates;
        }

        HashSet<string> targetCurrencySet = new(targetCurrencies.Select(c => c.ToUpperInvariant()));
        return rates.Where(r => targetCurrencySet.Contains(r.TargetCurrency.ToUpperInvariant()));
    }

    private async Task CacheResultAsync<T>(string cacheKey, T result, CancellationToken cancellationToken)
    {
        try
        {
            byte[] serializedData = JsonSerializer.SerializeToUtf8Bytes(result, JsonOptions);
            DistributedCacheEntryOptions options = new()
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(_cacheOptions.ExpirationSeconds)
            };

            await _cache.SetAsync(cacheKey, serializedData, options, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache exchange rates");
        }
    }

    private async Task EnsureSuccessStatusCodeAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            _logger.LogInformation("API request successful with status code {StatusCode}", response.StatusCode);
            return;
        }

        string content = await response.Content.ReadAsStringAsync();
        _logger.LogError("API request failed with status code {StatusCode}: {Content}", response.StatusCode, content);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new ExchangeRateNotFoundException("Exchange rate data not found");
        }

        response.EnsureSuccessStatusCode();
    }
}