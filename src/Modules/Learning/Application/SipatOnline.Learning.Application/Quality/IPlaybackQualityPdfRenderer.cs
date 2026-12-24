namespace SipatOnline.Learning.Application.Quality;

public interface IPlaybackQualityPdfRenderer
{
    byte[] Render(PlaybackQualityPdfContent content);
}
