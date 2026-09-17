namespace FptuXperience.Admin.Domain.Security;

public static class AppRoles
{
    public const string Admin = "ADMIN";
    public const string StudentAffairsAdmin = "STUDENT_AFFAIRS_ADMIN";
}

public static class AuthorizationPolicies
{
    public const string SystemAdminOnly = "SystemAdminOnly";
    public const string StudentAffairsOnly = "StudentAffairsOnly";
    public const string BackofficeUser = "BackofficeUser";
}
