using System.Text.Json;
using System.Text.Json.Nodes;
using Kkdev92.Jev.CodeGen.Specifications;

namespace Kkdev92.Jev.CodeGen.Tests;

/// <summary>The committed snapshot, and copies of it with one thing changed.</summary>
internal static class SpecFixture
{
    public static RepositoryLayout Layout { get; } = RepositoryLayout.At(Locate());

    public static SpecSnapshot Committed() => SpecLoader.Load(Layout, RepositoryLayout.DefaultContract);

    /// <summary>The committed document as a mutable tree.</summary>
    public static JsonObject Document() => JsonNode.Parse(Committed().CanonicalBytes)!.AsObject();

    /// <summary>A snapshot whose document has been edited, with every companion file as committed.</summary>
    /// <remarks>
    /// The provenance is recomputed, so the edit is what is under test and not the hash check. The
    /// edited document is canonicalized but not extracted: a test that adds a description is asking
    /// whether the parser reads past it, and extraction would remove it first.
    /// </remarks>
    public static SpecSnapshot With(Action<JsonObject> edit)
    {
        var document = Document();
        edit(document);

        var upstream = JsonSerializer.SerializeToUtf8Bytes(document);
        var canonical = JsonCanonicalizer.Canonicalize(upstream);
        var committed = Committed();

        return committed with
        {
            CanonicalBytes = canonical,
            Provenance = committed.Provenance with
            {
                Upstream = UpstreamFingerprint.Of(upstream),
                Snapshot = FileFingerprint.Of(Provenance.SnapshotFileName, canonical),
            },
        };
    }

    /// <summary>A snapshot whose <c>/v1/systemone</c> headers have been edited.</summary>
    /// <remarks>
    /// The model query parameter the committed contract omits stands in the same list and is named
    /// by its place there. It is taken out of the document and off the omitted parts first, so that
    /// a header that moved or went away is what is under test.
    /// </remarks>
    public static SpecSnapshot WithHeaders(Action<JsonArray> edit)
    {
        var snapshot = With(d =>
        {
            var parameters = d["paths"]!["/v1/systemone"]!["post"]!["parameters"]!.AsArray();
            parameters.Remove(parameters.Single(p => p!["in"]!.GetValue<string>() == "query"));
            edit(parameters);
        });

        return snapshot with { PublicSurface = snapshot.PublicSurface with { Omitted = [] } };
    }

    public static JsonObject Schema(this JsonObject document, string name) => document["components"]!["schemas"]![name]!.AsObject();

    public static JsonObject Property(this JsonObject document, string schema, string property) => document.Schema(schema)["properties"]![property]!.AsObject();

    private static string Locate()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (RepositoryLayout.IsRoot(directory.FullName))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the repository root.");
    }
}
