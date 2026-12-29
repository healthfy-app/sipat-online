import { Volume2, VolumeX } from 'lucide-react';
import { play, setQuiet, useQuiet } from './sound';

/** Turns the sound of every game on and off; the device remembers it. */
export function SoundButton() {
  const quiet = useQuiet();
  const Icon = quiet ? VolumeX : Volume2;
  return <button aria-label={quiet ? 'Ligar o som' : 'Desligar o som'} onClick={() => { setQuiet(!quiet); if (quiet) play('tap'); }} type="button"
    className="m-0 grid size-10 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-white/75 transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal">
    <Icon aria-hidden="true" className="size-5" />
  </button>;
}
