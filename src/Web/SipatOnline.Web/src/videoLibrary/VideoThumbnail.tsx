import { useEffect, useRef, useState } from 'react';
import { youTubePicture } from '@/addresses';
import { isExternal, videoProvider, type PlatformCourseVideo } from '@/api';

/** The picture of a video: the one chosen for it, the provider's for YouTube, or a frame of the video itself. */
export default function VideoThumbnail({ video }: { video: PlatformCourseVideo }) {
  const [broken, setBroken] = useState(false);
  const cover = 'absolute inset-0 size-full object-cover';
  if (broken) return null;
  if (video.thumbnailUrl) return <img alt="" className={cover} decoding="async" loading="lazy" onError={() => setBroken(true)} src={video.thumbnailUrl} />;
  if (isExternal(video) && videoProvider(video) === 'YouTube' && video.externalId)
    return <img alt="" className={cover} decoding="async" loading="lazy" onError={() => setBroken(true)} src={youTubePicture(video.externalId)} />;
  // a frame a second in: the video's own image, without a picture made for it
  if (!isExternal(video) && video.fileUrl) return <VideoFrame className={cover} onError={() => setBroken(true)} src={video.fileUrl} />;
  return null;
}

/** A frame of the video, asked for only when its card scrolls into view: a long library does not open every video at once. */
function VideoFrame({ src, className, onError }: { src: string; className: string; onError: () => void }) {
  const ref = useRef<HTMLDivElement>(null);
  const [visible, setVisible] = useState(false);
  useEffect(() => {
    const node = ref.current;
    if (!node || typeof IntersectionObserver === 'undefined') { setVisible(true); return; }
    const observer = new IntersectionObserver(entries => { if (entries.some(entry => entry.isIntersecting)) { setVisible(true); observer.disconnect(); } }, { rootMargin: '200px' });
    observer.observe(node);
    return () => observer.disconnect();
  }, []);
  return <div className={className} ref={ref}>
    {visible && <video aria-hidden="true" className="pointer-events-none size-full object-cover" muted onError={onError} playsInline preload="metadata" src={`${src}#t=1`} tabIndex={-1} />}
  </div>;
}
