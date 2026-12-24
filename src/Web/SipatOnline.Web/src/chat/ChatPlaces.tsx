import { ChevronRight, Headset, LifeBuoy, MessageCircle, ShieldCheck } from 'lucide-react';
import type { ReactNode } from 'react';
import type { ChatState } from '@/api';
import { cn } from '@/lib/utils';
import { hasSupport } from './chatHelp';
import type { Heading, Place } from './chatPlace';
import { mark } from './help/HelpPieces';
import { plural } from '@/lib/format';

const placeRow = 'flex min-h-16 w-full cursor-pointer items-center gap-3 border-0 border-b border-border bg-card px-4 py-2.5 text-left text-foreground transition-colors hover:bg-accent/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring';

/** A line of the list that opens a channel of the help, marked so it is not taken for one more group. */
function HelpRowButton({ icon: Icon, title, subtitle, news, onOpen }: { icon: typeof LifeBuoy; title: ReactNode; subtitle: ReactNode; news: string | null; onOpen: () => void }) {
  return (
    <button className={placeRow} onClick={onOpen} type="button">
      <span aria-hidden="true" className={cn(mark, 'size-10')}><Icon className="size-5" /></span>
      <span className="grid min-w-0 flex-1">
        <strong className="truncate text-[0.9375rem] font-semibold">{title}</strong>
        <span className="truncate text-[0.8125rem] text-muted-foreground">{subtitle}</span>
      </span>
      {news
        ? <span className="shrink-0 rounded-full bg-signal px-2 py-1 text-xs leading-none font-bold text-on-signal tabular-nums">{news}</span>
        : <ChevronRight aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />}
    </button>
  );
}

/** What there is in the chat: the help first, then the groups the person is in. */
export function ChatPlaces({ state, asking, desk, support, onPlace }: { state: ChatState; asking: Heading; /** Whose requests there are to answer. */ desk: string; support: Heading; onPlace: (place: Place) => void }) {
  const { asks, answers, waiting, unread } = state.help;
  const answered = unread > 0 ? plural(unread, 'resposta nova', 'respostas novas') : null;
  return (
    <div className="flex flex-1 flex-col overflow-y-auto">
      {state.available && state.muted && <p className="m-0 bg-warning-soft px-4 py-2.5 text-[0.8125rem] text-warning" role="status">Você pode ler, mas não pode escrever nos grupos. Fale com a administração da sua empresa.</p>}
      <ul className="m-0 list-none p-0">
        {asks && <li><HelpRowButton icon={LifeBuoy} news={answered} onOpen={() => onPlace({ at: 'ask' })} subtitle={asking.subtitle} title={asking.title} /></li>}
        {answers && <li><HelpRowButton icon={LifeBuoy} news={waiting > 0 ? `${waiting > 99 ? '99+' : waiting} esperando` : null} onOpen={() => onPlace({ at: 'desk' })} subtitle={desk} title="Pedidos de ajuda" /></li>}
        {hasSupport(state.help) && <li><HelpRowButton icon={Headset} news={answered} onOpen={() => onPlace({ at: 'support' })} subtitle={support.subtitle} title={support.title} /></li>}
        {state.groups.map(item => (
          <li key={item.id}>
            <button className={placeRow} onClick={() => onPlace({ at: 'group', group: item })} type="button">
              <span aria-hidden="true" className="grid size-10 shrink-0 place-items-center rounded-full bg-accent text-accent-foreground"><MessageCircle className="size-5" /></span>
              <span className="grid min-w-0 flex-1">
                <strong className="truncate text-[0.9375rem] font-semibold" data-no-translate={item.id !== 'geral' || undefined}>{item.name}</strong>
                <span className="text-[0.8125rem] text-muted-foreground">{item.id === 'geral' ? 'Toda a empresa' : 'Unidade'}</span>
              </span>
              {item.unread > 0
                ? <span className="grid min-w-6 place-items-center rounded-full bg-sipat px-2 py-1 text-xs font-bold leading-none text-white">{item.unread > 99 ? '99+' : item.unread}<span className="sr-only"> mensagens novas</span></span>
                : <ChevronRight aria-hidden="true" className="size-4 text-muted-foreground" />}
            </button>
          </li>
        ))}
      </ul>
      {state.available && state.moderates && (
        <div className="mt-auto border-t border-border">
          <button className={cn(placeRow, 'min-h-13 border-b-0')} onClick={() => onPlace({ at: 'moderation' })} type="button">
            <ShieldCheck aria-hidden="true" className="size-5 text-primary" />
            <span className="flex-1 text-sm font-semibold">Moderação</span>
            {state.reports > 0 && <span className="rounded-full bg-signal px-2 py-1 text-xs font-bold leading-none text-on-signal">{state.reports} {state.reports === 1 ? 'denúncia' : 'denúncias'}</span>}
          </button>
        </div>
      )}
    </div>
  );
}

