// Proof of concept for issues #3 and #5: SKG-IF /products with optional DDI 4,
// selected by a JSON-LD profile in the Accept header. See docs/delivery.md.
using System.Text.Json.Nodes;
using Microsoft.Net.Http.Headers;

const string DdiProfile = "https://alireza1111.github.io/skg-if-ddi4-json-ld/profiles/ddi4/0.1";
const string LdJson = "application/ld+json";
const string Json = "application/json";
// SKG-IF's own JSON-LD media type, https://skg-if.github.io/api/#content-negotiation
const string SkgIfLdJson = "application/vnd.skgif.ld+json";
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
    var neg = Negotiate(req);
    if (neg is null) return NotAcceptable();

    var doc = neg.Variant == Variant.Ddi ? ddiDoc : plainDoc;
    var product = doc["@graph"]!.AsArray()
        .FirstOrDefault(p => (string?)p!["local_identifier"] == BaseIri + id);
    if (product is null) return Results.NotFound();

    return JsonLdResult(doc.ToJsonString(), neg, req.HttpContext);
});

// List endpoint. `meta` follows MetaSearch in the SKG-IF OpenAPI 1.0.0 spec.
// The profile applies to every product in the page: each carries its ddi_study.
app.MapGet("/products", (HttpRequest req, int? page, int? page_size, string? filter) =>
{
    var neg = Negotiate(req);
    if (neg is null) return NotAcceptable();
    if (!string.IsNullOrEmpty(filter))
        return Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity,
            title: "Filter not implemented", detail: "This proof of concept does not support filters.");

    var source = neg.Variant == Variant.Ddi ? ddiDoc : plainDoc;
    var all = source["@graph"]!.AsArray();
    var size = Math.Clamp(page_size ?? 10, 1, 100);
    var lastPage = Math.Max(1, (int)Math.Ceiling(all.Count / (double)size));
    var current = Math.Clamp(page ?? 1, 1, lastPage);

    var listUrl = $"{req.Scheme}://{req.Host}{req.PathBase}/products";
    JsonObject PageRef(int p) => new()
    {
        ["local_identifier"] = $"{listUrl}?page={p}&page_size={size}",
        ["entity_type"] = "search_result_page",
    };

    var doc = new JsonObject
    {
        ["@context"] = source["@context"]!.DeepClone(),
        ["meta"] = new JsonObject
        {
            ["local_identifier"] = $"{listUrl}?page={current}&page_size={size}",
            ["entity_type"] = "search_result_page",
            ["prev_page"] = current > 1 ? PageRef(current - 1) : null,
            ["next_page"] = current < lastPage ? PageRef(current + 1) : null,
            ["part_of"] = new JsonObject
            {
                ["local_identifier"] = listUrl,
                ["entity_type"] = "search_result",
                ["total_items"] = all.Count,
                ["first_page"] = PageRef(1),
                ["last_page"] = PageRef(lastPage),
            },
        },
        ["@graph"] = new JsonArray(all.Skip((current - 1) * size).Take(size).Select(p => p!.DeepClone()).ToArray()),
    };
    return JsonLdResult(doc.ToJsonString(), neg, req.HttpContext);
});

app.Run();

// Picks the response variant and media type from the Accept header, or null for 406.
// - application/vnd.skgif.ld+json (SKG-IF's own type) or application/ld+json whose
//   profile list (space-separated IRIs) contains DdiProfile: SKG-IF + DDI 4, served
//   as that same type with profile="...".
// - Either type without it, or with unknown profiles (ignored, JSON-LD 1.1
//   section 9): plain SKG-IF, served as that same type.
// - No Accept header, application/json, application/* or */*: plain SKG-IF, served
//   as application/json, like the SKG-IF OpenAPI spec and existing SKG-IF APIs.
// - Only media types we can't produce: 406.
static Negotiated? Negotiate(HttpRequest req)
{
    var header = req.Headers.Accept.ToString();
    if (string.IsNullOrWhiteSpace(header)) return new(Variant.Plain, Json);
    if (!MediaTypeHeaderValue.TryParseList(req.Headers.Accept.ToArray(), out var ranges))
        return new(Variant.Plain, Json);

    foreach (var range in ranges
                 .Where(r => (r.Quality ?? 1.0) > 0)
                 .OrderByDescending(r => r.Quality ?? 1.0)
                 .ThenByDescending(r => r.Parameters.Any(p => p.Name.Equals("profile", StringComparison.OrdinalIgnoreCase))))
    {
        var type = range.MediaType.Value?.ToLowerInvariant();
        if (type is LdJson or SkgIfLdJson)
        {
            // The response uses the JSON-LD type the client asked for.
            var profile = range.Parameters
                .FirstOrDefault(p => p.Name.Equals("profile", StringComparison.OrdinalIgnoreCase))?.Value.Value;
            var iris = (profile ?? "").Trim('"').Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return new(iris.Contains(DdiProfile) ? Variant.Ddi : Variant.Plain, type);
        }
        if (type is Json or "application/*" or "*/*") return new(Variant.Plain, Json);
    }
    return null;
}

static IResult JsonLdResult(string json, Negotiated neg, HttpContext ctx)
{
    if (neg.Variant == Variant.Ddi)
    {
        ctx.Response.Headers.Link = $"<{DdiProfile}>; rel=\"profile\"";
        return Results.Text(json, $"{neg.MediaType}; profile=\"{DdiProfile}\"");
    }
    return Results.Text(json, neg.MediaType);
}

static IResult NotAcceptable() => Results.Problem(
    statusCode: StatusCodes.Status406NotAcceptable,
    title: "Not Acceptable",
    detail: $"Supported: {SkgIfLdJson} or {LdJson} (each optionally with profile=\"{DdiProfile}\"), and {Json}.");

enum Variant { Plain, Ddi }

record Negotiated(Variant Variant, string MediaType);
