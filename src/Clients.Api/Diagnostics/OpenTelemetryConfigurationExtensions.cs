using System.Reflection;
using Infrastructure.RabbitMQ;
using Npgsql;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Clients.Api.Diagnostics;

public static class OpenTelemetryConfigurationExtensions
{
    public static WebApplicationBuilder AddOpenTelemetry(this WebApplicationBuilder builder)
    {
        const string serviceName = "Clients.Api";
        var otlpEndpoint = new Uri(builder.Configuration.GetValue<string>("OTLP_Endpoint")!);

        //builder.Services.ConfigureOpenTelemetryTracerProvider(provider => provider.SetSampler(new RateSampler(0.25)));
        //builder.Services.ConfigureOpenTelemetryTracerProvider(provider => provider.SetSampler<AlwaysOffSampler>());
        
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource =>
            {
                resource
                    .AddService(serviceName)
                    .AddAttributes(new[]
                    {
                        new KeyValuePair<string, object>("service.version",
                            Assembly.GetExecutingAssembly().GetName().Version!.ToString())
                    });
            })
            .WithTracing(tracing =>
                tracing
                    .AddAspNetCoreInstrumentation()
                    .AddGrpcClientInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddNpgsql()
                    .AddSource(RabbitMqDiagnostics.ActivitySourceName)
                    .AddRedisInstrumentation()
                    //.SetSampler(new RateSampler(0.25))
                    //.AddConsoleExporter()
                    .AddOtlpExporter(options => 
                        options.Endpoint = otlpEndpoint)
           
            ).WithMetrics(metrics =>
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddMeter("Microsoft.AspNetCore.Hosting")
                    .AddMeter("Microsoft.AspNetCore.Server.Kestrel")
                    .AddMeter(ApplicationDiagnostics.Meter.Name)
                    .AddConsoleExporter()
                    .AddOtlpExporter(options =>
                        options.Endpoint = otlpEndpoint)
            )
            .WithLogging(logging =>
            {
                logging
                    //.AddConsoleExporter()
                    .AddOtlpExporter(options => options.Endpoint = otlpEndpoint);
            }, options =>
            {
                options.IncludeFormattedMessage = true;
            });
        
        return builder;
    }
}