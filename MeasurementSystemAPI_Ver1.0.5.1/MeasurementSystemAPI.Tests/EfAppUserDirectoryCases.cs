using MeasurementSystemAPI.Security.Iap;

namespace MeasurementSystemAPI.Tests;

/**
 * EfAppUserDirectory の LoginId 候補生成ケース
 */
public sealed record LoginCandidateCase(
    string Id,
    string? Email,
    string Subject,
    string[] ExpectedContains
);

public static class EfAppUserDirectoryCases
{
    public static readonly LoginCandidateCase[] CandidateCases =
    [
        new(
            "email-and-local-part",
            "worker@example.com",
            "sub-1",
            ["worker@example.com", "worker", "sub-1"]),
        new(
            "subject-only",
            null,
            "login-only",
            ["login-only"])
    ];
}
