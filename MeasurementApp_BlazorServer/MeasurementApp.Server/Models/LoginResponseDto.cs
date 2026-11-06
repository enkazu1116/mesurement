namespace MeasurementApp.Server.Models;

/// <summary>
/// Adjust fields to match your WebAPI login response.
/// </summary>
public sealed class LoginResponseDto
{
    public string? AccessToken { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }

    // optional
    public string? UserId { get; set; }
    public string? Username { get; set; }
    public string? Role { get; set; }
}
