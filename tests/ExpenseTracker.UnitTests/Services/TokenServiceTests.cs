using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ExpenseTracker.UnitTests.Services;

public class TokenServiceTests
{
    private readonly TokenService _tokenService;

    public TokenServiceTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "ThisIsAVerySecretKeyForTesting12345!",
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience",
                ["Jwt:AccessTokenExpiryMinutes"] = "60",
                ["Jwt:RefreshTokenExpiryDays"] = "7"
            })
            .Build();

        _tokenService = new TokenService(configuration);
    }

    [Fact]
    public void GenerateAccessToken_ShouldReturnValidJwt()
    {
        // Arrange
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            FirstName = "Test",
            LastName = "User",
            Currency = "USD",
            TimeZone = "UTC"
        };

        // Act
        var token = _tokenService.GenerateAccessToken(user);

        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        Assert.Equal(user.Email, jwtToken.Claims.First(c => c.Type == ClaimTypes.Email).Value);
        Assert.Equal(user.Id.ToString(), jwtToken.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnUniqueTokens()
    {
        // Act
        var token1 = _tokenService.GenerateRefreshToken();
        var token2 = _tokenService.GenerateRefreshToken();

        // Assert
        Assert.NotNull(token1);
        Assert.NotNull(token2);
        Assert.NotEqual(token1, token2);
    }

    [Fact]
    public void ValidateToken_WithValidToken_ShouldReturnClaimsPrincipal()
    {
        // Arrange
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            FirstName = "Test",
            LastName = "User",
            Currency = "USD",
            TimeZone = "UTC"
        };
        var token = _tokenService.GenerateAccessToken(user);

        // Act
        var principal = _tokenService.ValidateToken(token);

        // Assert
        Assert.NotNull(principal);
        Assert.Equal(user.Id.ToString(), 
            principal.FindFirstValue(ClaimTypes.NameIdentifier));
    }

    [Fact]
    public void ValidateToken_WithInvalidToken_ShouldReturnNull()
    {
        // Act
        var principal = _tokenService.ValidateToken("invalid.token.here");

        // Assert
        Assert.Null(principal);
    }

    [Fact]
    public void GetAccessTokenExpiry_ShouldReturnFutureDate()
    {
        // Act
        var expiry = _tokenService.GetAccessTokenExpiry();

        // Assert
        Assert.True(expiry > DateTime.UtcNow);
        Assert.True(expiry <= DateTime.UtcNow.AddMinutes(61));
    }

    [Fact]
    public void GetRefreshTokenExpiry_ShouldReturnFutureDate()
    {
        // Act
        var expiry = _tokenService.GetRefreshTokenExpiry();

        // Assert
        Assert.True(expiry > DateTime.UtcNow);
        Assert.True(expiry <= DateTime.UtcNow.AddDays(8));
    }
}
