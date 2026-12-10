namespace ISPSN.Infrastructure.Identity;

/// <summary>
/// Credentials for the first PlatformAdmin account, read from the configuration section "FirstAdmin"
/// (User Secrets in development). These values must never be logged.
/// </summary>
public sealed record FirstAdminOptions(string? Email, string? Password);
