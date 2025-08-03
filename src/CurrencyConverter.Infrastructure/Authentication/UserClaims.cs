namespace CurrencyConverter.Infrastructure.Authentication
{
    public static class UserClaims
    {
        public const string ClientId = "client_id";

        public const string Role = "role";

        public const string Permissions = "permissions";

        public const string ApiKeyId = "api_key_id";
    }

    public static class UserRoles
    {
        public const string Administrator = "Administrator";

        public const string Premium = "Premium";

        public const string Basic = "Basic";

        public const string Service = "Service";
    }

    public static class Permissions
    {
        public const string ReadLatestRates = "read:latest_rates";

        public const string ConvertCurrency = "convert:currency";

        public const string ReadHistoricalRates = "read:historical_rates";

        public const string ManageApiKeys = "manage:api_keys";

        public const string ViewSystemHealth = "view:system_health";
    }
}