using System.Buffers;
using System.Text;
using Kkdev92.Jev.Decoding;
using Kkdev92.Jev.Requests;
using Kkdev92.Jev.TestSupport;

namespace Kkdev92.Jev.Tests;

/// <summary>
/// The shared pool hands its arrays to anything in the process that asks, so one that held a
/// caller's text goes back cleared.
/// </summary>
/// <remarks>
/// An array returned on a thread is the next one of its size that thread is given, so renting again
/// straight after the call gets the array the call used.
/// </remarks>
public sealed class PooledBufferTests
{
    private static readonly string Private = string.Concat(Enumerable.Repeat("customer-4111 ", 40));

    [Fact]
    public void TheTextOfAStateIsClearedAfterTheSearchForImages()
    {
        // The escape is what makes the search unescape the string into a rented array.
        var value = Encoding.UTF8.GetBytes(Private + (char)92 + "n" + ImageReferences.Create());
        var found = new HashSet<string>(StringComparer.Ordinal);

        ImageReferences.CollectFromJson([(byte)'"', .. value, (byte)'"'], found);

        Assert.Single(found);
        var next = ArrayPool<byte>.Shared.Rent(value.Length);
        Assert.DoesNotContain("customer", Encoding.UTF8.GetString(next), StringComparison.Ordinal);
        ArrayPool<byte>.Shared.Return(next);
    }

    [Fact]
    public void ALongLabelIsClearedAfterItIsLookedUp()
    {
        var builder = new JevDecisionPlanBuilder();
        builder.AddChoice<int>("c", "q", [new(0, Private), new(1, "other")]);
        var plan = builder.Build();
        var body = Encoding.UTF8.GetBytes(new SystemOneResponseBuilder().Choice("c", Private, 0.9, (Private, 0.9), ("other", 0.1)).Build());

        var decoded = SystemOneResponseReader.Read(body, plan, 1e-6);

        Assert.Equal(0.9, decoded.Slots[0].Confidence);
        var next = ArrayPool<char>.Shared.Rent(Private.Length);
        Assert.DoesNotContain("customer", new string(next), StringComparison.Ordinal);
        ArrayPool<char>.Shared.Return(next);
    }
}
