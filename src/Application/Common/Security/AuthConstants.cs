namespace CarStop.Application.Common.Security;

public static class AuthSchemes
{
    public const string Backoffice = "Backoffice";
    public const string AppUser = "AppUser";
}

public static class AuthPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string ClientOrAdmin = "ClientOrAdmin";
    public const string OperatorOrAbove = "OperatorOrAbove";
    public const string AppUserOnly = "AppUserOnly";
}

public static class AuthRealms
{
    public const string Backoffice = "backoffice";
    public const string AppUser = "app_user";
}

public static class AuthClaimTypes
{
    public const string Realm = "realm";
    public const string UserId = "uid";
    public const string ParkingLots = "parking_lots";
}
