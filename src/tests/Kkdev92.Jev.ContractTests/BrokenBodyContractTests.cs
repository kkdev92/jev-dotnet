using System.IO.Compression;
using System.Net;
using Kkdev92.Jev.TestSupport;
using Microsoft.Extensions.Time.Testing;
using static Kkdev92.Jev.ContractTests.Clients;

namespace Kkdev92.Jev.ContractTests;

/// <summary>
/// A response whose body fails while it is read: what becomes of an answer, of an error, and of a
/// call that is stopped in the same moment.
/// </summary>
public sealed class BrokenBodyContractTests
{
    /// <summary>
    /// A connection that is lost, and a body that is not in the coding its response names. A handler
    /// that decompresses, which only an application's own does, finds the second as the body is read.
    /// </summary>
    public static TheoryData<string> Breaks => ["connection lost", "response ended", "gzip", "zlib", "brotli"];

    private static HttpResponseMessage Broken(string how, HttpStatusCode status)
    {
        var plain = new MemoryStream("upstream connect error or disconnect"u8.ToArray());

        Stream body = how switch
        {
            "connection lost" => new BreakingStream(new IOException("reset by 10.0.0.1")),
            "response ended" => new BreakingStream(new HttpRequestException(HttpRequestError.ResponseEnded, "10.0.0.1")),
            "gzip" => new GZipStream(plain, CompressionMode.Decompress),
            "zlib" => new ZLibStream(plain, CompressionMode.Decompress),
            "brotli" => new BrotliStream(plain, CompressionMode.Decompress),
            _ => throw new ArgumentOutOfRangeException(nameof(how)),
        };

        return new HttpResponseMessage(status) { Content = new StreamContent(body) };
    }

    [Theory]
    [MemberData(nameof(Breaks))]
    public async Task AnAnswerThatCannotBeReadInFullIsATransportFailure(string how)
    {
        var (plan, _, _) = Plan();
        var handler = FakeHttpMessageHandler.Sequence(() => Broken(how, HttpStatusCode.OK), () => FakeResponses.Json(Answer()));

        var exception = await Assert.ThrowsAsync<JevTransportException>(() => Create(handler, o => o.AdditionalRetries = 1)
            .EvaluateAsync("text", plan, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(JevTransportFailure.ResponseBody, exception.Failure);
        Assert.Equal(JevRequestTransmission.Started, exception.Transmission);
        Assert.Null(exception.InnerException);
        Assert.DoesNotContain("10.0.0.1", exception.ToString(), StringComparison.Ordinal);

        // The service may have billed the answer that was lost, so this is not retried unasked.
        Assert.Single(handler.Requests);
    }

    [Theory]
    [MemberData(nameof(Breaks))]
    public async Task AnAnswerThatCannotBeReadInFullIsRetriedAsANetworkFailure(string how)
    {
        var (plan, _, _) = Plan();
        var handler = FakeHttpMessageHandler.Sequence(() => Broken(how, HttpStatusCode.OK), () => FakeResponses.Json(Answer()));

        var result = await Create(handler, o => { o.AdditionalRetries = 1; o.RetryNetworkFailures = true; })
            .EvaluateAsync("text", plan, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(2, result.Metadata.Attempts);
    }

    [Theory]
    [MemberData(nameof(Breaks))]
    public async Task AnErrorBodyThatCannotBeReadLeavesTheStatusAndItsRetry(string how)
    {
        var (plan, _, _) = Plan();
        HttpMessageHandler Flaky() => FakeHttpMessageHandler.Sequence(() => Broken(how, HttpStatusCode.ServiceUnavailable), () => FakeResponses.Json(Answer()));

        var exception = await Assert.ThrowsAsync<JevHttpException>(() => Create(Flaky())
            .EvaluateAsync("text", plan, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(503, exception.StatusCode);
        Assert.Null(exception.ErrorType);

        var result = await Create(Flaky(), o => o.AdditionalRetries = 1)
            .EvaluateAsync("text", plan, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(2, result.Metadata.Attempts);
    }

    /// <summary>
    /// The connection is lost because the call was stopped, or just as it was: the caller sees the
    /// stop, as it does wherever else in the call that happens.
    /// </summary>
    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task ABodyThatBreaksAsTheCallerCancelsIsTheCancellation(HttpStatusCode status)
    {
        var (plan, _, _) = Plan();
        using var caller = new CancellationTokenSource();
        var body = new BreakingStream(new IOException("aborted"), untilStopped: true);
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(status) { Content = new StreamContent(body) }));

        var call = Create(handler, o => { o.AdditionalRetries = 1; o.RetryNetworkFailures = true; }).EvaluateAsync("text", plan, cancellationToken: caller.Token);
        await body.Started.WaitAsync(TestContext.Current.CancellationToken);
        await caller.CancelAsync();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(() => call);

        Assert.Equal(caller.Token, exception.CancellationToken);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task ABodyThatBreaksAsTheDeadlinePassesIsTheTimeout(HttpStatusCode status)
    {
        var (plan, _, _) = Plan();
        var clock = new FakeTimeProvider();
        var body = new BreakingStream(new IOException("aborted"), untilStopped: true);
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(status) { Content = new StreamContent(body) }));

        var call = Create(handler, o => { o.TimeProvider = clock; o.Timeout = TimeSpan.FromSeconds(30); })
            .EvaluateAsync("text", plan, cancellationToken: TestContext.Current.CancellationToken);
        await body.Started.WaitAsync(TestContext.Current.CancellationToken);
        clock.Advance(TimeSpan.FromSeconds(30));

        var exception = await Assert.ThrowsAsync<JevTimeoutException>(() => call);

        Assert.Equal(JevRequestTransmission.Started, exception.Transmission);
        Assert.Null(exception.InnerException);
    }

    /// <summary>A handler that hands over a stream it has closed has a bug, and the network is not blamed for it.</summary>
    [Fact]
    public async Task AStreamAHandlerAlreadyClosedIsReportedAsThat()
    {
        var (plan, _, _) = Plan();
        var closed = new MemoryStream();
        closed.Dispose();
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(closed) }));

        await Assert.ThrowsAsync<ObjectDisposedException>(() => Create(handler).EvaluateAsync("text", plan, cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>A body that fails on its first read: at once, or once the call that reads it is stopped.</summary>
    private sealed class BreakingStream(Exception failure, bool untilStopped = false) : Stream
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completes when the client starts reading the body.</summary>
        public Task Started => _started.Task;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (untilStopped)
            {
                var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                await using var registration = cancellationToken.Register(stopped.SetResult);
                _started.TrySetResult();
                await stopped.Task;
            }

            throw failure;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
