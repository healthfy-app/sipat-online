import { Volume2, VolumeX } from 'lucide-react';
import { texts } from './texts';

/** Mute and volume of the player when it has dubbed tracks: they act on whichever sound is playing. */
export default function VolumeControl({ volume, muted, onVolume, onMuted }: {
  volume: number; muted: boolean; onVolume: (value: number) => void; onMuted: (value: boolean) => void;
}) {
  const silent = muted || volume === 0;
  return <>
    <button aria-label={silent ? texts.unmute : texts.mute} aria-pressed={silent} className="sipat-player-button" onClick={() => onMuted(!silent)} type="button">
      {silent ? <VolumeX aria-hidden="true" /> : <Volume2 aria-hidden="true" />}
    </button>
    <input aria-label={texts.volume} className="sipat-player-volume" max={1} min={0} step={0.05} type="range" value={silent ? 0 : volume}
      onChange={event => { const next = Number(event.target.value); onVolume(next); onMuted(next === 0); }} />
  </>;
}
