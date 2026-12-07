namespace Javshani.Common.Tenancy;

/// <summary>
/// მიმდინარე ორგანიზაცია. HTTP მოთხოვნაში middleware ავსებს,
/// ფონურ სამუშაოებში კი თითოეული ორგანიზაციისთვის ხელით ივსება.
/// </summary>
public interface ITenantContext
{
    TenantInfo? Current { get; }

    /// <summary>მიმდინარე ორგანიზაცია; თუ არ არის, აგდებს შეცდომას.</summary>
    TenantInfo Required { get; }

    void Set(TenantInfo tenant);
}

public sealed class TenantContext : ITenantContext
{
    public TenantInfo? Current { get; private set; }

    public TenantInfo Required =>
        Current ?? throw new InvalidOperationException("ორგანიზაცია არ არის განსაზღვრული");

    public void Set(TenantInfo tenant) => Current = tenant;
}
