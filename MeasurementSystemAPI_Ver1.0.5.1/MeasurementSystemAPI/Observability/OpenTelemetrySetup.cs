using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using MeasurementSystemAPI.Services;

namespace MeasurementSystemAPI.Observability;

public static class OpenTelemetrySetup
{
    public static WebApplicationBuilder AddMeasurementOpenTelemetry(this WebApplicationBuilder builder, string defaultServiceName)
    {
        var serviceName = Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME")
            ?? builder.Configuration["OpenTelemetry:ServiceName"]
            ?? defaultServiceName;

        var endpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
            ?? builder.Configuration["OpenTelemetry:OtlpEndpoint"];

        builder.Services.AddSingleton<ICloudObjectStorage, CloudObjectStorage>();

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName: serviceName, serviceVersion: typeof(OpenTelemetrySetup).Assembly.GetName().Version?.ToString() ?? "1.0.0")
                .AddAttributes(new KeyValuePair<string, object>[]
                {
                    new("service.namespace", "measurement"),
                }))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        options.Filter = context =>
                            !context.Request.Path.StartsWithSegments("/health");
                    })
                    .AddHttpClientInstrumentation()
                    .AddEntityFrameworkCoreInstrumentation();

                if (!string.IsNullOrWhiteSpace(endpoint))
                {
                    tracing.AddOtlpExporter();
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();

                if (!string.IsNullOrWhiteSpace(endpoint))
                {
                    metrics.AddOtlpExporter();
                }
            });

        return builder;
    }
}
