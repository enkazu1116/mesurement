using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;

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
        context.HttpContext.Features
            .Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>()!
            .MaxRequestBodySize = mb * 1024 * 1024;
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
