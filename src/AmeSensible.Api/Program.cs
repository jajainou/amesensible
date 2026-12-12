using System.Text.Json.Serialization;
using AmeSensible.Api.Authorization;
using AmeSensible.Api.Middlewares;
using AmeSensible.Api.Services;
using AmeSensible.Application;
using AmeSensible.Application.ServiceInterfaces;
using AmeSensible.Infrastructure;
using AmeSensible.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;

// Docker HEALTHCHECK: the image has no curl, so the application checks the running instance itself.
if (args.Contains("--healthcheck"))
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
    try
    {
        var port = Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS") ?? "8080";
        return (await http.GetAsync($"http://localhost:{port}/health")).IsSuccessStatusCode ? 0 : 1;
    }
    catch (Exception)
    {
        return 1;
    }
}

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<ApplicationExceptionHandler>();

// All authentication goes through the IDP (Keycloak).
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var keycloak = builder.Configuration.GetSection("Keycloak");
        options.Authority = keycloak["Authority"];
        options.Audience = keycloak["Audience"];
        // Inside docker the API reaches Keycloak through the internal network while tokens carry the public issuer.
        if (keycloak["MetadataAddress"] is { Length: > 0 } metadataAddress)
            options.MetadataAddress = metadataAddress;
        options.RequireHttpsMetadata = keycloak.GetValue("RequireHttpsMetadata", !builder.Environment.IsDevelopment());
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "preferred_username";
        // Realm roles are flattened in a "roles" claim by a protocol mapper of the realm.
        options.TokenValidationParameters.RoleClaimType = "roles";
    });
builder.Services.AddAmeSensibleAuthorization();

builder.Services.AddAmeSensibleRateLimits();

builder.Services.AddOutputCache();
builder.Services.AddHealthChecks().AddDbContextCheck<AmeSensibleDbContext>("database");

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    // The API is only reachable through the reverse proxy of the docker network.
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddOpenApiDocument(settings => settings.Title = "ÂmeSensible API");

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi();
}
else
{
    app.UseHsts();
}

if (app.Configuration.GetValue("UseHttpsRedirection", true))
    app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseOutputCache();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous().DisableRateLimiting();

app.Run();
return 0;

public partial class Program;
