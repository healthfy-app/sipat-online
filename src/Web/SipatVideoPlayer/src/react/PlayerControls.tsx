import { Hand } from 'lucide-react';
import { availableQualities, type QualityPreference, type VideoSource } from '../core/sources';
import CaptionsMenu, { type CaptionsPreference, type PlayerCaption } from './CaptionsMenu';
import QualityMenu from './QualityMenu';
import { texts } from './texts';
import type { PlayerAudioTrack } from './useDubbedAudio';

/** Our buttons of the control bar: the Libras box, the subtitles and the gear. */
export default function PlayerControls({ signs, captions, audio, quality }: {
  signs: { offered: boolean; on: boolean; choose: (on: boolean) => void };
  captions: { list: PlayerCaption[]; current: CaptionsPreference; choose: (value: CaptionsPreference) => void };
  audio: { tracks: PlayerAudioTrack[]; current: string | null; onChoose: (language: string | null) => void };
  quality: { sources: VideoSource[]; current: VideoSource; preference: QualityPreference; choose: (value: QualityPreference) => void };
}) {
  return <>
    {signs.offered && <button
      aria-label={texts.signLanguageBox} aria-pressed={signs.on} className={`sipat-player-button${signs.on ? ' is-on' : ''}`}
      onClick={() => signs.choose(!signs.on)} title={texts.signLanguageBox} type="button">
      <Hand aria-hidden="true" />
    </button>}
    {captions.list.length > 0 && <CaptionsMenu captions={captions.list} current={captions.current} onChoose={captions.choose} />}
    {(quality.sources.length > 1 || audio.tracks.length > 0) && <QualityMenu
      audio={audio.tracks.length > 0 ? audio : undefined}
      available={quality.sources.length > 1 ? availableQualities(quality.sources) : []} current={quality.current.quality} onChoose={quality.choose} preference={quality.preference} />}
  </>;
}
