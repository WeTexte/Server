using Microsoft.AspNetCore.Diagnostics;
using WeText.Api.Routes;
using WeText.Api.Security;
using WeText.Database;
using WeText.utils;

namespace WeText.Api;

public sealed class HttpServer(
    WeTextDb db,
    JwtValidator jwtValidator,
    string serverName = "Serveur WeText",
    int publicPort = 7874)
{
    private static readonly ContextLogger Log = Logger.For<HttpServer>();

    public async Task RunAsync(CancellationToken ct = default)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders(); // pour le logger custom
        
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
        app.UseCors();
        
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
                (int status, string message) = exception switch
                {
                    ArgumentOutOfRangeException => (500, "Internal server error."),
                    UnauthorizedAccessException e => (403, e.Message),
                    KeyNotFoundException e => (404, e.Message),
                    ArgumentException e => (400, e.Message),
                    _ => (500, "Internal server error.")
                };

                if (status == 500 && exception is not null)
                    Log.Error("Unhandled HTTP pipeline exception.", exception);

                context.Response.StatusCode = status;
                await context.Response.WriteAsJsonAsync(new { status, message });
            });
        });
        
        // app.MapGet("/", () => "Hello World!");
        var apiGroup = app.MapGroup("/api/v1").AddEndpointFilter(CreateJwtFilter());
        apiGroup.MapMessageRoutes(db);
        apiGroup.MapNodeRoutes(db, serverName);
        
        await app.RunAsync(ct);
    }
    
    private Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>> CreateJwtFilter() =>
        async (context, next) =>
        {
            var http = context.HttpContext;
            string? authHeader = http.Request.Headers.Authorization;

            if (string.IsNullOrWhiteSpace(authHeader) ||
                !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Json(
                    new { status = 401, message = "Missing or invalid Authorization header." },
                    statusCode: 401);
            }

            string token = authHeader["Bearer ".Length..].Trim();
            var claims = jwtValidator.ValidateToken(token);
            if (claims is null)
            {
                return Results.Json(
                    new { status = 401, message = "Invalid or expired JWT token." },
                    statusCode: 401);
            }

            var existingUser = db.Users.GetByUuid(claims.Uuid);
            if (existingUser is { IsBanned: true })
            {
                return Results.Json(
                    new { status = 403, message = "Access denied: you are banned from this server." },
                    statusCode: 403);
            }

            http.Items["JwtClaims"] = claims;
            return await next(context);
        };
}