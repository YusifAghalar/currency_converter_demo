using System.Collections;
using System.ComponentModel.DataAnnotations;
using CurrencyConverter.Core.Constants;

namespace CurrencyConverter.Core.Attributes
{
    public class SupportedCurrencyListAttribute : ValidationAttribute
    {
        public SupportedCurrencyListAttribute()
            : base("One or more currencies are not supported: {0}")
        {
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is null)
            {
                return ValidationResult.Success;
            }

            if (value is not IEnumerable)
            {
                return new ValidationResult("Value must be a collection of currency codes");
            }

            IEnumerable enumerable = (IEnumerable)value;
            var unsupportedCurrencies = new List<string>();

            foreach (var item in enumerable)
            {
                if (item is string currencyCode && 
                    !string.IsNullOrWhiteSpace(currencyCode) &&
                    CurrencyConstants.UnsupportedCurrencies.Contains(currencyCode))
                {
                    unsupportedCurrencies.Add(currencyCode);
                }
            }

            if (unsupportedCurrencies.Count > 0)
            {
                return new ValidationResult(
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, ErrorMessageString, string.Join(", ", unsupportedCurrencies)),
                    validationContext.MemberName != null ? [validationContext.MemberName] : null);
            }

            return ValidationResult.Success;
        }

        public override bool IsValid(object? value)
        {
            if (value is null || value is not IEnumerable)
            {
                return true;
            }

            IEnumerable enumerable = (IEnumerable)value;
            foreach (var item in enumerable)
            {
                if (item is string currencyCode && 
                    !string.IsNullOrWhiteSpace(currencyCode) &&
                    CurrencyConstants.UnsupportedCurrencies.Contains(currencyCode))
                {
                    return false;
                }
            }

            return true;
        }
    }
}