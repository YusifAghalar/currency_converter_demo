using CurrencyConverter.Infrastructure.Authentication;
using System.Diagnostics;

namespace CurrencyConverter.Api.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task InvokeAsync(HttpContext context)
        {
            string clientIp = GetClientIpAddress(context);
            string clientId = context.User?.FindFirst(UserClaims.ClientId)?.Value ?? "Anonymous";
            string userRole = context.User?.FindFirst(UserClaims.Role)?.Value ?? "Unknown";

            // Add user context to log scope
            using var logScope = _logger.BeginScope(new Dictionary<string, object>
            {
                ["ClientIP"] = clientIp,
                ["ClientId"] = clientId,
                ["UserRole"] = userRole
            });

            try
            {
                await _next(context);

                if (context.Response.StatusCode >= 400)
                {
                    string queryString = context.Request.QueryString.HasValue ? context.Request.QueryString.Value : "None";
                    string userAgent = context.Request.Headers.UserAgent.FirstOrDefault() ?? "Unknown";

                    _logger.LogWarning(
                        "Error response {StatusCode} - Method: {Method}, Path: {Path}, Query: {QueryString}, " +
                        "UserAgent: {UserAgent}, ClientId: {ClientId}, ClientIP: {ClientIP}, Role: {Role}",
                        context.Response.StatusCode,
                        context.Request.Method,
                        context.Request.Path,
                        queryString,
                        userAgent,
                        clientId,
                        clientIp,
                        userRole);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception during request processing");
                throw;
            }
        }

        private static string GetClientIpAddress(HttpContext context)
        {
            string xForwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(xForwardedFor))
            {
                // X-Forwarded-For can contain multiple IPs, take the first one
                string firstIp = xForwardedFor.Split(',').FirstOrDefault()?.Trim();
                if (!string.IsNullOrEmpty(firstIp))
                {
                    return firstIp;
                }
            }

            string xRealIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(xRealIp))
            {
                return xRealIp;
            }

            return context.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }
    }
}