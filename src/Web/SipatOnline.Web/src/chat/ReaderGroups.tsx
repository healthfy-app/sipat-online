import { Bell, BellOff, MessageCircle } from 'lucide-react';
import { cn } from '@/lib/utils';
import { item, picked } from './readerRow';
import type { useReaderChat } from './useReaderChat';

/** The groups of the company chosen, the sound and, for who moderates, the way into the moderation. */
export default function ReaderGroups({ chat, readOnly }: { chat: ReturnType<typeof useReaderChat>; readOnly: boolean }) {
  const { state, group, open, moderating, moderate, sound } = chat;
  return (
    <nav aria-label="Grupos da empresa" className="grid grid-cols-[minmax(0,1fr)] content-start gap-0.5 overflow-y-auto border-r border-border p-2 max-[980px]:max-h-44 max-[980px]:border-r-0 max-[980px]:border-b">
      <div className="flex items-center justify-between">
        <p className="m-0 px-3 py-1.5 text-[0.6875rem] font-bold uppercase tracking-[0.08em] text-muted-foreground">Grupos</p>
        <button aria-label={sound.on ? 'Desligar o som do chat' : 'Ligar o som do chat'} className="grid size-8 min-h-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-muted-foreground transition-colors hover:bg-accent hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
          onClick={() => { sound.toggle(); }} title={sound.on ? 'Som ligado' : 'Som desligado'} type="button">
          {sound.on ? <Bell aria-hidden="true" className="size-4" /> : <BellOff aria-hidden="true" className="size-4" />}
        </button>
      </div>
      {!readOnly && <button aria-pressed={moderating} className={cn(item, moderating && picked)} disabled={state === null} onClick={moderate} type="button">Moderação{state && state.reports > 0 ? ` (${state.reports})` : ''}</button>}
      {state === null && <p className="m-0 px-3 py-2 text-sm text-muted-foreground">Carregando…</p>}
      {state?.groups.map(entry => (
        <button aria-current={entry.id === group?.id} className={cn(item, entry.id === group?.id && picked)} key={entry.id} onClick={() => open(entry)} type="button">
          <MessageCircle aria-hidden="true" className="size-4 shrink-0" />
          <span className="min-w-0 flex-1 truncate" data-no-translate={entry.id !== 'geral' || undefined}>{entry.name}</span>
          {entry.unread > 0 && entry.id !== group?.id && <span className="rounded-full bg-sipat px-1.5 py-0.5 text-[0.6875rem] font-bold leading-none text-white">{entry.unread > 99 ? '99+' : entry.unread}</span>}
        </button>
      ))}
    </nav>
  );
}
