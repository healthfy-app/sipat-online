using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Domain.UnitTests.Learning.Catalog;

/// <summary>What a video of the library must be, and how one is sent.</summary>
public sealed class VideoRulesTests
{
    private const long PartBytes = VideoUploadParts.SizeBytes;

    [Theory]
    [InlineData(1, 1)]
    [InlineData(PartBytes, 1)]
    [InlineData(PartBytes + 1, 2)]
    [InlineData(VideoUploadRules.MaximumSizeBytes, 128)]
    public void A_video_is_cut_in_parts_of_the_same_size_and_the_rest(long bytes, int parts) => Assert.Equal(parts, VideoUploadParts.CountFor(bytes));

    [Fact]
    public void Only_parts_a_video_may_have_are_signed_and_few_at_a_time()
    {
        Assert.True(VideoUploadParts.CanSign([1, 128]));
        Assert.True(VideoUploadParts.CanSign(Enumerable.Range(1, VideoUploadParts.MaximumPerCall).ToArray()));
        Assert.False(VideoUploadParts.CanSign(Enumerable.Range(1, VideoUploadParts.MaximumPerCall + 1).ToArray()));
        Assert.False(VideoUploadParts.CanSign(null));
        Assert.False(VideoUploadParts.CanSign([]));
        Assert.False(VideoUploadParts.CanSign([0]));
        Assert.False(VideoUploadParts.CanSign([129]));
    }

    [Fact]
    public void A_name_is_kept_without_spaces_around_it_and_up_to_200_letters()
    {
        Assert.Equal("Ergonomia", VideoTitle.Of("  Ergonomia "));
        Assert.Equal(200, VideoTitle.Of(new string('a', 200))!.Length);
        Assert.Null(VideoTitle.Of(new string('a', 201)));
        Assert.Null(VideoTitle.Of("   "));
        Assert.Null(VideoTitle.Of(null));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(VideoUploadRules.MaximumSizeBytes, true)]
    [InlineData(VideoUploadRules.MaximumSizeBytes + 1, false)]
    public void A_file_goes_from_one_byte_to_2_GB(long bytes, bool valid) => Assert.Equal(valid, VideoUploadRules.IsSizeValid(bytes));

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(86_400_000, true)]
    [InlineData(86_400_001, false)]
    public void A_video_lasts_up_to_24_hours(long milliseconds, bool valid) => Assert.Equal(valid, VideoUploadRules.IsDurationValid(milliseconds));

    [Fact]
    public void Where_a_video_is_used_is_said_in_words()
    {
        Assert.False(new VideoUsage(0, 0, 0).IsInUse);
        Assert.Equal("1 tema", new VideoUsage(1, 0, 0).InWords());
        Assert.Equal("1 treinamento pronto, treinamentos já entregues a empresas", new VideoUsage(0, 1, 7).InWords());
        Assert.Equal("3 temas, 2 treinamentos prontos", new VideoUsage(3, 2, 0).InWords());
        Assert.True(new VideoUsage(0, 0, 1).IsInUse);
    }

    [Fact]
    public void The_type_of_a_picture_comes_from_its_first_bytes()
    {
        Assert.Equal("image/png", CoverImageRules.TypeOf([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]));
        Assert.Equal("image/jpeg", CoverImageRules.TypeOf([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Equal("image/webp", CoverImageRules.TypeOf([.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8]));
        Assert.Null(CoverImageRules.TypeOf([.. "GIF89a"u8]));
        Assert.Null(CoverImageRules.TypeOf([]));
    }
}
