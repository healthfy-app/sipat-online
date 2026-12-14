using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;

namespace SipatOnline.IntegrationTests;

/// <summary>The boletos of PicPay as its contract describes them (Bank Slip API), in memory: the ones it was asked for, and what a test makes of them.</summary>
internal sealed class PicPayBoletoStub : HttpMessageHandler
{
    public const string ClientId = "boletos-de-teste";
    public const string ClientSecret = "segredo-dos-boletos";
    public const string Line = "38090100060000112208433949490990511690000003199";

    private const string Slips = "/api/v1/bank-slip-platform/bank-slips";

    /// <summary>What was asked, as "POST bank-slips", with the body.</summary>
    public List<(string Call, JsonObject? Body)> Calls { get; } = [];

    /// <summary>The boletos, by the id PicPay gave each one.</summary>
    public Dictionary<Guid, JsonObject> Boletos { get; } = [];

    /// <summary>What everything but the sign-in answers, when it is down.</summary>
    public HttpStatusCode? Failure { get; set; }

    /// <summary>What a search among the boletos answers, when only the searches are down.</summary>
    public HttpStatusCode? SearchFailure { get; set; }

    /// <summary>Issues the next boleto and loses the answer on the way.</summary>
    public bool LosesAnswer { get; set; }

    /// <summary>How many times a new boleto is answered without its line, wherever it is read, before the line is there.</summary>
    public int LineComesAfter { get; set; }

    /// <summary>How the banks take the next boleto.</summary>
    public string IssuedAs { get; set; } = "INITIAL";

    /// <summary>What a boleto waits for before it is issued: a test that holds it sees two requests at once.</summary>
    public Task Held { get; set; } = Task.CompletedTask;

    public int PageSize { get; set; } = 20;

    /// <summary>The name of the page is not in the contract: here the list always brings the first one.</summary>
    public bool IgnoresPage { get; set; }

    public byte[]? File { get; set; } = "%PDF-1.4 boleto"u8.ToArray();

    /// <summary>How many sign-ins there were; only the token of the last one is good.</summary>
    public int SignIns { get; private set; }

    private string Token => $"tok-{SignIns}";

    /// <summary>The one boleto there is.</summary>
    public JsonObject Only => Boletos.Values.Single();

    /// <summary>A boleto the account issued for something else, or that the site does not know of.</summary>
    public Guid Add(string externalId, string status, decimal value = 981m)
    {
        var id = Guid.NewGuid();
        Boletos[id] = Boleto(id, externalId, status, value, "2026-12-21");
        return id;
    }

    /// <summary>The token in use stops being good before its time.</summary>
    public void DropToken() => SignIns++;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken))!.AsObject();
        Assert.Equal("api.picpay.com", request.RequestUri!.Host);
        var path = request.RequestUri.AbsolutePath;
        if (path == "/oauth2/token")
        {
            Calls.Add(("POST token", body));
            if ((string?)body!["client_id"] != ClientId || (string?)body["client_secret"] != ClientSecret) return Refusal(HttpStatusCode.Unauthorized, "unauthorized", "Invalid credentials");
            SignIns++;
            return Json(new JsonObject { ["access_token"] = Token, ["expires_in"] = 300, ["token_type"] = "Bearer" });
        }

        Calls.Add(($"{request.Method} {path[(path.LastIndexOf("bank-slips", StringComparison.Ordinal))..]}", body));
        if (request.Headers.Authorization?.ToString() != $"Bearer {Token}") return Refusal(HttpStatusCode.Unauthorized, "invalid_token", "API token is invalid");
        if (Failure is { } status) return Refusal(status, "internal_server_error", "Unexpected error occurred");
        if (path == Slips && request.Method == HttpMethod.Post) return await IssueAsync(body!);
        if (path == Slips && SearchFailure is { } silence) return Refusal(silence, "internal_server_error", "Unexpected error occurred");
        if (path == Slips) return List(QueryHelpers.ParseQuery(request.RequestUri.Query));

        var rest = path[(Slips.Length + 1)..].Split('/');
        if (!Boletos.TryGetValue(Guid.Parse(rest[0]), out var found)) return Refusal(HttpStatusCode.NotFound, "object_not_found", $"Could not find item with ID: {rest[0]}");
        return rest.ElementAtOrDefault(1) switch
        {
            "cancel" => Cancel(found),
            "download-file" => File is null
                ? Refusal(HttpStatusCode.BadRequest, "bad_request", "Bank slip file is not ready")
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(File) },
            _ => Json(new JsonObject { ["data"] = Told(found) }),
        };
    }

    /// <summary>A boleto as it is answered now, with its line or still without it.</summary>
    private JsonNode Told(JsonObject boleto)
    {
        var told = boleto.DeepClone();
        if (LineComesAfter <= 0) return told;
        LineComesAfter--;
        told["identificationField"] = null;
        return told;
    }

    private async Task<HttpResponseMessage> IssueAsync(JsonObject body)
    {
        await Held;
        var id = Guid.NewGuid();
        Boletos[id] = Boleto(id, (string)body["externalId"]!, IssuedAs, (decimal)body["value"]!, (string)body["dueDate"]!);
        if (LosesAnswer) throw new HttpRequestException("connection reset");
        return Json(new JsonObject { ["data"] = Told(Boletos[id]) }, HttpStatusCode.Created);
    }

    /// <summary>The refusal of a boleto that is already leaving comes in the words of the contract's own example.</summary>
    private static HttpResponseMessage Cancel(JsonObject boleto)
    {
        if ((string?)boleto["status"] is "RECEIVED" or "PAID") return Refusal(HttpStatusCode.UnprocessableEntity, "unprocessable", "BankSlip cannot be canceled");
        if ((bool?)boleto["leaving"] == true) return Refusal(HttpStatusCode.UnprocessableEntity, "unprocessable", "BankSlip Already In a Cancellation Process");
        boleto["leaving"] = true;
        return new HttpResponseMessage(HttpStatusCode.Accepted);
    }

    private HttpResponseMessage List(Dictionary<string, StringValues> query)
    {
        var statuses = query["status[]"];
        var found = Boletos.Values.Where(boleto => statuses.Contains((string?)boleto["status"])).ToList();
        var page = IgnoresPage || !query.TryGetValue("page", out var asked) ? 1 : int.Parse(asked.ToString());
        return Json(new JsonObject
        {
            ["data"] = new JsonArray([.. found.Skip((page - 1) * PageSize).Take(PageSize).Select(Told)]),
            ["_pagination"] = new JsonObject
            {
                ["page"] = page,
                ["pageSize"] = PageSize,
                ["totalRecords"] = found.Count,
                ["totalPages"] = (found.Count + PageSize - 1) / PageSize,
            },
        });
    }

    private static JsonObject Boleto(Guid id, string externalId, string status, decimal value, string dueDate) => new()
    {
        ["correlationId"] = id.ToString("D"),
        ["status"] = status,
        ["value"] = value,
        ["dueDate"] = dueDate,
        ["identificationField"] = Line,
        ["externalId"] = externalId,
    };

    private static HttpResponseMessage Refusal(HttpStatusCode status, string type, string detail) => Json(new JsonObject { ["type"] = type, ["detail"] = detail }, status);

    private static HttpResponseMessage Json(JsonObject body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
}
