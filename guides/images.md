# Ask about an image

[Jev](../README.md) · [All guides](README.md)

Image and box questions use experimental APIs. Use synthetic images and review the service limits.

## Images and box questions (experimental)

TypeSafe marks images and box questions as experimental: the request format, the answers and the
limits can change between its releases, and so can the members of this SDK that use them —
`JevImage`, `AddImage`, `AddBox`, `BoxAnswer` and the overloads that take images. They are marked
`[Experimental("JEV001")]`, so using one is a compile error until you opt in:

```xml
<PropertyGroup>
  <NoWarn>$(NoWarn);JEV001</NoWarn>
</PropertyGroup>
```

This example assumes a configured `JevClient` named `client`. Running it sends the image to the service and can incur a charge.

An image travels with the request, and you write its reference — a string the SDK makes —
wherever the image belongs; the model receives the image in its place:

```csharp
var photo = JevImage.FromBytes(File.ReadAllBytes("counter.jpg"));   // PNG or JPEG

var builder = new JevDecisionPlanBuilder();
var visible = builder.AddNoul("mug_visible", "Is there a coffee mug in `photo`?");
var mug = builder.AddBox("mug", "the coffee mug in `photo`");
var plan = builder.Build();

var state = JevContent.FromJson($$"""{"photo":"{{photo.Reference}}"}""");
var result = await client.EvaluateContentAsync(state, [photo], plan);

// Choose a threshold for your application. This value is illustrative.
if (result.Get(visible).Probability >= 0.9)
{
    var box = result.Get(mug);
    Console.WriteLine($"Top left: {box.Left}, {box.Top}");
}
```

A box answer is always four edges — there is no "not found" — so ask a noul beside it, as above,
and ignore the box when the noul says no. To crop or draw, multiply `Left` and `Right` by the
image's width and `Top` and `Bottom` by its height. Edges that cross are reported like any other
inconsistency, as `JevConsistencyCheck.BoxEdgeOrder`.

An image a question shows — a badge photo to match against, say — belongs to the plan instead:
write its reference in the question's instructions or criteria, add it with
`builder.AddImage(badge)`, and every call sends it.

A request with an image or a box question is sent as `multipart/form-data`, with the header
`TypeSafe-Danger-Zone-Images: true`. Before anything is sent, the SDK refuses images and references
that do not match — an image no text references, a reference whose image is not sent — and a box
question with no image to look at. Images count towards `JevClientOptions.MaxRequestBodyBytes`,
4 MiB by default, which applies to the whole form; raise it for larger images. The sizes TypeSafe
accepts are on its [images page](https://docs.typesafe.ai/images).
