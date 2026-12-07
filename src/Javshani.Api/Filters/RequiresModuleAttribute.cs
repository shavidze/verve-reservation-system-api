namespace Javshani.Api.Filters;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

/// <summary>
/// endpoint-ი ხელმისაწვდომია მხოლოდ მაშინ, თუ ორგანიზაციას ეს მოდული ჩართული აქვს.
/// გამორთულ მოდულზე აბრუნებს 404-ს, რომ API-მ არ გასცეს, რა მოდულები არსებობს.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequiresModuleAttribute : Attribute, IAsyncActionFilter
{
    public RequiresModuleAttribute(string moduleKey)
    {
        ModuleKey = moduleKey;
    }

    public string ModuleKey { get; }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var tenant = context.HttpContext.RequestServices.GetRequiredService<ITenantContext>().Current;
        if (tenant is null || !tenant.HasModule(ModuleKey))
        {
            context.Result = new NotFoundObjectResult(ApiResponse<object>.Fail("ეს ფუნქცია ჩართული არ არის"));
            return;
        }

        await next();
    }
}
