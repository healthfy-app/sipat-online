import { Gamepad2, Lock } from 'lucide-react';
import { clock } from '../core/time';
import type { ScrubberMarker } from './Scrubber';
import { texts } from './texts';

/** What the timeline says under the finger: the time there, the game there, or that it is still to be watched. */
export default function ScrubberTip({ at, duration, unlocked, locked, markers }: {
  /** Where the finger is, from 0 to 1 of the timeline. */
  at: number;
  duration: number;
  unlocked: number;
  locked: boolean;
  markers: ScrubberMarker[];
}) {
  const hoverSeconds = at * duration;
  const hoverLocked = locked && hoverSeconds > unlocked + 0.25;
  // a finger is less exact than a mouse: a game is "under" it from a little further away
  const hoverMarker = markers.find(marker => Math.abs(marker.seconds - hoverSeconds) <= Math.max(2, duration * 0.02));
  // the tip never leaves the frame: a long game name needs more room at the edges
  const edge = hoverMarker ? 22 : 7;
  return <span className={`sipat-scrubber-tip${hoverLocked ? ' is-locked' : ''}${hoverMarker ? ' has-game' : ''}`}
    style={{ left: `${Math.min(100 - edge, Math.max(edge, at * 100))}%` }}>
    {hoverMarker && <strong><Gamepad2 aria-hidden="true" /><span>{hoverMarker.done ? texts.gameDone : texts.game}: <span data-no-translate>{hoverMarker.title}</span></span></strong>}
    {hoverLocked ? <span><Lock aria-hidden="true" />{texts.watchToUnlock}</span> : <span>{clock(hoverSeconds)}</span>}
  </span>;
}
