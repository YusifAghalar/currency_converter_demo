using System.ComponentModel.DataAnnotations;
using CurrencyConverter.Core.Constants;

namespace CurrencyConverter.Core.Attributes
{
    /// <summary>
    /// Validation attribute that checks if a currency code is supported
    /// </summary>
    public class SupportedCurrencyAttribute : ValidationAttribute
    {
        public SupportedCurrencyAttribute()
            : base("Currency '{0}' is not supported")
        {
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is null)
            {
                return ValidationResult.Success;
            }

            if (value is not string)
            {
                return new ValidationResult("Currency code must be a string");
            }

            string currencyCode = (string)value;
            if (string.IsNullOrWhiteSpace(currencyCode))
            {
                return ValidationResult.Success;
            }

            if (CurrencyConstants.UnsupportedCurrencies.Contains(currencyCode))
            {
                return new ValidationResult(
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, ErrorMessageString, currencyCode),
                    validationContext.MemberName != null ? [validationContext.MemberName] : null);
            }

            return ValidationResult.Success;
        }

        public override bool IsValid(object? value)
        {
            if (value is null || value is not string)
            {
                return true;
            }

            string currencyCode = (string)value;
            if (string.IsNullOrWhiteSpace(currencyCode))
            {
                return true;
            }

            return !CurrencyConstants.UnsupportedCurrencies.Contains(currencyCode);
        }
    }
}