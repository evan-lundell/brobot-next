using Brobot.Configuration;
using Brobot.HostedServices;
using Brobot.Middleware;
using Brobot.Services;
using Brobot.Shared.Requests;
using Brobot.Shared.Responses;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Serilog;

namespace Brobot;

public static class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        CreateServices(builder, args);
        var app = builder.Build();
        ConfigureMiddleware(app);
        app.Run();
    }

    private static void CreateServices(WebApplicationBuilder builder, string[] args)
    {
        builder.Services.AddBrobotOptions(builder.Configuration);
        builder.Services.AddControllersWithViews();
        builder.Services.AddRazorPages();

        var generalOptions = builder.Configuration.GetSection(GeneralOptions.SectionName).Get<GeneralOptions>()!;
        var loggerConfig = new LoggerConfiguration()
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext()
            .WriteTo.Console();

        if (!string.IsNullOrWhiteSpace(generalOptions.SeqUrl))
        {
            loggerConfig.WriteTo.Seq(generalOptions.SeqUrl);
        }

        Log.Logger = loggerConfig.CreateLogger();
        
        builder.Services
            .AddEndpointsApiExplorer()
            .AddSwaggerGen(c =>
            {
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    In = ParameterLocation.Header,
                    Description = "Please enter a valid token",
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    BearerFormat = "JWT",
                    Scheme = "Bearer"
                });
                c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
            })
            .AddBrobotInfrastructure(builder.Configuration)
            .AddUserManagement(builder.Configuration)
            .AddBrobotServices(builder.Configuration)
            .AddHostedService<MigrationsHostedService>()
            .AddDiscordClient()
            .AddSerilog();

        if (!args.Contains("--no-jobs"))
        {
            builder.Services.AddJobs(builder.Configuration);
        }

        if (!args.Contains("--no-bot"))
        {
            builder.Services.AddDiscordBot();
        }
    }

    private static void ConfigureMiddleware(WebApplication app)
    {
        // Must be first to correctly handle X-Forwarded-* headers from reverse proxy
        var forwardedHeadersOptions = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
        };
        // Trust all proxies in Docker network (nginx-proxy won't be on localhost)
        forwardedHeadersOptions.KnownIPNetworks.Clear();
        forwardedHeadersOptions.KnownProxies.Clear();
        app.UseForwardedHeaders(forwardedHeadersOptions);
        
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
            app.UseExceptionHandler("/error-development");
        }
        else
        {
            app.UseExceptionHandler("/error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseBlazorFrameworkFiles();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseMiddleware<DiscordUserMiddleware>();
        app.MapRazorPages();
        app.MapControllers();

        if (app.Environment.IsDevelopment())
        {
            app.MapPost("/auth/dev-login", async (
                DevLoginRequest request,
                IAuthService authService,
                IJwtService jwtService,
                HttpContext http,
                IOptions<GeneralOptions> generalOptions,
                CancellationToken ct) =>
            {
                if (!generalOptions.Value.EnableDevLogin)
                {
                    return Results.Unauthorized();
                }
                var result = await authService.GetOrCreateApplicationUserAsync(request.DiscordUserId, ct);
                if (!result.Succeeded)
                {
                    return Results.Ok(new LoginResponse { Succeeded = false, Errors = [result.ErrorMessage!] });
                }

                var token = jwtService.CreateJwt(result.User!, result.DiscordUser!, result.Roles!);
                http.Response.Cookies.Append("refreshCookie", result.User!.SecurityStamp!, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTime.UtcNow.AddDays(7)
                });
                return Results.Ok(new LoginResponse { Succeeded = true, Token = token });
            });
        }

        app.MapFallbackToFile("index.html");
    }
}
