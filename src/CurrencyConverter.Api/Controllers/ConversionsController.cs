using CurrencyConverter.Core.DTOs;
using CurrencyConverter.Core.Exceptions;
using CurrencyConverter.Core.Interfaces;
using CurrencyConverter.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurrencyConverter.Api.Controllers
{
    /// <summary>
    /// Controller for currency conversion operations
    /// </summary>
    [ApiController]
    [Route("api/v1/[controller]")]
    [Authorize]
    public class ConversionsController : ControllerBase
    {
        private readonly ICurrencyConversionService _currencyService;
        private readonly ILogger<ConversionsController> _logger;

        /// <summary>
        /// Initializes a new instance of the ConversionsController class
        /// </summary>
        public ConversionsController(
            ICurrencyConversionService currencyService,
            ILogger<ConversionsController> logger)
        {
            _currencyService = currencyService ?? throw new ArgumentNullException(nameof(currencyService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Converts an amount from one currency to another
        /// </summary>
        /// <param name="request">Currency conversion request</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Currency conversion result</returns>
        /// <response code="200">Returns the currency conversion result</response>
        /// <response code="400">Invalid request data or unsupported currency</response>
        /// <response code="401">Unauthorized - JWT token required</response>
        /// <response code="403">Forbidden - insufficient permissions</response>
        /// <response code="404">Exchange rate not found</response>
        /// <response code="429">Too many requests</response>
        /// <response code="500">Internal server error</response>
        /// <response code="503">External service unavailable</response>
        [HttpPost("convert")]
        [Authorize(Policy = "ConvertCurrency")]
        [ProducesResponseType(typeof(CurrencyConversionResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<CurrencyConversionResponseDto>> ConvertCurrency(
            [FromBody] CurrencyConversionRequestDto request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                string clientId = User.FindFirst(UserClaims.ClientId)?.Value ?? "Unknown";
                _logger.LogInformation("Converting {Amount} {FromCurrency} to {ToCurrency} for client {ClientId}",
                    request.Amount, request.FromCurrency, request.ToCurrency, clientId);

                Core.Models.CurrencyConversionResult result = await _currencyService.ConvertCurrencyAsync(request, cancellationToken);

                CurrencyConversionResponseDto response = new CurrencyConversionResponseDto
                {
                    OriginalAmount = result.OriginalAmount,
                    ConvertedAmount = result.ConvertedAmount,
                    FromCurrency = result.FromCurrency,
                    ToCurrency = result.ToCurrency,
                    ExchangeRate = result.ExchangeRate,
                    ConversionDate = result.ConversionDate,
                    Provider = result.Provider
                };

                return Ok(response);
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
                _logger.LogWarning("Exchange rate not found for {FromCurrency} to {ToCurrency}", ex.FromCurrency, ex.ToCurrency);
                return NotFound(new ProblemDetails
                {
                    Title = "Exchange Rate Not Found",
                    Detail = ex.Message,
                    Status = StatusCodes.Status404NotFound,
                    Type = "https://api.currencyconverter.com/problems/rate-not-found"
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
                _logger.LogError(ex, "Unexpected error occurred during currency conversion");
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
        /// Converts an amount from one currency to another using query parameters
        /// </summary>
        /// <param name="amount">Amount to convert</param>
        /// <param name="from">Source currency code</param>
        /// <param name="to">Target currency code</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Currency conversion result</returns>
        /// <response code="200">Returns the currency conversion result</response>
        /// <response code="400">Invalid request parameters or unsupported currency</response>
        /// <response code="401">Unauthorized - JWT token required</response>
        /// <response code="403">Forbidden - insufficient permissions</response>
        /// <response code="404">Exchange rate not found</response>
        /// <response code="429">Too many requests</response>
        /// <response code="500">Internal server error</response>
        /// <response code="503">External service unavailable</response>
        [HttpGet("convert")]
        [Authorize(Policy = "ConvertCurrency")]
        [ProducesResponseType(typeof(CurrencyConversionResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<CurrencyConversionResponseDto>> ConvertCurrencyByQuery(
            [FromQuery] decimal amount,
            [FromQuery] string from,
            [FromQuery] string to,
            CancellationToken cancellationToken = default)
        {
            CurrencyConversionRequestDto request = new CurrencyConversionRequestDto
            {
                Amount = amount,
                FromCurrency = from,
                ToCurrency = to
            };

            return await ConvertCurrency(request, cancellationToken);
        }
    }
}