namespace Javshani.Persistence;

public class TenancyOptions
{
    public const string SectionName = "Tenancy";

    /// <summary>
    /// ორგანიზაციის ბაზის connection string-ის შაბლონი. <c>{database}</c> იცვლება
    /// ორგანიზაციის ბაზის სახელით. მაგ.: "Server=tcp:x.database.windows.net;Initial Catalog={database};..."
    /// </summary>
    public string TenantConnectionTemplate { get; set; } = string.Empty;

    /// <summary>რამდენ ხანს ინახება ორგანიზაციების სია მეხსიერებაში.</summary>
    public int CacheSeconds { get; set; } = 60;

    public string BuildConnectionString(string databaseName)
    {
        if (string.IsNullOrWhiteSpace(TenantConnectionTemplate))
            throw new InvalidOperationException("Tenancy:TenantConnectionTemplate არ არის მითითებული");
        if (!TenantConnectionTemplate.Contains("{database}"))
            throw new InvalidOperationException("Tenancy:TenantConnectionTemplate-ში {database} აკლია");
        return TenantConnectionTemplate.Replace("{database}", databaseName);
    }
}
