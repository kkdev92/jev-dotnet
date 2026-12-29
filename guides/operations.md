# Handle failures and inspect traces

[Jev](../README.md) · [All guides](README.md)

A timeout can occur after the service processed a request. Review billing implications before sending it again.

## Handle errors

```csharp
try
{
    var result = await client.EvaluateAsync(text, plan, cancellationToken: ct);
}
catch (JevHttpException ex) when (ex.IsRateLimited || ex.IsOverloaded)
{
    // RetryAfter is what the service asked for, when it said.
    await Task.Delay(ex.RetryAfter ?? TimeSpan.FromSeconds(5), ct);
}
catch (JevHttpException ex) when (ex.StatusCode is 401 or 403)
{
    // The key was wrong or not allowed. ex.Message never contains it.
}
catch (JevProtocolException ex)
{
    // A 200 whose body did not answer the plan. ex.Error says how; the call was probably billed.
}
catch (JevTimeoutException ex)
{
    // The whole-call deadline passed. ex.Transmission says whether the request may have been processed.
}
```

Every `JevException` carries `Transmission` — whether the request was not sent, answered, or may
have been processed — because that is what decides whether trying again could spend twice. Each
exception type's XML documentation says exactly when it is thrown.

## Observe

The SDK publishes one `ActivitySource` and one `Meter`, both named `Kkdev92.Jev`
(`JevDiagnostics.ActivitySourceName` and `JevDiagnostics.MeterName`). Any tracing or metrics
pipeline subscribes to them by that name, and with nothing listening they cost next to nothing:

```csharp
using System.Diagnostics;

ActivitySource.AddActivityListener(new ActivityListener
{
    ShouldListenTo = source => source.Name == JevDiagnostics.ActivitySourceName,
    Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
    ActivityStopped = activity => Console.WriteLine($"{activity.OperationName}: {activity.Duration}"),
});
```

One activity per call, and five instruments: duration, calls in flight, time queued, retries and
token usage. Tags are the operation, the outcome, the exception type, the status, sizes, attempts,
token counts and their type, and the request id — never content. The SDK writes no logs of its
own; with the DI package, `IHttpClientFactory` logs each request's method and URL, as it does for
every client it creates, and redacts header values unless told otherwise.
