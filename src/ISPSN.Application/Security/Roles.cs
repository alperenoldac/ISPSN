namespace ISPSN.Application.Security;

/// <summary>
/// The three application roles. The constant values are the role names stored by ASP.NET Core Identity.
/// </summary>
public static class Roles
{
    public const string PlatformAdmin = "PlatformAdmin";
    public const string CompanyManager = "CompanyManager";
    public const string Technician = "Technician";

    public static readonly IReadOnlyList<string> All = [PlatformAdmin, CompanyManager, Technician];
}
