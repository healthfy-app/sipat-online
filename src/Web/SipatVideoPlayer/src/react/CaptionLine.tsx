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
 * The browser still reads the file and says which sentence is on (the track is kept "hidden"); only the drawing is ours.
 */
export default function CaptionLine({ videoRef, language }: { videoRef: RefObject<HTMLVideoElement | null>; language: string }) {
  const [lines, setLines] = useState<string[]>([]);
  const [size, setSize] = useState(0);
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
    const player = box.current?.parentElement;
    if (!player || typeof ResizeObserver === 'undefined') return;
    const watch = new ResizeObserver(() => setSize(captionSize(player.clientWidth)));
    watch.observe(player);
    setSize(captionSize(player.clientWidth));
    return () => watch.disconnect();
  }, []);

  return <div className="sipat-player-captions" ref={box} style={size ? { fontSize: `${size}px` } : undefined}>
    {lines.length > 0 && <p lang={language}>{lines.join('\n')}</p>}
  </div>;
}
