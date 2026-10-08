var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "TripPlanner API"));
}

app.MapHealthChecks("/api/health");
app.MapGet("/api/hello", () => "Hello from TripPlanner");

app.Run();