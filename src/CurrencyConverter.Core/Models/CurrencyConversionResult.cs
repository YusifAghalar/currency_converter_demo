using System.ComponentModel.DataAnnotations;

namespace CurrencyConverter.Core.Models
{
    /// <summary>
    /// Represents the result of a currency conversion operation
    /// </summary>
    public class CurrencyConversionResult
    {
        /// <summary>
        /// The original amount to convert
        /// </summary>
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        public decimal OriginalAmount { get; set; }

        /// <summary>
        /// The converted amount
        /// </summary>
        [Required]
        public decimal ConvertedAmount { get; set; }

        /// <summary>
        /// The source currency code
        /// </summary>
        [Required]
        public string FromCurrency { get; set; } = string.Empty;

        /// <summary>
        /// The target currency code
        /// </summary>
        [Required]
        public string ToCurrency { get; set; } = string.Empty;

        /// <summary>
        /// The exchange rate used for conversion
        /// </summary>
        [Required]
        public decimal ExchangeRate { get; set; }

        /// <summary>
        /// The date of the conversion
        /// </summary>
        public DateTime ConversionDate { get; set; }

        /// <summary>
        /// The provider used for the conversion
        /// </summary>
        public string Provider { get; set; } = string.Empty;
    }
}