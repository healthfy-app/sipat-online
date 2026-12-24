import { useEffect, useReducer, type RefObject } from 'react';

/** Where the video is, for the timeline, which is drawn again as the video says it moved. */
export function useVideoTimes(videoRef: RefObject<HTMLVideoElement | null>) {
  const [, refresh] = useReducer((value: number) => value + 1, 0);

  useEffect(() => {
    const video = videoRef.current;
    if (!video) return;
    const events = ['timeupdate', 'durationchange', 'loadedmetadata', 'progress', 'seeked', 'ended'];
    events.forEach(name => video.addEventListener(name, refresh));
    return () => events.forEach(name => video.removeEventListener(name, refresh));
  }, [videoRef]);

  const video = videoRef.current;
  const duration = video && Number.isFinite(video.duration) && video.duration > 0 ? video.duration : 0;
  const current = video ? Math.min(video.currentTime, duration) : 0;
  const buffered = video && duration && video.buffered.length ? Math.min(duration, video.buffered.end(video.buffered.length - 1)) : 0;
  return { video, duration, current, buffered, refresh };
}
