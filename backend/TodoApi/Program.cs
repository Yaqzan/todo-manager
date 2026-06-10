using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TodoApi.Data;
using TodoApi.Infrastructure;
using TodoApi.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Services (dependency injection container)
// ---------------------------------------------------------------------------

builder.Services.AddControllers().AddJsonOptions(options =>
    // Enums travel as camelCase strings ("inProgress", not 1): payloads stay
    // readable and clients don't break if enum members are ever reordered.
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

builder.Services.AddDbContext<TodoDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<ITodoService, TodoService>();

// RFC 9457 problem+json for all error responses, plus a last-resort handler for
// unhandled exceptions (logs, returns a clean 500 — no stack traces over the wire).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHealthChecks().AddDbContextCheck<TodoDbContext>();

builder.Services.AddOpenApi();

const string FrontendCors = "frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCors, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

// Fixed-window limit per client IP — a blunt but effective MVP guardrail.
var rateLimit = builder.Configuration.GetSection(RateLimitOptions.SectionName).Get<RateLimitOptions>() ?? new();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimit.PermitLimit,
                Window = TimeSpan.FromSeconds(rateLimit.WindowSeconds),
            }));
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// Middleware pipeline (order matters — requests flow top to bottom)
// ---------------------------------------------------------------------------

app.UseExceptionHandler();
app.UseCors(FrontendCors);
app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();            // machine-readable spec at /openapi/v1.json
    app.MapScalarApiReference(); // interactive API docs at /scalar/v1

    // Dev convenience: apply migrations and seed sample data at boot. In production
    // migrations belong in the deploy pipeline (one writer, explicit rollback point),
    // not in app startup where N instances would race.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<TodoDbContext>();
    await db.Database.MigrateAsync();
    await TodoSeeder.SeedAsync(db);
}

app.Run();

// Exposes the implicit Program class to WebApplicationFactory-based integration tests.
public partial class Program;
