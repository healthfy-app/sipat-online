import { ChevronRight, MessageCircle, Send, ShieldCheck } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Page, PageHeader } from '@/components/ui/page';
import { usePlan } from '@/plans/PlanContext';
import { Avatar } from '@/profile/Avatar';
import { cn } from '@/lib/utils';

interface Said { id: number; author: string; text: string; at: string; mine?: boolean }
const groups: { id: string; name: string; kind: string; unread: number; messages: Said[] }[] = [
  {
    id: 'geral', name: 'Geral', kind: 'Toda a empresa', unread: 3, messages: [
      { id: 1, author: 'Administração', text: 'Bom dia, pessoal! A SIPAT começou. O dia 1 já está liberado.', at: '08:02', mine: true },
      { id: 2, author: 'Maria Aparecida', text: 'Já fiz! O vídeo da postura é muito bom.', at: '08:40' },
      { id: 3, author: 'João Carlos', text: 'Fiz agora no café. O jogo da memória é difícil', at: '09:15' },
      { id: 4, author: 'Beatriz Souza', text: 'A Fábrica está em 1º no ranking!', at: '09:21' },
    ],
  },
  {
    id: 'fabrica', name: 'Fábrica', kind: 'Unidade', unread: 1, messages: [
      { id: 5, author: 'Beatriz Souza', text: 'Quem ainda não fez o dia 2?', at: '10:05' },
      { id: 6, author: 'Carlos Henrique', text: 'Faço no fim do turno.', at: '10:07' },
    ],
  },
  {
    id: 'escritorio', name: 'Escritório', kind: 'Unidade', unread: 0, messages: [
      { id: 7, author: 'Ana Lima', text: 'A pausa para alongamento hoje é às 15h, combinado?', at: '11:30' },
      { id: 8, author: 'Administração', text: 'Combinado! Vou lembrar aqui no grupo.', at: '11:32', mine: true },
    ],
  },
];

/** The chat as it would be in the company, to open the groups and write: sending is of the plan that has it. */
export default function ChatTaste() {
  const { ask } = usePlan();
  const [open, setOpen] = useState('geral');
  const [read, setRead] = useState<ReadonlySet<string>>(new Set(['geral']));
  const [text, setText] = useState('');
  const group = groups.find(item => item.id === open) ?? groups[0];
  const choose = (id: string) => { setOpen(id); setRead(current => new Set(current).add(id)); };
  const send = (event: FormEvent) => { event.preventDefault(); if (text.trim()) ask('chat'); };

  return <div className="page-content">
    <Page>
      <PageHeader description="Um grupo com toda a empresa e um para cada unidade, moderado pela sua administração." eyebrow="GESTÃO DA EMPRESA" title="Chat" />
      <div className="grid overflow-hidden rounded-2xl border border-border bg-card shadow-card md:h-[34rem] md:grid-cols-[19rem_minmax(0,1fr)]">
        <div className="flex min-h-0 flex-col border-border max-md:border-b md:border-r">
          <p className="m-0 flex min-h-15 items-center gap-2.5 bg-[#14694b] px-4 text-[0.9375rem] font-semibold text-white"><MessageCircle aria-hidden="true" className="size-5" />Chat da empresa</p>
          <ul className="m-0 list-none p-0">
            {groups.map(item => <li key={item.id}>
              <button aria-current={item.id === open ? 'true' : undefined} className={cn('m-0 flex min-h-16 w-full cursor-pointer items-center gap-3 border-0 border-b border-border px-4 py-2.5 text-left text-foreground transition-colors focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring', item.id === open ? 'bg-accent' : 'bg-card hover:bg-accent/60')} onClick={() => choose(item.id)} type="button">
                <span aria-hidden="true" className="grid size-10 shrink-0 place-items-center rounded-full bg-accent text-accent-foreground"><MessageCircle className="size-5" /></span>
                <span className="grid min-w-0 flex-1"><strong className="truncate text-[0.9375rem] font-semibold">{item.name}</strong><span className="text-[0.8125rem] text-muted-foreground">{item.kind}</span></span>
                {item.unread > 0 && !read.has(item.id)
                  ? <span className="grid min-w-6 place-items-center rounded-full bg-[#14694b] px-2 py-1 text-xs leading-none font-bold text-white">{item.unread}</span>
                  : <ChevronRight aria-hidden="true" className="size-4 text-muted-foreground" />}
              </button>
            </li>)}
          </ul>
          <button className="m-0 mt-auto flex min-h-13 w-full cursor-pointer items-center gap-3 border-0 border-t border-border bg-card px-4 py-2.5 text-left text-sm font-semibold text-foreground transition-colors hover:bg-accent/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring max-md:hidden" onClick={() => ask('chat')} type="button">
            <ShieldCheck aria-hidden="true" className="size-5 text-primary" /><span className="flex-1">Moderação</span>
          </button>
        </div>
        <section aria-label={`Conversa do grupo ${group.name}`} className="flex min-h-96 min-w-0 flex-col">
          <header className="grid min-h-15 content-center gap-0.5 border-b border-border px-5">
            <strong className="text-[0.9375rem] leading-tight font-semibold">{group.name}</strong>
            <span className="text-xs text-muted-foreground">{group.kind}</span>
          </header>
          <div className="flex min-h-0 flex-1 flex-col gap-2.5 overflow-y-auto bg-[#e4eae7] px-4 py-4">
            {group.messages.map(item => <div className={cn('flex max-w-full items-end gap-2', item.mine && 'flex-row-reverse')} key={item.id}>
              {!item.mine && <Avatar name={item.author} picture={null} />}
              <div className={cn('grid max-w-[78%] gap-0.5 rounded-2xl px-3 py-2 text-[0.9375rem] leading-snug shadow-card', item.mine ? 'rounded-br-md bg-[#14694b] text-white' : 'rounded-bl-md border border-[#cfd8d4] bg-white text-[#12241f]')}>
                {!item.mine && <strong className="text-xs font-semibold text-primary">{item.author}</strong>}
                <span>{item.text}</span>
                <span className={cn('justify-self-end text-xs font-medium', item.mine ? 'text-white/85' : 'text-[#4a5c56]')}>{item.at}</span>
              </div>
            </div>)}
          </div>
          <form className="flex items-center gap-2 border-t border-border p-3" onSubmit={send}>
            <label className="sr-only" htmlFor="chat-taste-text">Mensagem para o grupo {group.name}</label>
            <input autoComplete="off" className="m-0 h-11 min-w-0 flex-1 rounded-full border border-input bg-background px-4 text-[0.9375rem] focus-visible:outline-2 focus-visible:outline-ring" id="chat-taste-text" maxLength={500} onChange={event => setText(event.target.value)} placeholder={`Escreva para o grupo ${group.name}`} value={text} />
            <button aria-label="Enviar" className="m-0 grid size-11 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-[#14694b] p-0 text-white transition-[background-color,transform] hover:bg-[#0f5a40] active:scale-95 disabled:opacity-50" disabled={!text.trim()} type="submit"><Send aria-hidden="true" className="size-5" /></button>
          </form>
        </section>
      </div>
    </Page>
  </div>;
}
