using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Api.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    // HS256 needs a key of at least 256 bits.
    [Required]
    [MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;
}
