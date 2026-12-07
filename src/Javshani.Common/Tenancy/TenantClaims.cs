namespace Javshani.Common.Tenancy;

public static class TenantClaims
{
    /// <summary>JWT claim: რომელ ორგანიზაციას ეკუთვნის ტოკენი.</summary>
    public const string Tenant = "tenant";

    /// <summary>HTTP header, რომლითაც ფრონტენდი ორგანიზაციას უთითებს.</summary>
    public const string Header = "X-Tenant";
}
