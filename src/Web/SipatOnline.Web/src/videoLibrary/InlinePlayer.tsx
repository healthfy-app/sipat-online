import { useEffect, useRef, useState } from 'react';
import { SipatVideoPlayer } from '@sipat/video-player';
import { getVideoCaptionState, isExternal, videoCaptionsUrl, videoDubUrl, type PlatformCourseVideo } from '@/api';
import { ExternalVideoFrame } from '@/videoPreview/ExternalVideoPreview';
import { videoVersions } from '@/videoPreview/videoVersions';
import { videoFrame } from '@/videoPreview/videoFrame';

/** The video playing in its own card: ours starts by itself; YouTube and Vimeo in their player. */
export default function InlinePlayer({ video, withCaptions = false }: { video: PlatformCourseVideo; withCaptions?: boolean }) {
  const ref = useRef<HTMLVideoElement | null>(null);
  // the operation sees the subtitles the video already has (asked once, before the player mounts with them)
  const [captions, setCaptions] = useState<{ src: string; language: string; label: string }[] | null>(withCaptions && !isExternal(video) ? null : []);
  const [signs, setSigns] = useState<string | null>(null);
  // the dub that is ready, to pick in the player as the participant does
  const [tracks, setTracks] = useState<{ src: string; language: string; label: string }[]>([]);
  useEffect(() => {
    if (captions !== null) return;
    let gone = false;
    getVideoCaptionState(video.id)
      .then(state => {
        if (gone) return;
        // Portuguese first, then every translation that is ready and not turned off, as the participant's player shows them
        const portuguese = state.hasCaptions && state.status !== 'Disabled' ? [{ src: videoCaptionsUrl(video.id), language: 'pt-BR', label: 'Português' }] : [];
        // Libras is kept like a language of the subtitles, but it is the avatar that shows it, never the text
        setSigns((state.translations ?? []).some(item => item.language === 'libras' && item.hasCaptions && item.status !== 'Disabled') ? videoCaptionsUrl(video.id, 'libras') : null);
        setTracks((state.dubs ?? []).filter(item => item.hasAudio).map(item => ({ src: videoDubUrl(video.id, item.language), fallback: `${videoDubUrl(video.id, item.language)}?via=server`, language: item.language, label: item.language === 'es' ? 'Español' : item.language })));
        const others = (state.translations ?? []).filter(item => item.language !== 'libras' && item.hasCaptions && item.status !== 'Disabled')
          .map(item => ({ src: videoCaptionsUrl(video.id, item.language), language: item.language, label: item.label }));
        setCaptions([...portuguese, ...others]);
      })
      .catch(() => { if (!gone) setCaptions([]); });
    return () => { gone = true; };
  }, [captions, video.id]);
  const loaded = captions !== null;
  // a browser may refuse to start by itself (or have no player at all): the play button is still there
  useEffect(() => { if (!loaded) return; try { void Promise.resolve(ref.current?.play()).catch(() => undefined); } catch { /* stays paused */ } }, [loaded]);
  return <div className="absolute inset-0 bg-black [&_.video-preview]:size-full [&_video]:size-full [&_video]:object-contain">
    {isExternal(video)
      ? <ExternalVideoFrame title={video.title} video={video} />
      : captions && <div className={videoFrame}><SipatVideoPlayer audioTracks={tracks} captions={captions} preload="metadata" signLanguage={signs} sources={videoVersions(video.fileUrl, video)} title={video.title} videoRef={ref} /></div>}
  </div>;
}
