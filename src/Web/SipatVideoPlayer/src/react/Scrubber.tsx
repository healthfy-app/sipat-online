import { useRef, useState, type KeyboardEvent, type PointerEvent, type RefObject } from 'react';
import { Check, Gamepad2 } from 'lucide-react';
import { clock } from '../core/time';
import ScrubberTip from './ScrubberTip';
import { texts } from './texts';
import { useVideoTimes } from './useVideoTimes';

/** A point on the timeline where something happens (today: an activity that pauses the video). */
export interface ScrubberMarker { id: string; seconds: number; title: string; done: boolean }

/**
 * The timeline: played, buffered and "unlocked" bars, the games as marks, a tip that follows the finger, drag and
 * keyboard. It only draws and reports; `unlocked` says how far the viewer may go and `onSeek` applies the move
 * (the owner clamps it and reports a blocked jump).
 */
export default function Scrubber({ videoRef, locked, unlocked: unlockedSeconds, markers, onSeek, blocked = false }: {
  videoRef: RefObject<HTMLVideoElement | null>;
  /** Draw the "unlocked" bar (the watch-in-order rule is on). */
  locked: boolean;
  unlocked: () => number;
  markers: ScrubberMarker[];
  onSeek: (seconds: number) => void;
  /** A jump ahead was just refused: the edge of what is unlocked flashes. */
  blocked?: boolean;
}) {
  const track = useRef<HTMLDivElement>(null);
  const dragging = useRef(false);
  const [hover, setHover] = useState<number | null>(null);

  const { video, duration, current, buffered, refresh } = useVideoTimes(videoRef);
  const unlocked = duration ? unlockedSeconds() : 0;
  const percent = (seconds: number) => (duration ? `${Math.min(100, Math.max(0, seconds / duration * 100))}%` : '0%');

  function fractionAt(event: PointerEvent) {
    const box = track.current!.getBoundingClientRect();
    return Math.min(1, Math.max(0, (event.clientX - box.left) / (box.width || 1)));
  }
  function seekTo(seconds: number) {
    if (!video || !duration) return;
    onSeek(seconds);
    refresh();
  }
  function onKey(event: KeyboardEvent) {
    const step = { ArrowLeft: -5, ArrowRight: 5, ArrowDown: -5, ArrowUp: 5 }[event.key];
    if (step) seekTo(current + step);
    else if (event.key === 'Home') seekTo(0);
    else if (event.key === 'End') seekTo(unlocked);
    else return;
    event.preventDefault(); event.stopPropagation();
  }

  return <div
    aria-label={texts.position} aria-valuemax={Math.round(duration)} aria-valuemin={0} aria-valuenow={Math.round(current)}
    aria-valuetext={`${clock(current)} de ${clock(duration)}`}
    className={`sipat-scrubber${hover !== null ? ' is-hovered' : ''}${blocked ? ' is-blocked' : ''}`}
    onKeyDown={onKey}
    onPointerCancel={() => { dragging.current = false; setHover(null); }}
    onPointerDown={event => { if (event.button !== 0) return; dragging.current = true; event.currentTarget.setPointerCapture?.(event.pointerId); seekTo(fractionAt(event) * duration); }}
    onPointerLeave={() => { if (!dragging.current) setHover(null); }}
    onPointerMove={event => { const fraction = fractionAt(event); setHover(fraction); if (dragging.current) seekTo(fraction * duration); }}
    onPointerUp={event => { dragging.current = false; if (event.pointerType !== 'mouse') setHover(null); }}
    role="slider" tabIndex={0}>
    <div className="sipat-scrubber-track" ref={track}>
      <span className="sipat-scrubber-buffered" style={{ width: percent(buffered) }} />
      {locked && <span className="sipat-scrubber-unlocked" style={{ width: percent(unlocked) }} />}
      <span className="sipat-scrubber-played" style={{ width: percent(current) }} />
      {markers.map(marker => <span className={`sipat-scrubber-marker${marker.done ? ' is-done' : ''}`} key={marker.id} style={{ left: percent(marker.seconds) }}>
        {marker.done ? <Check aria-hidden="true" /> : <Gamepad2 aria-hidden="true" />}
      </span>)}
      <span className="sipat-scrubber-thumb" style={{ left: percent(current) }} />
    </div>
    {hover !== null && duration > 0 && <ScrubberTip at={hover} duration={duration} locked={locked} markers={markers} unlocked={unlocked} />}
  </div>;
}
