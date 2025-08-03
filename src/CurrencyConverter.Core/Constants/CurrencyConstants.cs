namespace CurrencyConverter.Core.Constants
{
    /// <summary>
    /// Constants related to currency operations
    /// </summary>
    public static class CurrencyConstants
    {
        /// <summary>
        /// List of currencies that are not supported
        /// </summary>
        public static readonly HashSet<string> UnsupportedCurrencies = new(StringComparer.OrdinalIgnoreCase)
        {
            "TRY",
            "PLN",
            "THB",
            "MXN"
        };
    }
}