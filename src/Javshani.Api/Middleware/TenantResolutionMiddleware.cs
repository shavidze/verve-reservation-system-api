namespace Javshani.Api.Middleware;

using Javshani.Common.Models;
using Javshani.Common.Tenancy;

/// <summary>
/// ადგენს, რომელ ორგანიზაციას ეკუთვნის მოთხოვნა:
/// 1) <c>X-Tenant</c> header (slug), 2) Host (დომენი კატალოგში), 3) ქვედომენის პირველი ნაწილი.
/// ავთენტიკაციამდე უნდა გაეშვას, რომ ლოგინიც სწორ ბაზაზე მოხდეს.
/// </summary>
public class TenantResolutionMiddleware
{
    private static readonly string[] TenantFreePrefixes = ["/openapi", "/scalar", "/health"];

    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantCatalog catalog, ITenantContext tenantContext)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (TenantFreePrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase))
            || !path.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var tenant = await ResolveAsync(context, catalog);
        if (tenant is null)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("ორგანიზაცია ვერ მოიძებნა"));
            return;
        }

        tenantContext.Set(tenant);
        await _next(context);
    }

    private static async Task<TenantInfo?> ResolveAsync(HttpContext context, ITenantCatalog catalog)
    {
        var ct = context.RequestAborted;

        var header = context.Request.Headers[TenantClaims.Header].ToString();
        if (!string.IsNullOrWhiteSpace(header))
            return await catalog.FindBySlugAsync(header.Trim(), ct);

        var host = context.Request.Host.Host;
        var byHost = await catalog.FindByHostAsync(host, ct);
        if (byHost is not null)
            return byHost;

        var firstLabel = host.Split('.')[0];
        return host.Contains('.') ? await catalog.FindBySlugAsync(firstLabel, ct) : null;
    }
}
