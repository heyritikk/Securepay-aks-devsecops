// Import data annotation attributes ([Required], [Range], etc.) for input validation
using System.ComponentModel.DataAnnotations;

// File-scoped namespace reduces indentation and keeps the file clean
namespace SecurePay.Api.Models;

// Immutable record representing an incoming payment request from a client
public sealed record PaymentRequest(
    // Require a positive payment amount; reject 0, negative, or absurdly large values
    [property: Range(0.01, 1_000_000.00, ErrorMessage = "Amount must be between 0.01 and 1,000,000.")]
    decimal Amount,

    // Require an ISO-4217 3-letter currency code (e.g., INR, USD)
    [property: Required, StringLength(3, MinimumLength = 3, ErrorMessage = "Currency must be a 3-letter ISO code.")]
    string Currency,

    // Require a non-empty merchant identifier for auditability
    [property: Required, MinLength(3), MaxLength(64)]
    string MerchantId
);

// Immutable record returned to the caller (and cached in Redis for idempotent replays)
public sealed record PaymentResponse(
    // Unique server-generated payment transaction ID
    string PaymentId,
    // Processing outcome (e.g., "Succeeded")
    string Status,
    // Echoed validated amount
    decimal Amount,
    // Normalized uppercase currency code
    string Currency,
    // UTC timestamp when the payment was originally processed
    DateTimeOffset ProcessedAtUtc,
    // True when served from Redis cache instead of charging again
    bool IdempotentReplay
);