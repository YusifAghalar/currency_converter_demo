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
    public class HistoricalRatesController : ControllerBase
    {
        private readonly ICurrencyConversionService _currencyService;
        private readonly ILogger<HistoricalRatesController> _logger;

        public HistoricalRatesController(
            ICurrencyConversionService currencyService,
            ILogger<HistoricalRatesController> logger)
        {
            _currencyService = currencyService ?? throw new ArgumentNullException(nameof(currencyService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets historical exchange rates for a specific period with pagination
        /// </summary>
        /// <param name="baseCurrency">The base currency code (e.g., EUR, USD)</param>
        /// <param name="startDate">Start date for historical data (YYYY-MM-DD)</param>
        /// <param name="endDate">End date for historical data (YYYY-MM-DD)</param>
        /// <param name="symbols">Optional comma-separated list of target currencies to filter</param>
        /// <param name="page">Page number (1-based)</param>
        /// <param name="pageSize">Number of items per page (1-100)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Paginated historical exchange rates</returns>
        /// <response code="200">Returns the historical exchange rates</response>
        /// <response code="400">Invalid request parameters or unsupported currency</response>
        /// <response code="401">Unauthorized - JWT token required</response>
        /// <response code="403">Forbidden - insufficient permissions</response>
        /// <response code="404">Historical rates not found</response>
        /// <response code="429">Too many requests</response>
        /// <response code="500">Internal server error</response>
        /// <response code="503">External service unavailable</response>
        [HttpGet]
        [Authorize(Policy = "ReadHistoricalRates")]
        [ProducesResponseType(typeof(HistoricalRatesResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<HistoricalRatesResponseDto>> GetHistoricalRates(
            [FromQuery, Required] string baseCurrency,
            [FromQuery, Required] DateTime startDate,
            [FromQuery, Required] DateTime endDate,
            [FromQuery] string? symbols = null,
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            [FromQuery, Range(1, 100)] int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            try
            {
                string clientId = User.FindFirst(UserClaims.ClientId)?.Value ?? "Unknown";
                _logger.LogInformation("Getting historical rates for {BaseCurrency} from {StartDate} to {EndDate}, page {Page} for client {ClientId}",
                    baseCurrency, startDate.ToString("yyyy-MM-dd"), endDate.ToString("yyyy-MM-dd"), page, clientId);

                List<string> targetCurrencies = string.IsNullOrWhiteSpace(symbols)
                    ? []
                    : symbols.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim().ToUpper())
                        .ToList();

                HistoricalRatesRequestDto request = new HistoricalRatesRequestDto
                {
                    BaseCurrency = baseCurrency.ToUpper(),
                    StartDate = startDate.Date,
                    EndDate = endDate.Date,
                    Currencies = targetCurrencies,
                    Page = page,
                    PageSize = pageSize
                };

                HistoricalRatesResponseDto result = await _currencyService.GetHistoricalRatesAsync(request, cancellationToken);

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
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Invalid request parameters: {Message}", ex.Message);
                return BadRequest(new ProblemDetails
                {
                    Title = "Invalid Request",
                    Detail = ex.Message,
                    Status = StatusCodes.Status400BadRequest,
                    Type = "https://api.currencyconverter.com/problems/invalid-request"
                });
            }
            catch (ExchangeRateNotFoundException ex)
            {
                _logger.LogWarning("Historical rates not found for {FromCurrency} to {ToCurrency}", ex.FromCurrency, ex.ToCurrency);
                return NotFound(new ProblemDetails
                {
                    Title = "Historical Rates Not Found",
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
                _logger.LogError(ex, "Unexpected error occurred while getting historical rates");
                return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
                {
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred.",
                    Status = StatusCodes.Status500InternalServerError,
                    Type = "https://api.currencyconverter.com/problems/internal-error"
                });
            }
        }

        /// <summary>
        /// Gets historical exchange rates using POST method for complex requests
        /// </summary>
        /// <param name="request">Historical rates request</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Paginated historical exchange rates</returns>
        /// <response code="200">Returns the historical exchange rates</response>
        /// <response code="400">Invalid request data or unsupported currency</response>
        /// <response code="401">Unauthorized - JWT token required</response>
        /// <response code="403">Forbidden - insufficient permissions</response>
        /// <response code="404">Historical rates not found</response>
        /// <response code="429">Too many requests</response>
        /// <response code="500">Internal server error</response>
        /// <response code="503">External service unavailable</response>
        [HttpPost("query")]
        [Authorize(Policy = "ReadHistoricalRates")]
        [ProducesResponseType(typeof(HistoricalRatesResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<HistoricalRatesResponseDto>> GetHistoricalRatesByPost(
            [FromBody] HistoricalRatesRequestDto request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                string clientId = User.FindFirst(UserClaims.ClientId)?.Value ?? "Unknown";
                _logger.LogInformation("Getting historical rates for {BaseCurrency} from {StartDate} to {EndDate}, page {Page} for client {ClientId} (POST)",
                    request.BaseCurrency, request.StartDate.ToString("yyyy-MM-dd"), request.EndDate.ToString("yyyy-MM-dd"), request.Page, clientId);

                HistoricalRatesResponseDto result = await _currencyService.GetHistoricalRatesAsync(request, cancellationToken);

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
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Invalid request parameters: {Message}", ex.Message);
                return BadRequest(new ProblemDetails
                {
                    Title = "Invalid Request",
                    Detail = ex.Message,
                    Status = StatusCodes.Status400BadRequest,
                    Type = "https://api.currencyconverter.com/problems/invalid-request"
                });
            }
            catch (ExchangeRateNotFoundException ex)
            {
                _logger.LogWarning("Historical rates not found for {FromCurrency} to {ToCurrency}", ex.FromCurrency, ex.ToCurrency);
                return NotFound(new ProblemDetails
                {
                    Title = "Historical Rates Not Found",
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
                _logger.LogError(ex, "Unexpected error occurred while getting historical rates (POST)");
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