using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Code101.Kit;

// The numbers behind one HTTP dependency. They come from configuration (section Resilience:<name>), so an operator can change them
// without a new build, and Validate refuses combinations that cannot work: better a failed start than a breaker that never opens.
public sealed class ResilienceSettings
{
    public int AttemptTimeoutSeconds { get; init; } = 2;
    public int TotalTimeoutSeconds { get; init; } = 6;
    public int MaxRetries { get; init; } = 2;
    public int RetryDelayMilliseconds { get; init; } = 200;
    public double BreakerFailureRatio { get; init; } = 0.5;
    public int BreakerMinimumThroughput { get; init; } = 5;
    public int BreakerSamplingSeconds { get; init; } = 10;
    public int BreakerBreakSeconds { get; init; } = 15;
    public int MaxConcurrent { get; init; } = 20;

    public void Validate(string name)
    {
        void Require(bool ok, string message)
        {
            if (!ok)
            {
                throw new InvalidOperationException($"Resilience:{name} is not valid: {message}");
            }
        }

        Require(AttemptTimeoutSeconds >= 1, "AttemptTimeoutSeconds must be at least 1.");
        Require(TotalTimeoutSeconds > AttemptTimeoutSeconds, "TotalTimeoutSeconds must be greater than AttemptTimeoutSeconds.");
        Require(MaxRetries is >= 0 and <= 5, "MaxRetries must be between 0 and 5.");
        Require(RetryDelayMilliseconds >= 1, "RetryDelayMilliseconds must be at least 1.");
        Require(BreakerFailureRatio is > 0 and <= 1, "BreakerFailureRatio must be above 0 and at most 1.");
        Require(BreakerMinimumThroughput >= 2, "BreakerMinimumThroughput must be at least 2.");
        Require(BreakerSamplingSeconds >= 2 * AttemptTimeoutSeconds, "BreakerSamplingSeconds must be at least twice AttemptTimeoutSeconds.");
        Require(BreakerBreakSeconds >= 1, "BreakerBreakSeconds must be at least 1.");
        Require(MaxConcurrent >= 1, "MaxConcurrent must be at least 1.");
    }
}

public static class ResilienceSetup
{
    // Wraps every call of one HttpClient in the standard pipeline, from the outside in:
    //   total timeout -> retry (with jitter) -> bulkhead (concurrency limit) -> circuit breaker -> timeout per attempt.
    // A failed call is retried up to MaxRetries times; when too many calls fail the breaker opens and the next calls fail at once.
    public static IHttpClientBuilder AddKitResilience(this IHttpClientBuilder client, IConfiguration configuration, string name)
    {
        var settings = configuration.GetSection($"Resilience:{name}").Get<ResilienceSettings>() ?? new ResilienceSettings();
        settings.Validate(name);

        client.AddStandardResilienceHandler(options =>
        {
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(settings.AttemptTimeoutSeconds);
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(settings.TotalTimeoutSeconds);

            options.Retry.MaxRetryAttempts = settings.MaxRetries;
            options.Retry.Delay = TimeSpan.FromMilliseconds(settings.RetryDelayMilliseconds);
            options.Retry.BackoffType = DelayBackoffType.Exponential;
            options.Retry.UseJitter = true;
            // Only a safe request is repeated: POST, PUT, PATCH and DELETE are never retried by this pipeline.
            options.Retry.DisableForUnsafeHttpMethods();

            options.CircuitBreaker.FailureRatio = settings.BreakerFailureRatio;
            options.CircuitBreaker.MinimumThroughput = settings.BreakerMinimumThroughput;
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(settings.BreakerSamplingSeconds);
            options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(settings.BreakerBreakSeconds);

            // The bulkhead: at most MaxConcurrent calls to this dependency at the same time, and no waiting line.
            options.RateLimiter.DefaultRateLimiterOptions.PermitLimit = settings.MaxConcurrent;
            options.RateLimiter.DefaultRateLimiterOptions.QueueLimit = 0;
        });
        return client;
    }
}
