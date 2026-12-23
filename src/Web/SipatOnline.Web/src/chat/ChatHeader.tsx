import { ArrowLeft, Bell, BellOff, X } from 'lucide-react';
import { HeaderButton } from './ChatHeaderButton';
import type { Heading } from './chatPlace';

/** The green top of the open chat: the way back, where one is, the sound and the way out. */
export function ChatHeader({ said, soundOn, soundSaid, onBack, onSound, onClose }: {
  said: Heading;
  soundOn: boolean;
  soundSaid: string;
  /** Nothing on the list: there is nowhere to go back to. */
  onBack: (() => void) | null;
  onSound: () => void;
  onClose: () => void;
}) {
  return (
    <header className="flex min-h-15 items-center gap-2 bg-[#14694b] px-3 text-white">
      {onBack && <HeaderButton label="Voltar" onClick={onBack}><ArrowLeft aria-hidden="true" /></HeaderButton>}
      <div className="grid min-w-0 flex-1 gap-0.5 px-1">
        <strong className="truncate text-[0.9375rem] font-semibold leading-tight">{said.title}</strong>
        <span className="truncate text-xs font-medium text-white/90">
          {soundSaid ? <span className="motion-safe:animate-arrive" key={soundSaid} role="status">{soundSaid}</span> : said.subtitle}
        </span>
      </div>
      <HeaderButton label={soundOn ? 'Desligar o som do chat' : 'Ligar o som do chat'} onClick={onSound}>
        {soundOn ? <Bell aria-hidden="true" /> : <BellOff aria-hidden="true" className="opacity-75" />}
      </HeaderButton>
      <HeaderButton label="Fechar o chat" onClick={onClose}><X aria-hidden="true" /></HeaderButton>
    </header>
  );
}
