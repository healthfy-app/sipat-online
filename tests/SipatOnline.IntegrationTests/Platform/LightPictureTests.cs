using System.Buffers.Binary;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Infrastructure.Pictures;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// The pictures of the pages: light for a browser that asks for WebP, and the original whenever the light one is not
/// there. A picture that does not open in the browser is worse than a heavy one, so the original always stands in.
/// </summary>
public sealed class LightPictureTests
{
    private const string NoFfmpeg = "no-such-ffmpeg";

    [Fact]
    public async Task Who_does_not_ask_for_webp_gets_the_original()
    {
        var picture = PngPicture.Noise(200, 200);

        var answer = await AnswerAsync(picture, accept: "image/png", ffmpeg: NoFfmpeg);

        Assert.Equal(picture, answer.Body);
        Assert.Equal("image/png", answer.Context.Response.ContentType);
        Assert.Equal("Accept", answer.Context.Response.Headers.Vary);
        Assert.Empty(answer.Context.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task A_small_picture_is_sent_as_it_is_and_may_be_kept()
    {
        var picture = PngPicture.Noise(20, 20);

        var answer = await AnswerAsync(picture, accept: "image/webp", ffmpeg: NoFfmpeg);

        Assert.Equal(picture, answer.Body);
        Assert.Empty(answer.Context.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task When_the_conversion_fails_the_original_stands_in_and_is_kept_for_a_minute_only()
    {
        var picture = PngPicture.Noise(200, 200);

        var answer = await AnswerAsync(picture, accept: "image/webp", ffmpeg: NoFfmpeg);

        Assert.Equal(picture, answer.Body);
        Assert.Equal("image/png", answer.Context.Response.ContentType);
        Assert.Equal("private, max-age=60", answer.Context.Response.Headers.CacheControl);
    }

    [FfmpegFact]
    public async Task Who_asks_for_webp_gets_a_whole_one_no_wider_than_it_is_shown()
    {
        var picture = PngPicture.Noise(400, 100);

        var answer = await AnswerAsync(picture, accept: "image/avif,image/webp,*/*", ffmpeg: "ffmpeg", width: 200);

        Assert.Equal("image/webp", answer.Context.Response.ContentType);
        Assert.True(answer.Body.Length < picture.Length);
        Assert.Equal("RIFF"u8, answer.Body.AsSpan(0, 4));
        Assert.Equal("WEBPVP8 "u8, answer.Body.AsSpan(8, 8));
        // what the file says of itself is what came: the browser refuses it otherwise
        Assert.Equal(answer.Body.Length - 8, (int)BinaryPrimitives.ReadUInt32LittleEndian(answer.Body.AsSpan(4)));
        Assert.Equal(200, BinaryPrimitives.ReadUInt16LittleEndian(answer.Body.AsSpan(26)) & 0x3FFF);
    }

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xC0, 0, 17, 8, 0, 1, 0, 1, 3, 0, 0 }, "jpeg_pipe")]
    // in print colours: four of them
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xC0, 0, 17, 8, 0, 1, 0, 1, 4, 0, 0 }, null)]
    [InlineData(new byte[] { (byte)'G', (byte)'I', (byte)'F', (byte)'8', 0, 0, 0, 0, 0, 0, 0, 0 }, null)]
    [InlineData(new byte[] { 0xFF, 0xD8 }, null)]
    public void Only_what_looks_the_same_afterwards_is_converted(byte[] picture, string? format) =>
        Assert.Equal(format, PictureSignature.FfmpegFormat(picture));

    [Theory]
    [InlineData(null, "ffmpeg")]
    [InlineData("", "ffmpeg")]
    [InlineData(" ", "ffmpeg")]
    [InlineData("/opt/ffmpeg", "/opt/ffmpeg")]
    public void A_path_left_blank_is_the_ffmpeg_of_the_image(string? said, string used)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["SipatOnline:VideoConversion:FfmpegPath"] = said }).Build();
        using var services = new ServiceCollection().AddLightPictures(configuration).BuildServiceProvider();

        Assert.Equal(used, services.GetRequiredService<IOptions<LightPictureOptions>>().Value.FfmpegPath);
    }

    private static async Task<(HttpContext Context, byte[] Body)> AnswerAsync(byte[] picture, string accept, string ffmpeg, int width = 1600)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SipatOnline:VideoConversion:FfmpegPath"] = ffmpeg,
                // a slow machine still gets to see the conversion end
                ["SipatOnline:LightPictures:Patience"] = "00:00:30"
            }).Build();
        await using var services = new ServiceCollection().AddLogging().AddLightPictures(configuration).BuildServiceProvider();
        using var body = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Headers.Accept = accept;
        context.Response.Body = body;

        await new LightPicture(picture, "image/png", width).ExecuteAsync(context);
        return (context, body.ToArray());
    }
}
