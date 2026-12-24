import { Flag, Trash2, VolumeX } from 'lucide-react';
import { removeChatMessage, reportChatMessage, setChatMuted, type ChatMessage } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { hidesAtOnce, reportKinds } from './reportKinds';

/** What the conversation lets its messages do to it. */
export interface MessageTools {
  /** Does something to a message, says what went wrong and closes the options. */
  act: (action: () => Promise<unknown>, done?: () => void) => Promise<void>;
  merge: (arrived: ChatMessage[], removed?: number[]) => void;
  setSilenced: (person: { id: string; name: string }) => void;
  setError: (error: string) => void;
}

/** What can be done with one message: take it back or remove it, report it, and silence who wrote it. */
export function MessageActions({ item, moderates, tools: { act, merge, setSilenced, setError } }: { item: ChatMessage; moderates: boolean; tools: MessageTools }) {
  return (
    <div className={cn('mt-1 flex flex-wrap gap-1.5 motion-safe:animate-arrive', item.mine ? 'justify-end' : 'pl-11')}>
      {(item.mine || (item.mayModerate ?? moderates)) && (
        <Button onClick={() => void act(() => removeChatMessage(item.id), () => merge([], [item.id]))} size="sm" variant="destructive"><Trash2 aria-hidden="true" />{item.mine ? 'Apagar' : 'Remover'}</Button>
      )}
      {!item.mine && !(item.mayModerate ?? moderates) && (
        <><span className="flex w-full items-center gap-1 text-xs font-semibold text-muted-foreground"><Flag aria-hidden="true" className="size-3.5" />Denunciar por:</span>{reportKinds.map(([kind, label]) => <Button key={kind} onClick={() => void act(() => reportChatMessage(item.id, kind), () => { if (hidesAtOnce(kind)) merge([], [item.id]); setError('Denúncia enviada. Seu nome não é mostrado a ninguém.'); })} size="sm" variant="outline">{label}</Button>)}</>
      )}
      {(item.mayMute ?? (!item.mine && moderates && !item.fromOperation)) && (
        <Button onClick={() => void act(() => setChatMuted(item.authorId, true, 'Silenciado a partir de uma mensagem'), () => setSilenced({ id: item.authorId, name: item.author }))} size="sm" variant="outline"><VolumeX aria-hidden="true" />Silenciar</Button>
      )}
    </div>
  );
}
