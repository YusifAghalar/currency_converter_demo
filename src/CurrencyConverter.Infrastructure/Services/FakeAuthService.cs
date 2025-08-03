using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CurrencyConverter.Core.Interfaces;
using CurrencyConverter.Core.Models;
using CurrencyConverter.Core.Services;
using CurrencyConverter.Infrastructure.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CurrencyConverter.Infrastructure.Services;

public class FakeAuthService : IAuthService
{
    private const string FakeUsername = "admin";
    private const string FakePassword = "password123";
    private readonly JwtConfiguration _jwtConfig;
    
    public FakeAuthService(IOptions<JwtConfiguration> jwtConfig)
    {
        _jwtConfig = jwtConfig.Value;
    }
    
    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        if (request.Username == FakeUsername && request.Password == FakePassword)
        {
            return new LoginResponse
            {
                Success = true,
                Username = request.Username,
                Token = GenerateJwtToken()
            };
        }

        return new LoginResponse
        {
            Success = false,
            Error = "Invalid username or password"
        };
    }
    
    private string GenerateJwtToken()
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_jwtConfig.SecretKey);
        
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, FakeUsername),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(UserClaims.Role, UserRoles.Administrator),
            new(UserClaims.Permissions, Permissions.ReadLatestRates),
            new(UserClaims.Permissions, Permissions.ConvertCurrency),
            new(UserClaims.Permissions, Permissions.ReadHistoricalRates),
            new(UserClaims.Permissions, Permissions.ViewSystemHealth),
            new(UserClaims.Permissions, Permissions.ManageApiKeys)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_jwtConfig.ExpirationMinutes),
            Issuer = _jwtConfig.Issuer,
            Audience = _jwtConfig.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}