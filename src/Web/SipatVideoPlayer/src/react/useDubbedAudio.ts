import { useCallback, useEffect, useRef, useState, type RefObject } from 'react';
import { readServerHold } from '../core/delivery';

/** The sound of a video in another language: one audio file, played in step with the picture. */
export interface PlayerAudioTrack {
  src: string;
  /** The same file through our own server, for a network that does not reach the storage `src` leads to. */
  fallback?: string;
  /** As "es". */
  language: string;
  label: string;
}

/** How far the dubbed sound may drift from the picture (seconds) before it is put back in place. */
const drift = 0.3;

/** How long the track may go without bringing any sound (milliseconds) before the other way, or the original, takes its place. */
const soundWait = 10_000;

/** Why the original came back: the browser waits for a tap ('blocked'), or no way brought the track ('lost'). */
type DubRefusal = 'blocked' | 'lost';

/** Where the track is asked first: a tab that found the storage out of reach goes straight to our server, as the video does. */
const firstAddress = (track: Pick<PlayerAudioTrack, 'src' | 'fallback'>) => track.fallback && readServerHold() ? track.fallback : track.src;

function silence(element: HTMLAudioElement) {
  element.pause();
  element.removeAttribute('src');
  element.load();
}

/**
 * Plays a dubbed track in place of the video's own sound. The picture is the clock: the track only plays while the
 * video plays, stops when it pauses, waits or seeks, and is put back whenever it drifts. The video is kept silent
 * meanwhile, so volume and mute are ours here and go to whichever sound is playing.
 * A track the storage does not bring is asked through our server, as the video is. `onRefused`: neither way brought it,
 * or the browser did not let it start (no tap yet); the caller goes back to the original, so the video is never left silent.
 */
export function useDubbedAudio(videoRef: RefObject<HTMLVideoElement | null>, track: PlayerAudioTrack | null, onRefused: (why: DubRefusal) => void) {
  const src = track?.src ?? null;
  const fallback = track?.fallback;
  const [volume, setVolume] = useState(1);
  const [muted, setMuted] = useState(false);
  const audio = useRef<HTMLAudioElement | null>(null);
  // a track started inside the tap that chose it: phones only let sound start from a tap
  const primed = useRef<{ src: string; element: HTMLAudioElement } | null>(null);
  // the one of a choice that did not go on (another language, the player gone) does not sound on by itself
  const dropPrimed = useCallback(() => {
    if (primed.current) silence(primed.current.element);
    primed.current = null;
  }, []);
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
    if (!src || !video) { dropPrimed(); return; }
    const ready = primed.current?.src === src ? primed.current.element : null;
    if (ready) primed.current = null;
    else dropPrimed();
    const element = ready ?? new Audio(firstAddress({ src, fallback }));
    let otherWay = fallback && element.getAttribute('src') !== fallback ? fallback : null;
    element.preload = 'auto';
    element.volume = levels.current.volume;
    element.muted = levels.current.muted;
    audio.current = element;
    video.muted = true;

    const place = () => { if (Math.abs(element.currentTime - video.currentTime) > drift) element.currentTime = video.currentTime; };
    let waiting: ReturnType<typeof setTimeout> | undefined;
    const heard = () => clearTimeout(waiting);
    const listen = () => {
      clearTimeout(waiting);
      waiting = setTimeout(() => { if (element.readyState < HTMLMediaElement.HAVE_FUTURE_DATA && !element.ended) lost(); }, soundWait);
    };
    // a dub shorter than the picture is over: asked to play, it would start again from its beginning
    const over = () => element.duration > 0 && video.currentTime >= element.duration;
    const start = () => {
      if (over()) return;
      element.playbackRate = video.playbackRate;
      place();
      listen();
      element.play().catch((error: unknown) => {
        if (error instanceof DOMException && error.name === 'NotAllowedError' && !video.paused) refused.current('blocked');
      });
    };
    function lost() {
      clearTimeout(waiting);
      if (!otherWay) { refused.current('lost'); return; }
      element.src = otherWay;
      otherWay = null;
      element.load();
      if (!video!.paused) start();
    }
    const stop = () => { clearTimeout(waiting); element.pause(); };
    // the picture goes on and the track is stopped (what stopped it brought no new 'playing'): it starts again
    const follow = () => {
      if (video.paused || video.seeking) return;
      if (element.paused) start(); else place();
    };
    const rate = () => { element.playbackRate = video.playbackRate; };
    // not 'stalled': the picture goes on from what it has
    const stops = ['pause', 'waiting', 'seeking', 'ended', 'emptied'];
    element.addEventListener('error', lost);
    element.addEventListener('waiting', listen);
    element.addEventListener('playing', heard);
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
      element.removeEventListener('waiting', listen);
      element.removeEventListener('playing', heard);
      video.removeEventListener('playing', start);
      video.removeEventListener('seeked', place);
      video.removeEventListener('timeupdate', follow);
      video.removeEventListener('ratechange', rate);
      stops.forEach(name => video.removeEventListener(name, stop));
      silence(element);
      if (audio.current === element) audio.current = null;
    };
  }, [videoRef, src, fallback, dropPrimed]);
  useEffect(() => dropPrimed, [dropPrimed]);

  /** Call inside the tap that chooses the track, so the phone lets it sound. */
  const prime = useCallback((next: PlayerAudioTrack) => {
    dropPrimed();
    const element = new Audio(firstAddress(next));
    primed.current = { src: next.src, element };
    const video = videoRef.current;
    element.play().then(() => { if (!video || video.paused) element.pause(); }).catch(() => { /* the start in step tries again */ });
  }, [videoRef, dropPrimed]);

  return { volume, muted, setVolume, setMuted, prime };
}
