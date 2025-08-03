using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CurrencyConverter.Core.Attributes;

namespace CurrencyConverter.Core.DTOs
{
    /// <summary>
    /// DTO for currency conversion requests
    /// </summary>
    public class CurrencyConversionRequestDto
    {
        /// <summary>
        /// The amount to convert
        /// </summary>
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        /// <summary>
        /// The source currency code
        /// </summary>
        [Required]
        [RegularExpression(@"^[A-Z]{3}$", ErrorMessage = "Currency code must be 3 uppercase letters")]
        [SupportedCurrency]
        [JsonPropertyName("from")]
        public string FromCurrency { get; set; } = string.Empty;

        /// <summary>
        /// The target currency code
        /// </summary>
        [Required]
        [RegularExpression(@"^[A-Z]{3}$", ErrorMessage = "Currency code must be 3 uppercase letters")]
        [SupportedCurrency]
        [JsonPropertyName("to")]
        public string ToCurrency { get; set; } = string.Empty;
    }
}