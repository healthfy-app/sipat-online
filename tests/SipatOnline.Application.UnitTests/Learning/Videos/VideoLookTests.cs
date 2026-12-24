using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Application.UnitTests.Learning.Videos;

public sealed class VideoLookTests
{
    [Fact]
    public void A_video_shows_its_picture_or_a_frame_of_our_own_file()
    {
        var id = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var at = DateTimeOffset.FromUnixTimeMilliseconds(1700000000000);

        var pictured = VideoLook.Card($"catalog:{id}", new LibraryLook(id, "Altura", "Sipat", at), "O nome na aula", null);
        Assert.Equal(("Altura", "Sipat"), (pictured.Title, pictured.Provider));
        Assert.Equal($"/api/platform/catalog/videos/{id:D}/thumbnail?v=1700000000000", pictured.Picture);
        Assert.Equal($"/api/platform/catalog/videos/{id:D}/file", pictured.Frame);
        Assert.Null(VideoLook.Card($"catalog:{id}", new LibraryLook(id, "Altura", "Sipat", null), null, null).Picture);
        Assert.Null(VideoLook.Card($"catalog:{id}", new LibraryLook(id, "Altura", "YouTube", null), null, null).Frame);

        var external = VideoLook.Card("youtube:abc", null, "O nome na aula", null);
        Assert.Equal(("O nome na aula", "YouTube", "https://i.ytimg.com/vi/abc/hqdefault.jpg"), (external.Title, external.Provider, external.Picture));
        Assert.Null(external.Frame);
        Assert.Equal("sample.mp4", VideoLook.Card("development:sample", null, null, "sample.mp4").Frame);
    }
}
