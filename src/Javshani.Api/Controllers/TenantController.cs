namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

/// <summary>
/// მიმდინარე ორგანიზაციის საჯარო ინფორმაცია ფრონტენდისთვის:
/// სახელი, დარგი, ჩართული მოდულები, ტერმინოლოგია და ბრენდინგი.
/// </summary>
[Route("api/tenant")]
public class TenantController : BaseApiController
{
    private readonly ITenantContext _tenant;

    public TenantController(ITenantContext tenant)
    {
        _tenant = tenant;
    }

    [HttpGet]
    [AllowAnonymous]
    public ActionResult<ApiResponse<TenantPublicDto>> Get()
    {
        var t = _tenant.Required;
        var template = IndustryTemplates.For(t.Industry);
        return OkResponse(new TenantPublicDto(
            t.Slug,
            t.Name,
            t.Industry.ToString(),
            t.Modules.OrderBy(m => m).ToList(),
            template.Terminology,
            t.Branding));
    }
}

public record TenantPublicDto(
    string Slug,
    string Name,
    string Industry,
    IReadOnlyList<string> Modules,
    IReadOnlyDictionary<string, string> Terminology,
    TenantBranding Branding);
