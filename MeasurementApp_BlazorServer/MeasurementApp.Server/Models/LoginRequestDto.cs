namespace MeasurementApp.Server.Models;

public sealed class LoginRequestDto
{
    public string? UserId { get; set; }
    public string? OrgId { get; set; }
    public string? Password { get; set; }
}
