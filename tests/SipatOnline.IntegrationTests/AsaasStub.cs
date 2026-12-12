using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace SipatOnline.IntegrationTests;

/// <summary>Asaas as its documentation describes it, in memory: the charges it was asked for, and the state a test gives them.</summary>
internal sealed class AsaasStub : HttpMessageHandler
{
    public const string Key = "$aact_hmlg_test";

    /// <summary>What was asked, as "POST payments", with the body.</summary>
    public List<(string Call, JsonObject? Body)> Calls { get; } = [];

    public Dictionary<string, JsonObject> Payments { get; } = [];

    public HttpStatusCode? Failure { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Assert.Equal(Key, Assert.Single(request.Headers.GetValues("access_token")));
        var path = request.RequestUri!.AbsolutePath["/v3/".Length..];
        var body = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken))!.AsObject();
        Calls.Add(($"{request.Method} {path}", body));
        if (Failure is { } status) return Json(new JsonObject { ["errors"] = new JsonArray() }, status);

        var parts = path.Split('/');
        if (path == "customers") return Json(new JsonObject { ["object"] = "customer", ["id"] = "cus_1" });
        if (path == "payments")
        {
            var id = $"pay_{Payments.Count + 1}";
            var payment = new JsonObject
            {
                ["object"] = "payment",
                ["id"] = id,
                ["status"] = "PENDING",
                ["billingType"] = body!["billingType"]!.DeepClone(),
                ["value"] = body["value"]!.DeepClone(),
                ["externalReference"] = body["externalReference"]!.DeepClone(),
                ["invoiceUrl"] = $"https://sandbox.asaas.com/i/{id}",
                ["bankSlipUrl"] = (string?)body["billingType"] == "BOLETO" ? $"https://sandbox.asaas.com/b/pdf/{id}" : null,
            };
            Payments[id] = payment;
            return Json(payment);
        }

        if (!Payments.TryGetValue(parts[1], out var found)) return Json(new JsonObject(), HttpStatusCode.NotFound);
        if (parts.Length == 3) return Json(new JsonObject { ["encodedImage"] = "", ["payload"] = $"00020126-{parts[1]}" });
        return request.Method == HttpMethod.Delete ? Json(new JsonObject { ["deleted"] = true, ["id"] = parts[1] }) : Json(found);
    }

    private static HttpResponseMessage Json(JsonObject body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
}
