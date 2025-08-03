using System.IdentityModel.Tokens.Jwt;
using CurrencyConverter.Core.DTOs;
using CurrencyConverter.Infrastructure.Authentication;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace CurrencyConverter.IntegrationTests.Controllers
{
    public class HistoricalRatesControllerTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;
        private readonly string _jwtSecret = "development-secret-key-for-testing-only-256bits";

        public HistoricalRatesControllerTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
            _client = _factory.CreateClient();
        }

        [Fact]
        public async Task GetHistoricalRates_WithoutAuthentication_ReturnsUnauthorized()
        {
            // Act
            var response = await _client.GetAsync("/api/v1/historicalrates?baseCurrency=USD&startDate=2024-01-01&endDate=2024-01-31");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Theory]
        [InlineData("TRY")]
        [InlineData("PLN")]
        [InlineData("THB")]
        public async Task GetHistoricalRates_WithUnsupportedBaseCurrency_ReturnsBadRequest(string currency)
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Premium);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync($"/api/v1/historicalrates?baseCurrency={currency}&startDate=2024-01-01&endDate=2024-01-31");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var content = await response.Content.ReadAsStringAsync();
            content.Should().Contain("not supported");
        }

        [Fact]
        public async Task GetHistoricalRates_WithValidRequest_ReturnsSuccess()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Premium);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var startDate = DateTime.UtcNow.AddDays(-60).ToString("yyyy-MM-dd");
            var endDate = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd");

            // Act
            var response = await _client.GetAsync($"/api/v1/historicalrates?baseCurrency=USD&startDate={startDate}&endDate={endDate}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<HistoricalRatesResponseDto>();
            
            result.Should().NotBeNull();
            result!.BaseCurrency.Should().Be("USD");
            result.Rates.Should().NotBeEmpty();
            result.Page.Should().Be(1);
            result.TotalPages.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task GetHistoricalRates_WithInvalidDateRange_ReturnsBadRequest()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Premium);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var startDate = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd");
            var endDate = DateTime.UtcNow.AddDays(-60).ToString("yyyy-MM-dd"); // End date before start date

            // Act
            var response = await _client.GetAsync($"/api/v1/historicalrates?baseCurrency=USD&startDate={startDate}&endDate={endDate}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetHistoricalRatesByPost_WithValidRequest_ReturnsSuccess()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Premium);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new HistoricalRatesRequestDto
            {
                BaseCurrency = "USD",
                StartDate = DateTime.UtcNow.AddDays(-60).Date,
                EndDate = DateTime.UtcNow.AddDays(-30).Date,
                Currencies = new List<string> { "EUR", "GBP" },
                Page = 1,
                PageSize = 10
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/v1/historicalrates/query", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<HistoricalRatesResponseDto>();
            
            result.Should().NotBeNull();
            result!.BaseCurrency.Should().Be("USD");
            result.Rates.Should().NotBeEmpty();
            result.Page.Should().Be(1);
            result.TotalPages.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task GetHistoricalRates_WithoutHistoricalRatesPermission_ReturnsForbidden()
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Basic);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var startDate = DateTime.UtcNow.AddDays(-60).ToString("yyyy-MM-dd");
            var endDate = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd");

            // Act
            var response = await _client.GetAsync($"/api/v1/historicalrates?baseCurrency=USD&startDate={startDate}&endDate={endDate}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetHistoricalRates_WithInvalidPagination_ReturnsBadRequest(int page)
        {
            // Arrange
            string token = GenerateJwtToken("test-client", UserRoles.Premium);
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var startDate = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd");
            var endDate = DateTime.UtcNow.ToString("yyyy-MM-dd");

            // Act
            var response = await _client.GetAsync($"/api/v1/historicalrates?baseCurrency=USD&startDate={startDate}&endDate={endDate}&page={page}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        private string GenerateJwtToken(string clientId, string role, Dictionary<string, object>? customClaims = null)
        {
            byte[] key = Encoding.ASCII.GetBytes(_jwtSecret);
            var tokenHandler = new JwtSecurityTokenHandler();

            var claims = new List<Claim>
            {
                new(UserClaims.ClientId, clientId),
                new(UserClaims.Role, role),
                new(ClaimTypes.Role, role)
            };

            // Add permissions based on role if custom claims are not provided
            if (customClaims == null)
            {
                switch (role)
                {
                    case UserRoles.Administrator:
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadLatestRates));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ConvertCurrency));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadHistoricalRates));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ViewSystemHealth));
                        break;
                    case UserRoles.Premium:
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadLatestRates));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ConvertCurrency));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadHistoricalRates));
                        break;
                    case UserRoles.Basic:
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ReadLatestRates));
                        claims.Add(new Claim(UserClaims.Permissions, Permissions.ConvertCurrency));
                        break;
                }
            }
            else
            {
                foreach (var claim in customClaims)
                {
                    claims.Add(new Claim(claim.Key, claim.Value.ToString()!));
                }
            }

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(1),
                Issuer = "CurrencyConverter.Api.Dev",
                Audience = "CurrencyConverter.Client.Dev",
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}