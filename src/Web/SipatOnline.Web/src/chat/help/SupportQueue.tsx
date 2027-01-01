import { Search } from 'lucide-react';
import type { HelpRow, HelpStatus, SupportDesk, SupportQuery } from '@/api';
import { NativeSelect } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { HelpList } from './HelpList';
import { QueueRow } from './HelpPieces';
import type { useHelpList } from './useHelpList';

export type SupportView = Exclude<SupportQuery['view'], 'lately'>;
const views: { id: SupportView; label: string; empty: string }[] = [
  { id: 'waiting', label: 'Para responder', empty: 'Nenhuma empresa esperando. Quando um administrador pedir suporte, aparece aqui.' },
  { id: 'answered', label: 'Respondidos', empty: 'Nenhum pedido respondido em aberto.' },
  { id: 'closed', label: 'Encerrados', empty: 'Nenhum pedido encerrado.' },
  { id: 'participants', label: 'Dos participantes', empty: 'Os participantes ainda não pediram ajuda.' },
];
const situations: { id: HelpStatus | ''; label: string }[] = [
  { id: '', label: 'Todas as situações' }, { id: 'waiting', label: 'Esperando a empresa' }, { id: 'answered', label: 'Respondidos' }, { id: 'closed', label: 'Encerrados' },
];

/** The left column of the support: which requests to see, the search and the queue. */
export function SupportQueue({ view, status, companyId, query, search, open, list, onView, onStatus, onCompany, onQuery, onOpen }: {
  view: SupportView;
  status: HelpStatus | '';
  companyId: string;
  query: string;
  /** The words the list on screen was asked with. */
  search: string;
  open: HelpRow | null;
  list: ReturnType<typeof useHelpList<SupportDesk>>;
  onView: (view: SupportView) => void;
  onStatus: (status: HelpStatus | '') => void;
  onCompany: (companyId: string) => void;
  onQuery: (query: string) => void;
  onOpen: (row: HelpRow) => void;
}) {
  const { desk } = list;
  return (
    <div className={cn('flex min-h-0 min-w-0 flex-col border-r border-border max-[980px]:border-r-0', open && 'max-[980px]:hidden')}>
      <div aria-label="Quais pedidos ver" className="grid grid-cols-2 gap-1 border-b border-border p-2" role="group">
        {views.map(({ id, label }) => {
          const count = desk?.counts[id] ?? 0;
          return (
            <button aria-pressed={view === id} className={cn('m-0 flex min-h-9 cursor-pointer items-center justify-between gap-2 rounded-lg border-0 bg-transparent px-3 text-left text-[0.8125rem] font-semibold text-muted-foreground transition-colors hover:bg-accent focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring',
              view === id && 'bg-accent text-accent-foreground')} key={id} onClick={() => onView(id)} type="button">
              {label}
              {count > 0 && <span className={cn('min-w-5 rounded-full px-1.5 py-0.5 text-center text-[0.6875rem] leading-none font-bold tabular-nums', id === 'waiting' ? 'bg-signal text-on-signal' : 'bg-muted text-muted-foreground')}>{count > 99 ? '99+' : count}</span>}
            </button>
          );
        })}
      </div>
      <div className="grid gap-2 border-b border-border p-2">
        <label className="relative m-0 flex items-center text-muted-foreground">
          <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
          <input aria-label="Buscar nos pedidos" className="m-0 h-9 w-full rounded-lg border border-border bg-card pr-3 pl-9 font-sans text-sm text-foreground outline-none placeholder:text-muted-foreground focus:border-primary"
            onChange={event => onQuery(event.target.value)} placeholder="Buscar por nome ou palavra" type="search" value={query} />
        </label>
        {((desk?.companies.length ?? 0) > 1 || view === 'participants') && (
          <div className="flex gap-2">
            {(desk?.companies.length ?? 0) > 1 && <NativeSelect aria-label="Empresa" onChange={event => onCompany(event.target.value)} value={companyId}>
              <option value="">Todas as empresas</option>
              {desk?.companies.map(company => <option data-no-translate key={company.id} value={company.id}>{company.name}</option>)}
            </NativeSelect>}
            {view === 'participants' && <NativeSelect aria-label="Situação" onChange={event => onStatus(event.target.value as HelpStatus | '')} value={status}>
              {situations.map(item => <option key={item.id} value={item.id}>{item.label}</option>)}
            </NativeSelect>}
          </div>
        )}
      </div>
      <div className="flex min-h-0 flex-1 flex-col overflow-y-auto [scrollbar-width:thin]">
        <HelpList empty={search ? 'Nada encontrado com essa busca.' : views.find(item => item.id === view)?.empty ?? ''} list={list}>
          {row => <QueueRow current={open?.id === row.id} onOpen={() => onOpen(row)} row={row} status={view === 'participants'} />}
        </HelpList>
      </div>
    </div>
  );
}
