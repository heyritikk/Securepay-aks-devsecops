// JSON serializer used to store/retrieve structured PaymentResponse objects in Redis
using System.Text.Json;
// StackExchange.Redis provides high-performance, multiplexed Redis access
using StackExchange.Redis;
// Reference our PaymentResponse DTO
using SecurePay.Api.Models;

namespace SecurePay.Api.Services;

// Interface enables unit testing with mocks (no real Redis needed in CI unit tests)
public interface IIdempotencyService
{
    // Checks Redis for an existing payment response matching the client's idempotency key
    Task<PaymentResponse?> GetAsync(string idempotencyKey);

    // Atomically stores the payment response in Redis with a 24-hour expiration (TTL)
    Task<bool> TryStoreAsync(string idempotencyKey, PaymentResponse response);
}

// Sealed class prevents unintended inheritance and enables JIT devirtualization
public sealed class RedisIdempotencyService : IIdempotencyService
{
    // Namespace prefix prevents key collisions if Redis is shared across environments
    private const string KeyPrefix = "securepay:idempotency:";

    // Retain idempotency records for 24 hours to block duplicate retries
    private static readonly TimeSpan RecordTtl = TimeSpan.FromHours(24);

    // Multiplexer is thread-safe and designed to be shared as a Singleton
    private readonly IConnectionMultiplexer _redis;

    // Constructor injection ensures testability and clean DI lifecycle
    public RedisIdempotencyService(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task<PaymentResponse?> GetAsync(string idempotencyKey)
    {
        // Obtain lightweight handle to the default Redis logical database (db 0)
        IDatabase db = _redis.GetDatabase();

        // Fetch cached JSON string by namespaced key
        RedisValue cached = await db.StringGetAsync($"{KeyPrefix}{idempotencyKey}");

        // Cache miss: this is a brand-new payment request
        if (cached.IsNullOrEmpty)
        {
            return null;
        }

        // Deserialize stored response and mark IdempotentReplay = true for caller visibility
        PaymentResponse? stored = JsonSerializer.Deserialize<PaymentResponse>(cached.ToString());
        return stored is null ? null : stored with { IdempotentReplay = true };
    }

    public async Task<bool> TryStoreAsync(string idempotencyKey, PaymentResponse response)
    {
        IDatabase db = _redis.GetDatabase();

        // Serialize response DTO to compact JSON
        string payload = JsonSerializer.Serialize(response);

        // When.NotExists executes Redis SET NX — atomic lock-free protection against race conditions
        return await db.StringSetAsync(
            key: $"{KeyPrefix}{idempotencyKey}",
            value: payload,
            expiry: RecordTtl,
            when: When.NotExists
        );
    }
}