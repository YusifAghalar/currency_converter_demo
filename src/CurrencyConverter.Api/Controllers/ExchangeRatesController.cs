using CurrencyConverter.Core.DTOs;
using CurrencyConverter.Core.Exceptions;
using CurrencyConverter.Core.Interfaces;
using CurrencyConverter.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace CurrencyConverter.Api.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    [Authorize]
    public class ExchangeRatesController : ControllerBase
    {
        private readonly ICurrencyConversionService _currencyService;
        private readonly ILogger<ExchangeRatesController> _logger;

        public ExchangeRatesController(
            ICurrencyConversionService currencyService,
            ILogger<ExchangeRatesController> logger)
        {
            _currencyService = currencyService ?? throw new ArgumentNullException(nameof(currencyService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets the latest exchange rates for a specific base currency
        /// </summary>
        /// <param name="baseCurrency">The base currency code (e.g., EUR, USD)</param>
        /// <param name="symbols">Optional comma-separated list of target currencies to filter</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Latest exchange rates</returns>
        /// <response code="200">Returns the latest exchange rates</response>
        /// <response code="400">Invalid currency code or unsupported currency</response>
        /// <response code="401">Unauthorized - JWT token required</response>
        /// <response code="403">Forbidden - insufficient permissions</response>
        /// <response code="404">Exchange rates not found</response>
        /// <response code="429">Too many requests</response>
        /// <response code="500">Internal server error</response>
        /// <response code="503">External service unavailable</response>
        [HttpGet("latest")]
        [Authorize(Policy = "ReadLatestRates")]
        [ProducesResponseType(typeof(ExchangeRateDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<ExchangeRateDto>> GetLatestRates(
            [FromQuery, Required] string baseCurrency,
            [FromQuery] string? symbols = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                string clientId = User.FindFirst(UserClaims.ClientId)?.Value ?? "Unknown";
                _logger.LogInformation("Getting latest rates for base currency {BaseCurrency} for client {ClientId}",
                    baseCurrency, clientId);

                List<string>? targetCurrencies = string.IsNullOrWhiteSpace(symbols)
                    ? null
                    : symbols.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim().ToUpper())
                        .ToList();

                ExchangeRateDto result = await _currencyService.GetLatestRatesAsync(
                    baseCurrency.ToUpper(),
                    targetCurrencies,
                    cancellationToken);

                return Ok(result);
            }
            catch (UnsupportedCurrencyException ex)
            {
                _logger.LogWarning("Unsupported currency requested: {Currency}", ex.CurrencyCode);
                return BadRequest(new ProblemDetails
                {
                    Title = "Unsupported Currency",
                    Detail = ex.Message,
                    Status = StatusCodes.Status400BadRequest,
                    Type = "https://api.currencyconverter.com/problems/unsupported-currency"
                });
            }
            catch (ExchangeRateNotFoundException ex)
            {
                _logger.LogWarning("Exchange rates not found for {FromCurrency} to {ToCurrency}", ex.FromCurrency, ex.ToCurrency);
                return NotFound(new ProblemDetails
                {
                    Title = "Exchange Rates Not Found",
                    Detail = ex.Message,
                    Status = StatusCodes.Status404NotFound,
                    Type = "https://api.currencyconverter.com/problems/rates-not-found"
                });
            }
            catch (CurrencyConverterException ex) when (ex.ErrorCode == "SERVICE_UNAVAILABLE")
            {
                _logger.LogError(ex, "External service unavailable");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
                {
                    Title = "Service Unavailable",
                    Detail = "The external exchange rate service is currently unavailable. Please try again later.",
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Type = "https://api.currencyconverter.com/problems/service-unavailable"
                });
            }
            catch (CurrencyConverterException ex)
            {
                _logger.LogError(ex, "Currency converter error occurred");
                return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Title = "Currency Conversion Error",
                    Detail = "An error occurred while processing your request.",
                    Status = StatusCodes.Status500InternalServerError,
                    Type = "https://api.currencyconverter.com/problems/conversion-error"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while getting latest rates");
                return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred.",
                    Status = StatusCodes.Status500InternalServerError,
                    Type = "https://api.currencyconverter.com/problems/internal-error"
                });
            }
        }
    }
}