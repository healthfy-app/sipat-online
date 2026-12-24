using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Learning.Videos;

/// <summary>
/// When the browser may send a video straight to the bucket, and who and what is refused at the start.
/// </summary>
public sealed class DirectUploadStartApiTests : DirectUploadScene
{
    [DockerFact]
    public async Task Start_says_multipart_when_the_storage_is_file()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await StartFactory(postgres.ConnectionString, minio: null, directUpload: true, converts: false);
        using var client = await OperatorClient(factory);

        using var response = await Start(client, "video/mp4", 1234);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Read(response);
        Assert.Equal("multipart", body.GetProperty("mode").GetString());
        Assert.Equal(MaxSize, body.GetProperty("maxSizeBytes").GetInt64());
        Assert.False(body.TryGetProperty("uploadUrl", out _));
    }

    [DockerFact]
    public async Task Start_says_multipart_when_direct_upload_is_off()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var minio = await MinioFixture.StartAsync();
        await using var factory = await StartFactory(postgres.ConnectionString, minio, directUpload: false, converts: false);
        using var client = await OperatorClient(factory);

        using var response = await Start(client, "video/mp4", 1234);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Read(response);
        Assert.Equal("multipart", body.GetProperty("mode").GetString());
        Assert.Equal(MaxSize, body.GetProperty("maxSizeBytes").GetInt64());
    }

    [DockerFact]
    public async Task Start_refuses_a_type_other_than_mp4_or_webm()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var minio = await MinioFixture.StartAsync();
        await using var factory = await StartFactory(postgres.ConnectionString, minio, directUpload: true, converts: false);
        using var client = await OperatorClient(factory);

        using var response = await Start(client, "text/html", 1234);

        await AssertProblem(response, HttpStatusCode.BadRequest, "learning.platform_course.video_type_invalid");
    }

    [DockerFact]
    public async Task Start_refuses_more_than_2_GB()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var minio = await MinioFixture.StartAsync();
        await using var factory = await StartFactory(postgres.ConnectionString, minio, directUpload: true, converts: false);
        using var client = await OperatorClient(factory);

        using var tooBig = await Start(client, "video/mp4", MaxSize + 1);
        using var empty = await Start(client, "video/mp4", 0);

        await AssertProblem(tooBig, HttpStatusCode.BadRequest, "learning.platform_course.video_size_invalid");
        await AssertProblem(empty, HttpStatusCode.BadRequest, "learning.platform_course.video_size_invalid");
    }

    [DockerFact]
    public async Task A_company_admin_cannot_start_an_upload()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var minio = await MinioFixture.StartAsync();
        await using var factory = await StartFactory(postgres.ConnectionString, minio, directUpload: true, converts: false);
        using var admin = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://integration-test.localhost"),
            AllowAutoRedirect = false
        });
        using (var login = await Send(admin, "/api/identity/login", new LoginRequest("admin-root", "AdminPassword123")))
        {
            Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        }

        using var start = await Send(admin, "/api/platform/catalog/videos/uploads", new { contentType = "video/mp4", sizeBytes = 1234L });
        using var complete = await Send(
            admin, $"/api/platform/catalog/videos/uploads/{Guid.NewGuid():D}/complete",
            new { title = "Uso de EPI", durationMilliseconds = 90000L, courseId = (Guid?)null });

        Assert.Equal(HttpStatusCode.NotFound, start.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, complete.StatusCode);
    }
}
