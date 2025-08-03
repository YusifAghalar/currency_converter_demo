using CurrencyConverter.Core.Constants;
using CurrencyConverter.Core.DTOs;
using CurrencyConverter.Core.Exceptions;
using CurrencyConverter.Core.Interfaces;
using CurrencyConverter.Core.Models;
using CurrencyConverter.Core.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace CurrencyConverter.Tests.Services;

public class CurrencyConversionServiceTests
{
    private readonly Mock<IExchangeRateProviderFactory> _mockFactory;
    private readonly Mock<IExchangeRateProvider> _mockProvider;
    private readonly Mock<ILogger<CurrencyConversionService>> _mockLogger;
    private readonly CurrencyConversionService _service;

    public CurrencyConversionServiceTests()
    {
        _mockFactory = new Mock<IExchangeRateProviderFactory>();
        _mockProvider = new Mock<IExchangeRateProvider>();
        _mockLogger = new Mock<ILogger<CurrencyConversionService>>();
        
        _mockFactory.Setup(f => f.GetDefaultProvider()).Returns(_mockProvider.Object);
        
        _service = new CurrencyConversionService(_mockFactory.Object, _mockLogger.Object);
    }

    #region ConvertCurrencyAsync Tests

    [Fact]
    public async Task ConvertCurrencyAsync_NullRequest_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => 
            _service.ConvertCurrencyAsync(null!));
    }

    [Fact]
    public async Task ConvertCurrencyAsync_UnsupportedFromCurrency_ThrowsUnsupportedCurrencyException()
    {
        // Arrange
        var request = new CurrencyConversionRequestDto
        {
            FromCurrency = "TRY",
            ToCurrency = "USD",
            Amount = 100m
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnsupportedCurrencyException>(() =>
            _service.ConvertCurrencyAsync(request));
        
        exception.CurrencyCode.Should().Be("TRY");
    }

    [Fact]
    public async Task ConvertCurrencyAsync_UnsupportedToCurrency_ThrowsUnsupportedCurrencyException()
    {
        // Arrange
        var request = new CurrencyConversionRequestDto
        {
            FromCurrency = "USD",
            ToCurrency = "PLN", // Unsupported currency
            Amount = 100m
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnsupportedCurrencyException>(() =>
            _service.ConvertCurrencyAsync(request));
        
        exception.CurrencyCode.Should().Be("PLN");
    }

    [Fact]
    public async Task ConvertCurrencyAsync_SameCurrency_ReturnsOriginalAmount()
    {
        // Arrange
        var request = new CurrencyConversionRequestDto
        {
            FromCurrency = "USD",
            ToCurrency = "USD",
            Amount = 100m
        };

        // Act
        var result = await _service.ConvertCurrencyAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.FromCurrency.Should().Be("USD");
        result.ToCurrency.Should().Be("USD");
        result.OriginalAmount.Should().Be(100m);
        result.ConvertedAmount.Should().Be(100m);
        result.ExchangeRate.Should().Be(1m);
        result.Provider.Should().Be("Internal");
        result.ConversionDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task ConvertCurrencyAsync_ValidCurrencies_ReturnsConvertedAmount()
    {
        // Arrange
        var request = new CurrencyConversionRequestDto
        {
            FromCurrency = "USD",
            ToCurrency = "EUR",
            Amount = 100m
        };

        var exchangeRate = new ExchangeRate
        {
            BaseCurrency = "USD",
            TargetCurrency = "EUR",
            Rate = 0.85m,
            Timestamp = DateTime.UtcNow,
            Provider = "TestProvider"
        };

        _mockProvider.Setup(p => p.GetExchangeRateAsync("USD", "EUR", It.IsAny<CancellationToken>()))
            .ReturnsAsync(exchangeRate);

        // Act
        var result = await _service.ConvertCurrencyAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.FromCurrency.Should().Be("USD");
        result.ToCurrency.Should().Be("EUR");
        result.OriginalAmount.Should().Be(100m);
        result.ConvertedAmount.Should().Be(85m); // 100 * 0.85
        result.ExchangeRate.Should().Be(0.85m);
        result.Provider.Should().Be("TestProvider");
        result.ConversionDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task ConvertCurrencyAsync_ProviderThrowsException_RethrowsException()
    {
        // Arrange
        var request = new CurrencyConversionRequestDto
        {
            FromCurrency = "USD",
            ToCurrency = "EUR",
            Amount = 100m
        };

        _mockProvider.Setup(p => p.GetExchangeRateAsync("USD", "EUR", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ExchangeRateNotFoundException("USD", "EUR"));

        // Act & Assert
        await Assert.ThrowsAsync<ExchangeRateNotFoundException>(() =>
            _service.ConvertCurrencyAsync(request));
    }

    #endregion

    #region GetLatestRatesAsync Tests

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetLatestRatesAsync_InvalidBaseCurrency_ThrowsArgumentException(string baseCurrency)
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetLatestRatesAsync(baseCurrency));
    }

    [Fact]
    public async Task GetLatestRatesAsync_UnsupportedBaseCurrency_ThrowsUnsupportedCurrencyException()
    {
        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnsupportedCurrencyException>(() =>
            _service.GetLatestRatesAsync("TRY"));
        
        exception.CurrencyCode.Should().Be("TRY");
    }

    [Fact]
    public async Task GetLatestRatesAsync_UnsupportedTargetCurrency_ThrowsUnsupportedCurrencyException()
    {
        // Arrange
        var targetCurrencies = new[] { "EUR", "PLN" }; // PLN is unsupported

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnsupportedCurrencyException>(() =>
            _service.GetLatestRatesAsync("USD", targetCurrencies));
        
        exception.CurrencyCode.Should().Be("PLN");
    }

    [Fact]
    public async Task GetLatestRatesAsync_ValidRequest_ReturnsExchangeRates()
    {
        // Arrange
        var baseCurrency = "USD";
        var targetCurrencies = new[] { "EUR", "GBP" };
        var timestamp = DateTime.UtcNow;
        
        var rates = new[]
        {
            new ExchangeRate { BaseCurrency = "USD", TargetCurrency = "EUR", Rate = 0.85m, Timestamp = timestamp, Provider = "TestProvider" },
            new ExchangeRate { BaseCurrency = "USD", TargetCurrency = "GBP", Rate = 0.75m, Timestamp = timestamp, Provider = "TestProvider" }
        };

        _mockProvider.Setup(p => p.GetLatestRatesAsync("USD", targetCurrencies, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rates);

        // Act
        var result = await _service.GetLatestRatesAsync(baseCurrency, targetCurrencies);

        // Assert
        result.Should().NotBeNull();
        result.BaseCurrency.Should().Be("USD");
        result.Date.Should().Be(timestamp);
        result.Provider.Should().Be("TestProvider");
        result.Rates.Should().HaveCount(2);
        result.Rates["EUR"].Should().Be(0.85m);
        result.Rates["GBP"].Should().Be(0.75m);
    }

    [Fact]
    public async Task GetLatestRatesAsync_NoRatesReturned_ThrowsUnsupportedCurrencyException()
    {
        // Arrange
        _mockProvider.Setup(p => p.GetLatestRatesAsync("USD", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExchangeRate>());

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnsupportedCurrencyException>(() =>
            _service.GetLatestRatesAsync("USD"));
        
        exception.CurrencyCode.Should().Be("USD");
    }

    #endregion

    #region GetHistoricalRatesAsync Tests

    [Fact]
    public async Task GetHistoricalRatesAsync_NullRequest_ThrowsArgumentNullException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.GetHistoricalRatesAsync(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetHistoricalRatesAsync_InvalidBaseCurrency_ThrowsArgumentException(string baseCurrency)
    {
        // Arrange
        var request = new HistoricalRatesRequestDto
        {
            BaseCurrency = baseCurrency,
            StartDate = DateTime.UtcNow.AddDays(-7),
            EndDate = DateTime.UtcNow.AddDays(-1),
            Page = 1,
            PageSize = 10
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetHistoricalRatesAsync(request));
    }

    [Fact]
    public async Task GetHistoricalRatesAsync_UnsupportedBaseCurrency_ThrowsUnsupportedCurrencyException()
    {
        // Arrange
        var request = new HistoricalRatesRequestDto
        {
            BaseCurrency = "TRY",
            StartDate = DateTime.UtcNow.AddDays(-7),
            EndDate = DateTime.UtcNow.AddDays(-1),
            Page = 1,
            PageSize = 10
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnsupportedCurrencyException>(() =>
            _service.GetHistoricalRatesAsync(request));
        
        exception.CurrencyCode.Should().Be("TRY");
    }

    [Fact]
    public async Task GetHistoricalRatesAsync_StartDateAfterEndDate_ThrowsArgumentException()
    {
        // Arrange
        var request = new HistoricalRatesRequestDto
        {
            BaseCurrency = "USD",
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(-7),
            Page = 1,
            PageSize = 10
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetHistoricalRatesAsync(request));
        
        exception.Message.Should().Contain("Start date must be before or equal to end date");
    }

    [Fact]
    public async Task GetHistoricalRatesAsync_FutureDates_ThrowsArgumentException()
    {
        // Arrange
        var request = new HistoricalRatesRequestDto
        {
            BaseCurrency = "USD",
            StartDate = DateTime.UtcNow.AddDays(1),
            EndDate = DateTime.UtcNow.AddDays(7),
            Page = 1,
            PageSize = 10
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetHistoricalRatesAsync(request));
        
        exception.Message.Should().Contain("Cannot request future dates");
    }

    [Fact]
    public async Task GetHistoricalRatesAsync_DateRangeExceeds365Days_ThrowsArgumentException()
    {
        // Arrange
        var request = new HistoricalRatesRequestDto
        {
            BaseCurrency = "USD",
            StartDate = DateTime.UtcNow.AddDays(-400),
            EndDate = DateTime.UtcNow.AddDays(-1),
            Page = 1,
            PageSize = 10
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetHistoricalRatesAsync(request));
        
        exception.Message.Should().Contain("Date range cannot exceed 365 days");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetHistoricalRatesAsync_InvalidPage_ThrowsArgumentException(int page)
    {
        // Arrange
        var request = new HistoricalRatesRequestDto
        {
            BaseCurrency = "USD",
            StartDate = DateTime.UtcNow.AddDays(-7),
            EndDate = DateTime.UtcNow.AddDays(-1),
            Page = page,
            PageSize = 10
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetHistoricalRatesAsync(request));
        
        exception.Message.Should().Contain("Page must be greater than 0");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task GetHistoricalRatesAsync_InvalidPageSize_ThrowsArgumentException(int pageSize)
    {
        // Arrange
        var request = new HistoricalRatesRequestDto
        {
            BaseCurrency = "USD",
            StartDate = DateTime.UtcNow.AddDays(-7),
            EndDate = DateTime.UtcNow.AddDays(-1),
            Page = 1,
            PageSize = pageSize
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetHistoricalRatesAsync(request));
        
        exception.Message.Should().Contain("Page size must be between 1 and 100");
    }

    [Fact]
    public async Task GetHistoricalRatesAsync_ValidRequest_ReturnsHistoricalRates()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddDays(-10).Date;
        var endDate = DateTime.UtcNow.AddDays(-1).Date;
        
        var request = new HistoricalRatesRequestDto
        {
            BaseCurrency = "USD",
            StartDate = startDate,
            EndDate = endDate,
            Currencies = new List<string> { "EUR", "GBP" },
            Page = 1,
            PageSize = 5
        };

        var historicalRates = new List<ExchangeRate>();
        for (int i = 0; i < 8; i++) // 8 days of data
        {
            var date = startDate.AddDays(i);
            historicalRates.Add(new ExchangeRate { BaseCurrency = "USD", TargetCurrency = "EUR", Rate = 0.85m + (i * 0.01m), Timestamp = date, Provider = "TestProvider" });
            historicalRates.Add(new ExchangeRate { BaseCurrency = "USD", TargetCurrency = "GBP", Rate = 0.75m + (i * 0.01m), Timestamp = date, Provider = "TestProvider" });
        }

        _mockProvider.Setup(p => p.GetHistoricalRatesAsync("USD", startDate, endDate, request.Currencies, It.IsAny<CancellationToken>()))
            .ReturnsAsync(historicalRates);

        // Act
        var result = await _service.GetHistoricalRatesAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.BaseCurrency.Should().Be("USD");
        result.StartDate.Should().Be(startDate);
        result.EndDate.Should().Be(endDate);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(5);
        result.TotalCount.Should().Be(8);
        result.TotalPages.Should().Be(2);
        result.HasNext.Should().BeTrue();
        result.HasPrevious.Should().BeFalse();
        result.Provider.Should().Be("TestProvider");
        result.Rates.Should().HaveCount(5);
    }

    [Fact]
    public async Task GetHistoricalRatesAsync_UnsupportedTargetCurrency_ThrowsUnsupportedCurrencyException()
    {
        // Arrange
        var request = new HistoricalRatesRequestDto
        {
            BaseCurrency = "USD",
            StartDate = DateTime.UtcNow.AddDays(-7),
            EndDate = DateTime.UtcNow.AddDays(-1),
            Currencies = new List<string> { "EUR", "MXN" }, // MXN is unsupported
            Page = 1,
            PageSize = 10
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnsupportedCurrencyException>(() =>
            _service.GetHistoricalRatesAsync(request));
        
        exception.CurrencyCode.Should().Be("MXN");
    }

    #endregion
}