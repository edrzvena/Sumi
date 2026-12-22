using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Sumi.Web.Filters;

/// <summary>Answers 404 unless <c>SampleCollection:Enabled</c> is true. Testers only, never the public site.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class RequiresSampleCollectionAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue<bool>("SampleCollection:Enabled"))
            context.Result = new NotFoundResult();
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
