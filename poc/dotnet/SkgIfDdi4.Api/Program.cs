// Proof of concept for issues #3 and #5: SKG-IF /products with optional DDI 4,
// selected by a JSON-LD profile in the Accept header. See docs/delivery.md.
using System.Text.Json.Nodes;
using Microsoft.Net.Http.Headers;

const string DdiProfile = "https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1";
const string LdJson = "application/ld+json";
const string BaseIri = "https://example.org/skg-if/";

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var examples = Path.Combine(AppContext.BaseDirectory, "examples");
var plainDoc = JsonNode.Parse(File.ReadAllText(Path.Combine(examples, "product-skg-if.jsonld")))!;
var ddiDoc = JsonNode.Parse(File.ReadAllText(Path.Combine(examples, "product-skg-if-ddi4.jsonld")))!;

// Every response varies by Accept, including errors, so caches never mix variants.
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.Vary = "Accept";
    await next();
});

app.MapGet("/products/{id}", (string id, HttpRequest req) =>
{
    var variant = Negotiate(req);
    if (variant is null) return NotAcceptable();

    var doc = variant == Variant.Ddi ? ddiDoc : plainDoc;
    var product = doc["@graph"]!.AsArray()
        .FirstOrDefault(p => (string?)p!["local_identifier"] == BaseIri + id);
    if (product is null) return Results.NotFound();

    return LdResult(doc.ToJsonString(), variant.Value, req.HttpContext);
});

app.MapGet("/products", (HttpRequest req) =>
{
    var variant = Negotiate(req);
    if (variant is null) return NotAcceptable();

    // A one-page list built from the example product. The profile applies to
    // every product in the page: each one carries its ddi_study block.
    var doc = (variant == Variant.Ddi ? ddiDoc : plainDoc).DeepClone();
    var count = doc["@graph"]!.AsArray().Count;
    doc["meta"] = new JsonObject
    {
        ["local_identifier"] = BaseIri + "products",
        ["entity_type"] = "search_result_page",
        ["count"] = count,
    };
    return LdResult(doc.ToJsonString(), variant.Value, req.HttpContext);
});

app.Run();

// Picks the response variant from the Accept header, or null for 406.
// - No Accept header, application/json, application/*, */* or application/ld+json
//   without our profile: plain SKG-IF.
// - application/ld+json whose profile list (space-separated IRIs) contains
//   DdiProfile: SKG-IF + DDI 4.
// - Unknown profiles are ignored (JSON-LD 1.1, section 9): plain SKG-IF.
// - Only media types we can't produce: 406.
static Variant? Negotiate(HttpRequest req)
{
    var header = req.Headers.Accept.ToString();
    if (string.IsNullOrWhiteSpace(header)) return Variant.Plain;
    if (!MediaTypeHeaderValue.TryParseList(req.Headers.Accept.ToArray(), out var ranges))
        return Variant.Plain;

    foreach (var range in ranges
                 .Where(r => (r.Quality ?? 1.0) > 0)
                 .OrderByDescending(r => r.Quality ?? 1.0)
                 .ThenByDescending(r => r.Parameters.Any(p => p.Name.Equals("profile", StringComparison.OrdinalIgnoreCase))))
    {
        var type = range.MediaType.Value?.ToLowerInvariant();
        if (type == LdJson)
        {
            var profile = range.Parameters
                .FirstOrDefault(p => p.Name.Equals("profile", StringComparison.OrdinalIgnoreCase))?.Value.Value;
            var iris = (profile ?? "").Trim('"').Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return iris.Contains(DdiProfile) ? Variant.Ddi : Variant.Plain;
        }
        if (type is "application/json" or "application/*" or "*/*") return Variant.Plain;
    }
    return null;
}

static IResult LdResult(string json, Variant variant, HttpContext ctx)
{
    if (variant == Variant.Ddi)
    {
        ctx.Response.Headers.Link = $"<{DdiProfile}>; rel=\"profile\"";
        return Results.Text(json, $"{LdJson}; profile=\"{DdiProfile}\"");
    }
    return Results.Text(json, LdJson);
}

static IResult NotAcceptable() => Results.Problem(
    statusCode: StatusCodes.Status406NotAcceptable,
    title: "Not Acceptable",
    detail: $"Supported: {LdJson} (optionally with profile=\"{DdiProfile}\") and application/json.");

enum Variant { Plain, Ddi }
