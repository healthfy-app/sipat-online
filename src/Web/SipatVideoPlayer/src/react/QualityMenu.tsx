import { useEffect, useRef, useState } from 'react';
import { AudioLines, Check, ChevronLeft, ChevronRight, Settings, SlidersHorizontal } from 'lucide-react';
import { QUALITY_ORDER, type QualityPreference, type SourceQuality } from '../core/sources';
import type { PlayerAudioTrack } from './useDubbedAudio';
import { texts } from './texts';

/**
 * The gear of the control bar, laid out as YouTube's: first one line per setting with what is chosen now ("Faixa de
 * áudio", "Qualidade"), and a line opens its own list, with the way back on top and a check beside the choice.
 */
export default function QualityMenu({ preference, current, available = ['720p', '480p'], onChoose, audio }: {
  /** The dubbed tracks, when the video has any: the gear then also chooses the sound, original first. */
  audio?: { tracks: readonly PlayerAudioTrack[]; current: string | null; onChoose: (language: string | null) => void };
  preference: QualityPreference;
  /** The rendition playing now. */
  current: SourceQuality | undefined;
  /** The versions this video has. */
  available?: readonly SourceQuality[];
  onChoose: (value: QualityPreference) => void;
}) {
  const [open, setOpen] = useState(false);
  const [page, setPage] = useState<'audio' | 'quality' | null>(null);
  const hasAudio = !!audio && audio.tracks.length > 0;
  const dubbedNow = audio?.tracks.find(track => track.language === audio.current);
  const root = useRef<HTMLSpanElement>(null);
  const options: Array<{ value: QualityPreference; label: string }> = [
    { value: 'auto', label: texts.qualityAuto },
    ...QUALITY_ORDER.filter(quality => available.includes(quality)).map(quality => ({ value: quality, label: quality })),
  ];
  const label = preference === 'auto'
    ? `${texts.quality}: ${texts.qualityAuto}${current ? ` (${current})` : ''}`
    : `${texts.quality}: ${preference}`;

  useEffect(() => {
    if (!open) return;
    (root.current?.querySelector<HTMLElement>('[aria-checked="true"]') ?? root.current?.querySelector<HTMLElement>('[role="menuitem"]'))?.focus();
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') setOpen(false); };
    const onPointer = (event: Event) => { if (!root.current?.contains(event.target as Node)) setOpen(false); };
    document.addEventListener('keydown', onKey);
    document.addEventListener('pointerdown', onPointer);
    return () => { document.removeEventListener('keydown', onKey); document.removeEventListener('pointerdown', onPointer); };
  }, [open, page]);
  const close = () => { setOpen(false); setPage(null); };

  return <span className="sipat-player-quality" ref={root}>
    <button aria-expanded={open} aria-haspopup="menu" aria-label={label} className="sipat-player-button" onClick={() => { setPage(null); setOpen(value => !value); }} type="button">
      <Settings aria-hidden="true" />
    </button>
    {open && page === null && <div aria-label={texts.settings} className="sipat-player-menu sipat-player-settings" role="menu">
      {hasAudio && <button className="sipat-player-menuitem sipat-player-menurow" onClick={() => setPage('audio')} role="menuitem" type="button">
        <AudioLines aria-hidden="true" />
        <span>{texts.audioTrack}</span>
        <span className="sipat-player-menuvalue">{dubbedNow ? <span data-no-translate lang={dubbedNow.language}>{dubbedNow.label}</span> : texts.audioOriginal}</span>
        <ChevronRight aria-hidden="true" />
      </button>}
      {options.length > 2 && <button className="sipat-player-menuitem sipat-player-menurow" onClick={() => setPage('quality')} role="menuitem" type="button">
        <SlidersHorizontal aria-hidden="true" />
        <span>{texts.quality}</span>
        <span className="sipat-player-menuvalue">{preference === 'auto' ? `${texts.qualityAuto}${current ? ` (${current})` : ''}` : preference}</span>
        <ChevronRight aria-hidden="true" />
      </button>}
    </div>}
    {open && page !== null && <div aria-label={page === 'audio' ? texts.audioTrack : texts.quality} className="sipat-player-menu sipat-player-settings" role="menu">
      <button aria-label={texts.settingsBack} className="sipat-player-menuitem sipat-player-menuback" onClick={() => setPage(null)} type="button">
        <ChevronLeft aria-hidden="true" />
        <span aria-hidden="true">{page === 'audio' ? texts.audioTrack : texts.quality}</span>
      </button>
      {page === 'audio' && audio && <>
        <button aria-checked={audio.current === null} className="sipat-player-menuitem sipat-player-menuchoice" onClick={() => { close(); audio.onChoose(null); }} role="menuitemradio" type="button">
          <Check aria-hidden="true" />{texts.audioOriginal}
        </button>
        {audio.tracks.map(track => <button
          aria-checked={audio.current === track.language} className="sipat-player-menuitem sipat-player-menuchoice" key={track.language}
          onClick={() => { close(); audio.onChoose(track.language); }} role="menuitemradio" type="button">
          <Check aria-hidden="true" /><span><span data-no-translate lang={track.language}>{track.label}</span> ({texts.audioDubbed})</span>
        </button>)}
      </>}
      {page === 'quality' && options.map(option => <button
        aria-checked={preference === option.value} className="sipat-player-menuitem sipat-player-menuchoice" key={option.value}
        onClick={() => { close(); onChoose(option.value); }} role="menuitemradio" type="button">
        <Check aria-hidden="true" />{option.label}
      </button>)}
    </div>}
  </span>;
}
