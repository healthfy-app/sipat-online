import { useEffect, useRef, useState } from 'react';
import { Captions, CaptionsOff } from 'lucide-react';
import { texts } from './texts';

/** The subtitles of a video in one language: a WebVTT file and the name the menu shows. */
export interface PlayerCaption {
  src: string;
  /** As "pt-BR". */
  language: string;
  label: string;
}

/** 'off', or the language chosen last time. */
export type CaptionsPreference = string;

const storageKey = 'sipat-player-captions';

/** Subtitles start on (the first language) until the person turns them off; the choice is kept in this browser. */
export function readCaptionsPreference(captions: readonly PlayerCaption[]): CaptionsPreference {
  let saved: string | null = null;
  try { saved = window.localStorage.getItem(storageKey); } catch { /* private mode */ }
  if (saved === 'off') return 'off';
  return captions.find(caption => caption.language === saved)?.language ?? captions[0]?.language ?? 'off';
}

export function saveCaptionsPreference(value: CaptionsPreference) {
  try { window.localStorage.setItem(storageKey, value); } catch { /* private mode */ }
}

/** The subtitles button of the control bar and its menu: Desligada, then each language the video has. */
export default function CaptionsMenu({ captions, current, onChoose }: {
  captions: readonly PlayerCaption[];
  current: CaptionsPreference;
  onChoose: (value: CaptionsPreference) => void;
}) {
  const [open, setOpen] = useState(false);
  const root = useRef<HTMLSpanElement>(null);
  const options = [{ value: 'off', label: texts.captionsOff }, ...captions.map(caption => ({ value: caption.language, label: caption.label }))];
  const on = current !== 'off';
  const label = `${texts.captions}: ${options.find(option => option.value === current)?.label ?? texts.captionsOff}`;

  useEffect(() => {
    if (!open) return;
    root.current?.querySelector<HTMLElement>('[aria-checked="true"]')?.focus();
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') setOpen(false); };
    const onPointer = (event: Event) => { if (!root.current?.contains(event.target as Node)) setOpen(false); };
    document.addEventListener('keydown', onKey);
    document.addEventListener('pointerdown', onPointer);
    return () => { document.removeEventListener('keydown', onKey); document.removeEventListener('pointerdown', onPointer); };
  }, [open]);

  // one language: the button itself turns them on and off, without a menu
  function press() {
    if (captions.length === 1) onChoose(on ? 'off' : captions[0].language);
    else setOpen(value => !value);
  }

  return <span className="sipat-player-quality" ref={root}>
    <button
      aria-expanded={captions.length > 1 ? open : undefined} aria-haspopup={captions.length > 1 ? 'menu' : undefined}
      aria-label={label} aria-pressed={captions.length === 1 ? on : undefined}
      className={`sipat-player-button${on ? ' is-on' : ''}`} onClick={press} type="button">
      {on ? <Captions aria-hidden="true" /> : <CaptionsOff aria-hidden="true" />}
    </button>
    {open && <div aria-label={texts.captions} className="sipat-player-menu" role="menu">
      {options.map(option => <button
        aria-checked={current === option.value} className="sipat-player-menuitem" key={option.value}
        onClick={() => { setOpen(false); onChoose(option.value); }} role="menuitemradio" type="button">
        {option.label}
      </button>)}
    </div>}
  </span>;
}
