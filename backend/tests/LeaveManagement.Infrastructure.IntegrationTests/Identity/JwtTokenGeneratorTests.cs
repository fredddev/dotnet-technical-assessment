using LeaveManagement.Domain.Entities;
using LeaveManagement.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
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

    // ---------- Helpers ----------

    private static JsonWebToken Read(string token) => new JsonWebTokenHandler().ReadJsonWebToken(token);
}
