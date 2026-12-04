using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Http.Resilience;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;
using Anthropic;
using Google.GenAI;
using OpenAI;
using System.ClientModel;
using Microsoft.AspNetCore.DataProtection;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Data.Contexts;
using TripPlanner.Api.Models;
using TripPlanner.Api.Repositories.Interfaces;
using TripPlanner.Api.Repositories;
using TripPlanner.Api.Services.Interfaces;
using TripPlanner.Api.Services;
using TripPlanner.Api.Options;
using TripPlanner.Api.Services.External;
using TripPlanner.Api.Services.Agent;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddOptions<ExternalApisOptions>()
    .Bind(builder.Configuration.GetSection(ExternalApisOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Geoapify.ApiKey),
              "ExternalApis:Geoapify:ApiKey is missing. Set it with dotnet user-secrets or .env.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.OpenRouteService.ApiKey),
              "ExternalApis:OpenRouteService:ApiKey is missing. Set it with dotnet user-secrets or .env.")
    .ValidateOnStart();

builder.Services.AddOptions<LlmOptions>()
    .Bind(builder.Configuration.GetSection(LlmOptions.SectionName))
    .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
              "Llm:ApiKey is missing. Set it with dotnet user-secrets or .env.")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Model),
              "Llm:Model is missing. Set it in appsettings.json.")
    .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _),
              "Llm:BaseUrl must be an absolute URL, e.g. https://api.groq.com/openai/v1/.")
    .ValidateOnStart();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

// Login cookies are encrypted with these keys. In Docker they go to a volume,
// so rebuilding the container (= every update) doesn't log everyone out.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrEmpty(keysPath))
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITripRepository, TripRepository>();
builder.Services.AddScoped<ITripService, TripService>();
builder.Services.AddScoped<TripPlannerTools>();
builder.Services.AddScoped<ITripAgent, TripAgent>();

// Each attempt gets 10 s; slow/failed attempts (timeouts, 5xx, 429) are retried, 25 s total
static void ConfigureResilience(HttpStandardResilienceOptions o)
{
    o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
    o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(25);
}

builder.Services.AddMemoryCache();
builder.Services.AddTransient<ExternalApiErrorHandler>();

builder.Services.AddHttpClient<IGeocodingService, GeocodingService>((sp, client) =>
{
    var apis = sp.GetRequiredService<IOptions<ExternalApisOptions>>().Value;
    client.BaseAddress = new Uri(apis.Geoapify.BaseUrl);
})
.AddHttpMessageHandler<ExternalApiErrorHandler>()
.AddStandardResilienceHandler(ConfigureResilience); // added last = closest to the network, so it retries raw 5xx/429/timeouts

builder.Services.AddHttpClient<IPlacesService, PlacesService>((sp, client) =>
{
    var apis = sp.GetRequiredService<IOptions<ExternalApisOptions>>().Value;
    client.BaseAddress = new Uri(apis.Geoapify.BaseUrl);
})
.AddHttpMessageHandler<ExternalApiErrorHandler>()
.AddStandardResilienceHandler(ConfigureResilience); // added last = closest to the network, so it retries raw 5xx/429/timeouts

builder.Services.AddHttpClient<IWeatherService, WeatherService>((sp, client) =>
{
    var apis = sp.GetRequiredService<IOptions<ExternalApisOptions>>().Value;
    client.BaseAddress = new Uri(apis.OpenMeteo.BaseUrl);
})
.AddHttpMessageHandler<ExternalApiErrorHandler>()
.AddStandardResilienceHandler(ConfigureResilience); // added last = closest to the network, so it retries raw 5xx/429/timeouts

builder.Services.AddHttpClient<IRoutingService, RoutingService>((sp, client) =>
{
    var apis = sp.GetRequiredService<IOptions<ExternalApisOptions>>().Value;
    client.BaseAddress = new Uri(apis.OpenRouteService.BaseUrl);
    // ORS takes the key in a header (not the URL), so it never shows up in logged URLs.
    // WithoutValidation: the bare key has no "Bearer" scheme, which .NET's strict Authorization parser rejects
    client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", apis.OpenRouteService.ApiKey);
})
.AddHttpMessageHandler<ExternalApiErrorHandler>()
.AddStandardResilienceHandler(ConfigureResilience); // added last = closest to the network, so it retries raw 5xx/429/timeouts

builder.Services.AddHttpClient<ICurrencyService, CurrencyService>((sp, client) =>
{
    var apis = sp.GetRequiredService<IOptions<ExternalApisOptions>>().Value;
    client.BaseAddress = new Uri(apis.Frankfurter.BaseUrl);
})
.AddHttpMessageHandler<ExternalApiErrorHandler>()
.AddStandardResilienceHandler(ConfigureResilience); // added last = closest to the network, so it retries raw 5xx/429/timeouts

builder.Services.AddHttpClient<IPlaceDetailsService, PlaceDetailsService>((sp, client) =>
{
    var apis = sp.GetRequiredService<IOptions<ExternalApisOptions>>().Value;
    client.BaseAddress = new Uri(apis.Wikipedia.BaseUrl);
    // Wikimedia blocks requests without a descriptive User-Agent (403)
    client.DefaultRequestHeaders.UserAgent.ParseAdd("TripPlanner/0.1 (Erasmus student project; https://github.com/mazvydiekas/TripPlanner)");
})
.AddHttpMessageHandler<ExternalApiErrorHandler>()
.AddStandardResilienceHandler(ConfigureResilience); // added last = closest to the network, so it retries raw 5xx/429/timeouts

// Provider chosen in config (Llm:Provider); everything after this only sees IChatClient
builder.Services.AddChatClient(sp =>
{
    var llm = sp.GetRequiredService<IOptions<LlmOptions>>().Value;

    return llm.Provider switch
    {
        // Native Gemini API: keeps the thought signatures Gemini 3 models need for tool calls
        LlmProviders.Gemini => new Client(apiKey: llm.ApiKey).AsIChatClient(llm.Model),

        // Official Anthropic SDK: its IChatClient adapter handles tools and the JSON schema (structured output);
        // it retries 429 / 5xx twice by itself. MaxOutputTokens: room for a multi-day plan in one answer.
        LlmProviders.Anthropic => new AnthropicClient { ApiKey = llm.ApiKey }
            .AsIChatClient(llm.Model, defaultMaxOutputTokens: 8000),

        // Any OpenAI-compatible endpoint (Groq, Ollama, Gemini 2.x via /openai/...)
        _ => new OpenAIClient(
                new ApiKeyCredential(llm.ApiKey!),
                new OpenAIClientOptions { Endpoint = new Uri(llm.BaseUrl) })
            .GetChatClient(llm.Model)
            .AsIChatClient()
    };
})
// Runs the tool loop: model asks for a tool -> run it -> send the result back -> repeat (max 10 rounds)
.UseFunctionInvocation(configure: f =>
{
    f.MaximumIterationsPerRequest = 10;
    f.IncludeDetailedErrors = builder.Environment.IsDevelopment(); // exception messages go to the LLM only in dev
})
.UseLogging();

builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

// Create / update the database tables on startup (dev and production)
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "TripPlanner API"));
}

// Built React app (wwwroot, copied in by the Dockerfile): "/" → index.html, plus its JS / CSS files
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/api/health");

// Unknown API URLs stay a real 404 (not the React page)
app.MapFallback("/api/{**rest}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
