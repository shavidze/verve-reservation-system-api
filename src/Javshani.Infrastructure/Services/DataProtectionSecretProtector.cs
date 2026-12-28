namespace Javshani.Infrastructure.Services;

using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Javshani.Application.Interfaces;
using Javshani.Common.Tenancy;

/// <summary>გასაღები ორგანიზაციის slug-ზეა მიბმული: ერთი ბაზიდან გადატანილი მნიშვნელობა სხვაგან არ იშიფრება.</summary>
public class DataProtectionSecretProtector : ISecretProtector
{
    private readonly IDataProtector _protector;

    public DataProtectionSecretProtector(IDataProtectionProvider provider, ITenantContext tenant)
    {
        _protector = provider.CreateProtector("Javshani.TenantSecrets", tenant.Required.Slug);
    }

    public string Protect(string value) => _protector.Protect(value);

    public string? Unprotect(string value)
    {
        try
        {
            return _protector.Unprotect(value);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
