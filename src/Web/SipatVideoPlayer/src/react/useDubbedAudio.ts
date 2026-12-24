import { useCallback, useEffect, useRef, useState, type RefObject } from 'react';

/** The sound of a video in another language: one audio file, played in step with the picture. */
export interface PlayerAudioTrack {
  src: string;
  /** As "es". */
  language: string;
  label: string;
}

/** How far the dubbed sound may drift from the picture (seconds) before it is put back in place. */
const drift = 0.3;

/** How long the track may go without bringing any sound (milliseconds) before the original comes back. */
const soundWait = 10_000;

/**
 * Plays a dubbed track in place of the video's own sound. The picture is the clock: the track only plays while the
 * video plays, stops when it pauses, waits or seeks, and is put back whenever it drifts. The video is kept silent
 * meanwhile, so volume and mute are ours here and go to whichever sound is playing.
 * `onRefused`: the browser did not let the track start (no tap yet), or the track did not come (a network that does not
 * reach the storage); the caller goes back to the original, so the video is never left silent.
 */
export function useDubbedAudio(videoRef: RefObject<HTMLVideoElement | null>, src: string | null, onRefused: () => void) {
  const [volume, setVolume] = useState(1);
  const [muted, setMuted] = useState(false);
  const audio = useRef<HTMLAudioElement | null>(null);
  // a track started inside the tap that chose it: phones only let sound start from a tap
  const primed = useRef<{ src: string; element: HTMLAudioElement } | null>(null);
  const levels = useRef({ volume, muted });
  levels.current = { volume, muted };
  const refused = useRef(onRefused);
  refused.current = onRefused;

  useEffect(() => {
    const video = videoRef.current;
    if (!video) return;
    if (src) {
      video.muted = true;
      if (audio.current) { audio.current.volume = volume; audio.current.muted = muted; }
    } else {
      video.muted = muted;
      video.volume = volume;
    }
    // the video can be silenced or raised from outside our control (a shortcut, a choice the browser kept): with the
    // original sound we follow it, so the button never says "on" over a silent video; under a dub the video stays silent
    // and the shortcut turns the dub off and on instead
    const follow = () => {
      if (src) {
        if (!video.muted) { video.muted = true; setMuted(now => !now); }
        return;
      }
      setMuted(video.muted);
      setVolume(video.volume);
    };
    video.addEventListener('volumechange', follow);
    return () => video.removeEventListener('volumechange', follow);
  }, [videoRef, src, volume, muted]);

  useEffect(() => {
    const video = videoRef.current;
    if (!src || !video) return;
    const element = primed.current?.src === src ? primed.current.element : new Audio(src);
    primed.current = null;
    element.preload = 'auto';
    element.volume = levels.current.volume;
    element.muted = levels.current.muted;
    audio.current = element;
    video.muted = true;

    const place = () => { if (Math.abs(element.currentTime - video.currentTime) > drift) element.currentTime = video.currentTime; };
    const lost = () => refused.current();
    let waiting: ReturnType<typeof setTimeout> | undefined;
    const start = () => {
      element.playbackRate = video.playbackRate;
      place();
      clearTimeout(waiting);
      waiting = setTimeout(() => { if (element.readyState < HTMLMediaElement.HAVE_CURRENT_DATA) lost(); }, soundWait);
      element.play().catch((error: unknown) => {
        if (error instanceof DOMException && error.name === 'NotAllowedError' && !video.paused) refused.current();
      });
    };
    const stop = () => { clearTimeout(waiting); element.pause(); };
    const follow = () => { if (!video.paused && !element.paused) place(); };
    const rate = () => { element.playbackRate = video.playbackRate; };
    // not 'stalled': the picture goes on from what it has, and no 'playing' would come to start the track again
    const stops = ['pause', 'waiting', 'seeking', 'ended', 'emptied'];
    element.addEventListener('error', lost);
    video.addEventListener('playing', start);
    video.addEventListener('seeked', place);
    video.addEventListener('timeupdate', follow);
    video.addEventListener('ratechange', rate);
    stops.forEach(name => video.addEventListener(name, stop));
    if (element.error) lost();
    else if (!video.paused && video.readyState >= 3) start();
    else stop();
    return () => {
      clearTimeout(waiting);
      element.removeEventListener('error', lost);
      video.removeEventListener('playing', start);
      video.removeEventListener('seeked', place);
      video.removeEventListener('timeupdate', follow);
      video.removeEventListener('ratechange', rate);
      stops.forEach(name => video.removeEventListener(name, stop));
      element.pause();
      element.removeAttribute('src');
      element.load();
      if (audio.current === element) audio.current = null;
    };
  }, [videoRef, src]);

  /** Call inside the tap that chooses the track, so the phone lets it sound. */
  const prime = useCallback((next: string) => {
    const element = new Audio(next);
    primed.current = { src: next, element };
    const video = videoRef.current;
    element.play().then(() => { if (!video || video.paused) element.pause(); }).catch(() => { /* the start in step tries again */ });
  }, [videoRef]);

  return { volume, muted, setVolume, setMuted, prime };
}
