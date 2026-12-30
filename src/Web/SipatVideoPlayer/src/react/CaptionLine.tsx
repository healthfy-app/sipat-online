import { useEffect, useRef, useState, type RefObject } from 'react';

/** What a cue says, without the marks WebVTT allows in it (a voice, italics, a time). */
export function cueText(raw: string): string {
  return raw.replace(/<[^>]*>/g, '').replace(/&nbsp;/g, ' ').replace(/&amp;/g, '&').replace(/&lt;/g, '<').replace(/&gt;/g, '>').trim();
}

/** The size of the letters for a player this wide (px): a twentieth of the picture's height at 16:9, as streaming does. */
export function captionSize(width: number): number {
  return Math.round(Math.min(44, Math.max(15, width * 0.028)));
}

/**
 * The subtitles, drawn by the player itself in the streaming style: white letters with a soft dark edge and nothing
 * behind them, sized to the picture, in balanced lines, and lifted above the controls while those are on screen.
 * Before the first play there is no sentence: nobody spoke yet, and one that starts at 0:00 would take the place of the
 * big play button on a phone.
 * The browser still reads the file and says which sentence is on (the track is kept "hidden"); only the drawing is ours.
 */
export default function CaptionLine({ videoRef, language }: { videoRef: RefObject<HTMLVideoElement | null>; language: string }) {
  const [lines, setLines] = useState<string[]>([]);
  const [size, setSize] = useState(0);
  const [started, setStarted] = useState(false);
  const box = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const video = videoRef.current;
    if (!video) return;
    let track: TextTrack | null = null;
    const show = () => setLines(Array.from(track?.activeCues ?? []).map(cue => cueText((cue as VTTCue).text ?? '')).filter(Boolean));
    const find = () => {
      const found = Array.from(video.textTracks).find(item => item.language === language) ?? null;
      if (found === track) return;
      track?.removeEventListener('cuechange', show);
      track = found;
      track?.addEventListener('cuechange', show);
      show();
    };
    find();
    video.textTracks.addEventListener('addtrack', find);
    return () => { video.textTracks.removeEventListener('addtrack', find); track?.removeEventListener('cuechange', show); };
  }, [videoRef, language]);

  useEffect(() => {
    const video = videoRef.current;
    if (!video) return;
    const start = () => setStarted(true);
    // the subtitles may be turned on in the middle of the video
    if (!video.paused || video.currentTime > 0) start();
    video.addEventListener('play', start);
    return () => video.removeEventListener('play', start);
  }, [videoRef]);

  useEffect(() => {
    const line = box.current;
    const player = line?.parentElement;
    if (!line || !player || typeof ResizeObserver === 'undefined') return;
    const controller = player.closest('media-controller');
    // A short frame (a phone, a long sentence) has no room for the sentence and the big play button above the
    // controls. The frame is told, and the button gives way: stopped on a sentence, the sentence is what is read.
    const fit = () => {
      setSize(captionSize(player.clientWidth));
      const room = Number.parseFloat(getComputedStyle(player).getPropertyValue('--sipat-player-room')) || 0;
      controller?.toggleAttribute('data-caption-tall', line.offsetHeight > 0 && line.offsetHeight > player.clientHeight / 2 - room - 16);
    };
    const watch = new ResizeObserver(fit);
    watch.observe(player);
    watch.observe(line);
    fit();
    return () => { watch.disconnect(); controller?.removeAttribute('data-caption-tall'); };
  }, []);

  return <div className="sipat-player-captions" ref={box} style={size ? { fontSize: `${size}px` } : undefined}>
    {started && lines.length > 0 && <p data-no-translate lang={language}>{lines.join('\n')}</p>}
  </div>;
}
