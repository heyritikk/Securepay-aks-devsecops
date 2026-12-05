// Required for health check response formatting and status codes
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
// Required for [FromHeader] and [FromBody] parameter binding
using Microsoft.AspNetCore.Mvc;
// Required for DataAnnotations validation on Minimal API DTOs
using System.ComponentModel.DataAnnotations;
// Redis multiplexer for DI registration
using StackExchange.Redis;
// Our models and Redis idempotency service
using SecurePay.Api.Models;
using SecurePay.Api.Services;

// Create the WebApplication builder (loads appsettings, env vars, and user-secrets automatically)
var builder = WebApplication.CreateBuilder(args);

// Read Redis connection string from config/env/KeyVault — NEVER hardcode credentials in code
string redisConnection = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";

// Register StackExchange.Redis ConnectionMultiplexer as a Singleton (thread-safe, reuses TCP sockets)
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(redisConnection));

// Register our idempotency service as Scoped (one lightweight wrapper per HTTP request)
builder.Services.AddScoped<IIdempotencyService, RedisIdempotencyService>();

// Register standardized RFC 7807 ProblemDetails so errors never leak raw stack traces
builder.Services.AddProblemDetails();

// Register Kubernetes-ready health checks; "ready" tag verifies Redis connectivity
builder.Services.AddHealthChecks()
    .AddRedis(redisConnection, name: "redis", tags: ["ready"]);

var app = builder.Build();

// Return structured ProblemDetails on unhandled exceptions in all environments
app.UseExceptionHandler();

// Liveness probe (/health/live): returns 200 OK if the .NET process itself is alive (no external checks)
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// Readiness probe (/health/ready): returns 200 OK only if Redis is reachable (AKS stops routing traffic if 503)
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

// Payment creation endpoint protected by mandatory Idempotency-Key header
app.MapPost("/api/v1/payments", async (
    [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
    [FromBody] PaymentRequest request,
    IIdempotencyService idempotencyService,
    ILogger<Program> logger) =>
{
    // 1. Reject requests missing an Idempotency-Key to prevent accidental double-charges
    if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
    {
        return Results.Problem(
            title: "Invalid or missing Idempotency-Key header.",
            statusCode: StatusCodes.Status400BadRequest);
    }

    // 2. Validate DTO DataAnnotations explicitly (Minimal APIs don't auto-validate without a filter)
    var validationResults = new List<ValidationResult>();
    if (!Validator.TryValidateObject(request, new ValidationContext(request), validationResults, validateAllProperties: true))
    {
        return Results.ValidationProblem(
            validationResults.ToDictionary(
                v => v.MemberNames.FirstOrDefault() ?? "Request",
                v => new[] { v.ErrorMessage ?? "Invalid value." }));
    }

    // 3. Check Redis: if this Idempotency-Key was already processed, return cached response immediately
    PaymentResponse? existing = await idempotencyService.GetAsync(idempotencyKey);
    if (existing is not null)
    {
        // Log only non-sensitive metadata (never log card/user PII or secrets)
        logger.LogInformation("Idempotent replay served for PaymentId {PaymentId}", existing.PaymentId);
        return Results.Ok(existing);
    }

    // 4. Process new payment (simulated gateway call for Project #2)
    var response = new PaymentResponse(
        PaymentId: $"pay_{Guid.NewGuid():N}",
        Status: "Succeeded",
        Amount: request.Amount,
        Currency: request.Currency.ToUpperInvariant(),
        ProcessedAtUtc: DateTimeOffset.UtcNow,
        IdempotentReplay: false
    );

    // 5. Store result atomically in Redis (SET NX) for future retries
    bool stored = await idempotencyService.TryStoreAsync(idempotencyKey, response);
    if (!stored)
    {
        // Handles rare concurrent race where two identical requests arrived in the same millisecond
        PaymentResponse? winner = await idempotencyService.GetAsync(idempotencyKey);
        return winner is not null ? Results.Ok(winner) : Results.StatusCode(StatusCodes.Status409Conflict);
    }

    logger.LogInformation("Processed new payment {PaymentId} for merchant {MerchantId}", response.PaymentId, request.MerchantId);
    return Results.Created($"/api/v1/payments/{response.PaymentId}", response);
});

// Start Kestrel web server
app.Run();