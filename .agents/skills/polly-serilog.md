# Polly & Serilog C# Skill Guide

## Serilog Structured Logging in .NET 8
Configure Serilog in program startup to output structured JSON/console logs.

### Basic Initialization & Configuration
```csharp
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File("logs/soldier-.txt", rollingInterval: RollingInterval.Day)
    .Enrich.FromLogContext()
    .CreateLogger();
```

### Destruction & Structured Payload Logging
```csharp
Log.Information("Received heartbeat payload from agent {MachineName} with IP {IpAddress}", machineName, ipAddress);
```

## Polly HTTP Resilience Policies
Implement retry, wait-and-retry, and circuit breaker policies to handle network fluctuations gracefully.

### HttpClient Retry with Exponential Backoff
```csharp
using Polly;
using Polly.Retry;
using System.Net.Http;

var retryPolicy = Policy
    .Handle<HttpRequestException>()
    .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
    .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)), 
        (outcome, timespan, retryCount, context) =>
        {
            Log.Warning("HTTP call failed. Status: {StatusCode}. Retrying in {Delay}s (Attempt {Count}/3)", 
                outcome.Result?.StatusCode, timespan.TotalSeconds, retryCount);
        });
```

### Wrap Polly Policy into HttpClient execution
```csharp
var response = await retryPolicy.ExecuteAsync(async () =>
{
    var request = new HttpRequestMessage(HttpMethod.Post, "https://api.cloudcommander.com/api/heartbeat");
    return await httpClient.SendAsync(request, cancellationToken);
});
```
