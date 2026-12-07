using Microsoft.AspNetCore.Diagnostics;
using WeText.Api.Routes;
using WeText.Api.Security;
using WeText.Database;
using WeText.utils;

namespace WeText.Api;

public sealed class HttpServer(
    WeTextDb db,
    int publicPort = 7874)
{
    private static readonly ContextLogger Log = Logger.For<HttpServer>();

    public async Task RunAsync(CancellationToken ct = default)
    {
        var builder = WebApplication.CreateSlimBuilder();
        //builder.Logging.ClearProviders(); // pour le logger custom
        
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.ListenAnyIP(publicPort);
        });

        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
                policy.AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader());
        });
        
        var app = builder.Build();
        
        app.MapGet("/", () => "Hello World!");
        
        await app.RunAsync(ct);
    }
}