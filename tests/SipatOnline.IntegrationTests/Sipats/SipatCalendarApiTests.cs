using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SipatOnline.Api.Middleware;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Sipats;

/// <summary>
/// The operation's calendar on a real database: Boreal, with ten days left and a training of two dated days, beside a
/// company with no term. Nobody but the operation, on its own address, reads it.
/// </summary>
public sealed class SipatCalendarApiTests
{
    private const string Calendar = "/api/platform/sipat-calendar";

    [DockerFact]
    public async Task The_operation_sees_when_each_training_is_and_until_when_its_company_is_open()
    {
        await using var host = await TrainingAudienceScenario.StartAsync();
        await using var boreal = await host.OtherCompanyAsync("boreal", "Empresa Boreal");
        var training = await boreal.TrainingAsync("SIPAT Boreal");
        var own = await host.TrainingAsync("SIPAT da casa");
        using var operation = await host.OperationAsync();
        var closes = Brasilia.Today(TimeProvider.System).AddDays(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await TrainingAudienceScenario.SendAs(operation, HttpMethod.Put, $"/api/platform/companies/{boreal.TenantId:D}/access", new { accessUntil = closes, reason = "teste" });

        var calendar = await operation.GetFromJsonAsync<JsonElement>(Calendar);

        var company = Of(calendar, "companies", boreal.TenantId);
        Assert.Equal(("Empresa Boreal", closes), (company.GetProperty("name").GetString(), company.GetProperty("openUntil").GetString()));
        Assert.Equal(JsonValueKind.Null, Of(calendar, "companies", host.TenantId).GetProperty("openUntil").ValueKind);

        // the same days the training itself says: its first one, and the one just before it ends
        var kept = await boreal.Get($"/api/admin/sipats/{training}");
        var first = DateOnly.FromDateTime(kept.GetProperty("startsAt").GetDateTimeOffset().UtcDateTime);
        var last = CompanyAccess.LastDay(kept.GetProperty("endsAt").GetDateTimeOffset());
        var shown = Of(calendar, "trainings", training);
        Assert.Equal((boreal.TenantId, "SIPAT Boreal", false), (shown.GetProperty("companyId").GetGuid(), shown.GetProperty("title").GetString(), shown.GetProperty("isOut").GetBoolean()));
        Assert.Equal((first, last), (Day(shown, "firstDay"), Day(shown, "lastDay")));
        var days = shown.GetProperty("days").EnumerateArray().ToArray();
        Assert.Equal(["Dia 1", "Dia 2"], days.Select(day => day.GetProperty("title").GetString()));
        Assert.All(days, day => Assert.InRange(Day(day, "date"), first, last));

        // with nothing out, the last draft says until when the company is open; a company with no term says nothing
        Assert.Equal(closes, shown.GetProperty("companyOpenUntil").GetString());
        Assert.Equal(JsonValueKind.Null, Of(calendar, "trainings", own).GetProperty("companyOpenUntil").ValueKind);

        await boreal.LaunchAsync(training);
        var launched = Of(await operation.GetFromJsonAsync<JsonElement>(Calendar), "trainings", training);
        Assert.Equal((true, closes), (launched.GetProperty("isOut").GetBoolean(), launched.GetProperty("companyOpenUntil").GetString()));

        // the year in numbers, the day behind a number, the company alone and the search that finds it say the same
        var held = shown.GetProperty("heldOn").EnumerateArray().Select(day => day.GetString()).ToArray();
        var year = await operation.GetFromJsonAsync<JsonElement>($"{Calendar}/years/{held[0]![..4]}?demos=true");
        Assert.True(year.GetProperty("days").EnumerateArray().Single(day => day.GetProperty("date").GetString() == held[0]).GetProperty("companies").GetInt32() >= 1);
        var day = await operation.GetFromJsonAsync<JsonElement>($"{Calendar}/days/{held[0]}?demos=true");
        Assert.Equal("Empresa Boreal", Of(day, "companies", boreal.TenantId).GetProperty("name").GetString());
        var alone = await operation.GetFromJsonAsync<JsonElement>($"{Calendar}/companies/{boreal.TenantId:D}");
        Assert.Equal([training], alone.GetProperty("trainings").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));
        // alone, its training carries the day the company closes, as it does in the months
        Assert.Equal(closes, alone.GetProperty("trainings")[0].GetProperty("companyOpenUntil").GetString());
        var searched = await operation.GetFromJsonAsync<JsonElement>($"{Calendar}/companies?search=boreal");
        Assert.Equal((1, boreal.TenantId), (searched.GetProperty("total").GetInt32(), searched.GetProperty("companies")[0].GetProperty("id").GetGuid()));

        // the month by company has one line for Boreal: its days of training, and the whole time to the day it closes
        var month = await operation.GetFromJsonAsync<JsonElement>($"{Calendar}/months/{held[0]}/companies?demos=true&search=boreal");
        Assert.Equal((1, 0, 100), (month.GetProperty("total").GetInt32(), month.GetProperty("offset").GetInt32(), month.GetProperty("limit").GetInt32()));
        var line = Assert.Single(month.GetProperty("companies").EnumerateArray());
        Assert.Equal((boreal.TenantId, 1, true), (line.GetProperty("company").GetProperty("id").GetGuid(), line.GetProperty("trainings").GetInt32(), line.GetProperty("isOut").GetBoolean()));
        Assert.Contains(held[0], line.GetProperty("held").EnumerateArray().Select(item => item.GetString()));
        var stretch = Assert.Single(line.GetProperty("stretches").EnumerateArray());
        var until = DateOnly.ParseExact(closes, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.Equal((first, until > last ? until : last), (Day(stretch, "first"), Day(stretch, "last")));
        using var tooLong = await operation.GetAsync($"{Calendar}/months/{held[0]}/companies?limit=101");
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);

        // a year later both trainings are over and Boreal has closed: the month asked comes whole, without them
        var later = await operation.GetFromJsonAsync<JsonElement>($"{Calendar}?from={first.AddYears(1):yyyy-MM-dd}&months=1");
        Assert.Equal((new DateOnly(first.Year + 1, first.Month, 1), new DateOnly(first.Year + 1, first.Month, 1).AddMonths(1).AddDays(-1)), (Day(later, "from"), Day(later, "to")));
        Assert.DoesNotContain(later.GetProperty("trainings").EnumerateArray(), item => item.GetProperty("id").GetGuid() == training || item.GetProperty("id").GetGuid() == own);
        Assert.DoesNotContain(later.GetProperty("companies").EnumerateArray(), item => item.GetProperty("id").GetGuid() == boreal.TenantId);
    }

    [DockerFact]
    public async Task Only_the_operation_on_its_own_address_reads_the_calendar()
    {
        await using var host = await TrainingAudienceScenario.StartAsync();
        using var operation = await host.OperationAsync();

        // on a company's address the routes of the operation do not even exist, so its administrator finds nothing there
        Assert.Equal(HttpStatusCode.NotFound, (await host.Admin.GetAsync(Calendar)).StatusCode);

        // and the operation cannot ask for it from inside a company, where it would see only that company's: the door
        // of the API takes the company header only for what exists inside a company, and refuses before the calendar
        // is asked (the calendar's own refusal, should that door ever open, is in GetSipatCalendarTests)
        using var inside = new HttpRequestMessage(HttpMethod.Get, Calendar);
        inside.Headers.Add(PlatformCompanyContextMiddleware.HeaderName, host.TenantId.ToString());
        using var refused = await operation.SendAsync(inside);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Contains("access.company_denied", await refused.Content.ReadAsStringAsync());

        foreach (var behind in new[] { "/years/2026", "/months/2026-12-01/companies", "/days/2026-12-07", "/companies?search=a", $"/companies/{host.TenantId:D}" })
            Assert.Equal(HttpStatusCode.NotFound, (await host.Admin.GetAsync(Calendar + behind)).StatusCode);

        using var tooMany = await operation.GetAsync($"{Calendar}?months=25");
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
        Assert.Contains("sipat.calendar.months", await tooMany.Content.ReadAsStringAsync());
    }

    private static JsonElement Of(JsonElement calendar, string list, Guid id) =>
        calendar.GetProperty(list).EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == id);

    private static DateOnly Day(JsonElement item, string property) =>
        DateOnly.ParseExact(item.GetProperty(property).GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
