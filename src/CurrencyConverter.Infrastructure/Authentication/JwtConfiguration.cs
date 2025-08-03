namespace CurrencyConverter.Infrastructure.Authentication
{
    /// <summary>
    /// JWT configuration options
    /// </summary>
    public class JwtConfiguration
    {
        /// <summary>
        /// Configuration section name
        /// </summary>
        public const string SectionName = "Jwt";

        /// <summary>
        /// JWT secret key for signing tokens
        /// </summary>
        public string SecretKey { get; set; } = string.Empty;

        /// <summary>
        /// JWT issuer
        /// </summary>
        public string Issuer { get; set; } = "CurrencyConverter.Api";

        /// <summary>
        /// JWT audience
        /// </summary>
        public string Audience { get; set; } = "CurrencyConverter.Api";

        /// <summary>
        /// Token expiration time in minutes
        /// </summary>
        public int ExpirationMinutes { get; set; } = 60;

        /// <summary>
        /// Refresh token expiration time in days
        /// </summary>
        public int RefreshTokenExpirationDays { get; set; } = 7;
    }
}