using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class ConfigurableRequestSizeLimitAttribute : Attribute, IResourceFilter
{
    private readonly string _configKey;

    public ConfigurableRequestSizeLimitAttribute(string configKey)
    {
        _configKey = configKey;
    }

    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var config = context.HttpContext.RequestServices
            .GetRequiredService<IConfiguration>();

        var mb = config.GetValue<long>(_configKey);
        var maxRequestBodySizeFeature = context.HttpContext.Features
            .Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
        if (maxRequestBodySizeFeature is not null)
        {
            maxRequestBodySizeFeature.MaxRequestBodySize = mb * 1024 * 1024;
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
