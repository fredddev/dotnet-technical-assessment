using System.Text;
using LeaveManagement.Domain.Entities;
using LeaveManagement.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shouldly;

namespace LeaveManagement.Infrastructure.IntegrationTests.Identity;

public class JwtTokenGeneratorTests
{
    private static readonly JwtOptions TestOptions = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        Key = "test-signing-key-with-at-least-32-chars",
        ExpirationMinutes = 60,
    };

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly User _user = User.Create("ana@example.com", "Ana Perez", "hashed-password");
    private readonly JwtTokenGenerator _sut;

    public JwtTokenGeneratorTests()
    {
        _sut = new JwtTokenGenerator(Options.Create(TestOptions), _time);
    }

    [Fact]
    public void Generate_ShouldIncludeSubEmailAndNameClaims()
    {
        // Act
        var token = Read(_sut.Generate(_user));

        // Assert
        token.Subject.ShouldBe(_user.Id.ToString());
        token.GetClaim(JwtRegisteredClaimNames.Email).Value.ShouldBe("ana@example.com");
        token.GetClaim(JwtRegisteredClaimNames.Name).Value.ShouldBe("Ana Perez");
    }

    [Fact]
    public void Generate_ShouldExpireAfterTheConfiguredMinutes()
    {
        // Act
        var token = Read(_sut.Generate(_user));

        // Assert
        token.ValidTo.ShouldBe(_time.GetUtcNow().AddMinutes(60).UtcDateTime);
    }

    [Fact]
    public async Task Generate_ShouldBeValidForTheConfiguredIssuerAudienceAndKey()
    {
        // Arrange
        var parameters = new TokenValidationParameters
        {
            ValidIssuer = TestOptions.Issuer,
            ValidAudience = TestOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestOptions.Key)),
            // The token is dated with the fake clock, so the real clock would see it as expired.
            ValidateLifetime = false,
        };

        // Act
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(_sut.Generate(_user), parameters);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    // ---------- Helpers ----------

    private static JsonWebToken Read(string token) => new JsonWebTokenHandler().ReadJsonWebToken(token);
}
