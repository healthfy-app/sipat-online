using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace SipatOnline.IntegrationTests.Tenancy.Payments;

/// <summary>Asaas as its documentation describes it, in memory: the charges it was asked for, and the state a test gives them.</summary>
internal sealed class AsaasStub : HttpMessageHandler
{
    public const string Key = "$aact_hmlg_chave-de-teste";
    public const string Line = "38090100060000112208433949490990511690000003199";

    /// <summary>The PDF of every boleto.</summary>
    public static readonly byte[] File = "%PDF-1.4 boleto"u8.ToArray();

    /// <summary>What was asked, as "POST payments", with the body.</summary>
    public List<(string Call, JsonObject? Body)> Calls { get; } = [];

    public Dictionary<string, JsonObject> Payments { get; } = [];

    public Dictionary<string, JsonObject> Webhooks { get; } = [];

    public JsonObject Only => Assert.Single(Payments.Values);

    /// <summary>What everything answers, when it is down.</summary>
    public HttpStatusCode? Failure { get; set; }

    /// <summary>What the key may not do, by the beginning of the path.</summary>
    public string? Forbidden { get; set; }

    /// <summary>Makes the next charge and loses the answer on the way.</summary>
    public bool LoseAnswer { get; set; }

    /// <summary>What the line of a boleto waits for, as a bank that takes its time.</summary>
    public Task BeforeLine { get; set; } = Task.CompletedTask;

    public string Approval { get; set; } = "APPROVED";

    public bool HasPixKey { get; set; } = true;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!;
        // the key opens the account: it goes to the API and to nowhere else
        if (url.Host == "sandbox.asaas.com")
        {
            Assert.False(request.Headers.Contains("access_token"));
            return new HttpResponseMessage { Content = new ByteArrayContent(File) };
        }

        Assert.Equal("api-sandbox.asaas.com", url.Host);
        var body = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken))!.AsObject();
        var path = url.AbsolutePath["/v3/".Length..];
        Calls.Add(($"{request.Method} {path}", body));
        if (Assert.Single(request.Headers.GetValues("access_token")) != Key) return Refused("invalid_access_token", HttpStatusCode.Unauthorized);
        if (Failure is { } status) return Refused("down", status);
        if (Forbidden is { } step && path.StartsWith(step, StringComparison.Ordinal)) return Refused("insufficient_permission", HttpStatusCode.Forbidden);

        var parts = path.TrimEnd('/').Split('/');
        if (parts is [_, _, "identificationField"]) await BeforeLine;
        return (request.Method.Method, parts[0], parts.Length) switch
        {
            ("GET", "myAccount", _) => Json(new JsonObject { ["general"] = Approval }),
            ("GET", "pix", _) => Page(HasPixKey ? [new JsonObject { ["id"] = "chave" }] : []),
            ("GET", "customers", _) => Page([]),
            ("POST", "customers", _) => Json(new JsonObject { ["id"] = "cus_1" }),
            ("GET", "webhooks", _) => Page(Webhooks.Values),
            ("POST", "webhooks", _) => Json(Webhooks[$"wh_{Webhooks.Count + 1}"] = Named($"wh_{Webhooks.Count + 1}", body!)),
            ("DELETE", "webhooks", _) => Json(new JsonObject { ["deleted"] = Webhooks.Remove(parts[1]) }),
            ("GET", "payments", 1) => Page(Payments.Values.Where(payment => Matches(payment, url.Query))),
            ("POST", "payments", 1) => Charge(body!),
            (var method, "payments", _) when Payments.TryGetValue(parts[1], out var payment) => Of(method, parts, payment),
            _ => Refused("not_found", HttpStatusCode.NotFound),
        };
    }

    private HttpResponseMessage Charge(JsonObject body)
    {
        var id = $"pay_{Payments.Count + 1}";
        Payments[id] = new JsonObject
        {
            ["object"] = "payment",
            ["id"] = id,
            ["status"] = "PENDING",
            ["deleted"] = false,
            ["billingType"] = body["billingType"]!.DeepClone(),
            ["value"] = body["value"]!.DeepClone(),
            ["dueDate"] = body["dueDate"]!.DeepClone(),
            ["externalReference"] = body["externalReference"]!.DeepClone(),
            ["invoiceUrl"] = $"https://sandbox.asaas.com/i/{id}",
            ["bankSlipUrl"] = (string?)body["billingType"] == "BOLETO" ? $"https://sandbox.asaas.com/b/pdf/{id}" : null,
        };
        if (!LoseAnswer) return Json(Payments[id]);
        LoseAnswer = false;
        throw new HttpRequestException("connection reset");
    }

    private static HttpResponseMessage Of(string method, string[] parts, JsonObject payment)
    {
        if (parts is [_, _, "pixQrCode"]) return Json(new JsonObject { ["payload"] = $"00020126-{parts[1]}", ["expirationDate"] = "2027-12-12 23:59:59" });
        if (parts is [_, _, "identificationField"]) return Json(new JsonObject { ["identificationField"] = Line });
        if (method != "DELETE") return Json(payment);
        if ((bool)payment["deleted"]! || (string?)payment["status"] is not ("PENDING" or "OVERDUE")) return Refused("invalid_action", HttpStatusCode.BadRequest);
        payment["deleted"] = true;
        return Json(new JsonObject { ["deleted"] = true, ["id"] = parts[1] });
    }

    private static bool Matches(JsonObject payment, string query) =>
        query.Contains("paymentDate", StringComparison.Ordinal) ? (string?)payment["status"] is "RECEIVED" or "CONFIRMED"
            : !query.Contains("externalReference", StringComparison.Ordinal) || query.Contains((string)payment["externalReference"]!, StringComparison.Ordinal);

    private static JsonObject Named(string id, JsonObject body)
    {
        var webhook = body.DeepClone().AsObject();
        webhook["id"] = id;
        return webhook;
    }

    private static HttpResponseMessage Page(IEnumerable<JsonObject> found) =>
        Json(new JsonObject { ["hasMore"] = false, ["data"] = new JsonArray([.. found.Select(item => item.DeepClone())]) });

    private static HttpResponseMessage Refused(string code, HttpStatusCode status) =>
        Json(new JsonObject { ["errors"] = new JsonArray(new JsonObject { ["code"] = code, ["description"] = "recusado" }) }, status);

    private static HttpResponseMessage Json(JsonObject body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
}
