using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Api.Auth;

public sealed record LoginRequest([Required] string Email, [Required] string Password);
