import { useEffect, useState } from 'react';
import { listEntries, type EntryRow, type PlatformCompanyOverview } from '@/api';
import { brasiliaToday, dayLabel, daysUntil } from '@/access/dates';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import LifecycleHistory from './LifecycleHistory';
import { RenewalWaitingMark, StageBadge } from './LifecycleMarks';
import { companyChanged, moveNames, stageLooks, type LifeCompany } from './lifecycleLook';
import { movesOf, type Move } from './lifecycleMoves';
import LifecycleMoveDialog from './LifecycleMoveDialog';
import { lifecycleStage, type Stage } from './lifecycleStage';

/** The main path of a company, from the purchase to the end of its SIPAT. "Sem prazo" and "Inativa" are off it. */
const path: { stage: Stage | 'bought'; label: string }[] = [
  { stage: 'bought', label: 'Compra' },
  { stage: 'waiting', label: 'Aguardando liberação' },
  { stage: 'open', label: 'Aberta' },
  { stage: 'soon', label: 'Vence em 7 dias' },
  { stage: 'closed', label: 'Encerrada' },
];

/** What a stage off the path is, in a few words, on top of the dimmed trail. */
const offPath: Partial<Record<Stage, string>> = { noTerm: 'Sem prazo · nunca fecha', inactive: 'Inativa · ninguém entra' };

/** The moves that take the company forward: the button that stands out. The others are outlined. */
const forward: Move[] = ['extend', 'reopen', 'open', 'letIn', 'reactivate'];

const daysText = (days: number) => (days === 1 ? '1 dia' : `${days} dias`);

/** Where the company stands, in plain words: "Aberta até 17/01/2027 · faltam 30 dias". */
export function statusLine(life: LifeCompany): string {
  const { company, stage } = life;
  const until = company.accessUntil;
  if (stage === 'waiting') return 'Boleto esperando liberação';
  if (stage === 'noTerm') return company.isDemo ? 'Demonstração sem último dia' : 'Sem último dia: a empresa nunca fecha';
  if (stage === 'inactive') return until ? `Ninguém entra · nada foi apagado · prazo até ${dayLabel(until)}` : 'Ninguém entra · nada foi apagado';
  if (!until) return '';
  if (stage === 'closed') return `Encerrada em ${dayLabel(until)} · só o administrador entra, para ler`;
  const left = daysUntil(until);
  if (stage === 'soon') return `${left === 0 ? 'Vence hoje' : `Vence em ${daysText(left)}`} · ${dayLabel(until)}`;
  return `Aberta até ${dayLabel(until)} · ${left === 1 ? 'falta' : 'faltam'} ${daysText(left)}`;
}

/** The five points of the path joined by a line: the ones passed in gray, the current one larger in its colour, the next ones outlined. */
function Trail({ stage }: { stage: Stage }) {
  const at = path.findIndex(point => point.stage === stage);
  const off = offPath[stage];
  return <div className="relative">
    <ol aria-label="Caminho da empresa" className={cn('m-0 grid list-none grid-cols-5 p-0', off && 'opacity-40 grayscale')}>
      {path.map((point, index) => {
        const state = at < 0 || index > at ? 'next' : index < at ? 'passed' : 'current';
        return <li aria-current={state === 'current' ? 'step' : undefined} className="relative grid justify-items-center gap-2 text-center" data-state={state} key={point.stage}>
          {/* the line from the point before up to this one: gray where the company already went */}
          {index > 0 && <span aria-hidden="true" className={cn('absolute top-[11px] right-1/2 h-0.5 w-full -translate-y-1/2 rounded-full', state === 'next' ? 'bg-border' : 'bg-zinc-300')} />}
          <span aria-hidden="true" className="relative grid size-[22px] place-items-center">
            <span className={cn('block rounded-full motion-safe:transition-[width,height,background-color] motion-safe:duration-300',
              state === 'current' ? cn('size-[22px] ring-4', stageLooks[stage].bar, stageLooks[stage].halo)
                : state === 'passed' ? 'size-3 bg-zinc-400' : 'size-3 border-2 border-zinc-300 bg-card')} />
          </span>
          <span className={cn('px-1 text-xs leading-tight text-balance', state === 'current' ? 'font-semibold text-foreground' : 'text-muted-foreground')}>
            {point.label}<span className="sr-only">{state === 'current' ? ', etapa atual' : state === 'passed' ? ', já passou' : ''}</span>
          </span>
        </li>;
      })}
    </ol>
    {off && <span className="absolute inset-x-0 top-0 grid h-[22px] place-items-center"><StageBadge className="shadow-sm" stage={stage}>{off}</StageBadge></span>}
  </div>;
}

/**
 * "Ciclo de vida" of one company, on its own page in the operation: where it is on its path, in a trail and in words, how many
 * times it was opened again, and the moves it may make from there. Each move asks first and goes through the route that
 * already does it (the same windows as the list of companies and Pendentes); after it, the section and the page read again.
 */
export default function CompanyLifecycle({ company, onChanged }: { company: PlatformCompanyOverview; onChanged: () => void }) {
  const today = brasiliaToday();
  const [entries, setEntries] = useState<EntryRow[] | null>(null);
  const [entriesDown, setEntriesDown] = useState(false);
  const [version, setVersion] = useState(0);
  const [moving, setMoving] = useState<Move | null>(null);
  const [notice, setNotice] = useState('');

  // the orders of Pendentes say if the purchase that opened it, or another SIPAT of it, waits for the operation
  useEffect(() => {
    let current = true;
    listEntries().then(
      found => { if (current) { setEntries(found.entries.filter(row => row.companyId === company.id)); setEntriesDown(false); } },
      () => { if (current) { setEntries([]); setEntriesDown(true); } });
    return () => { current = false; };
  }, [company.id, version]);

  const entry = entries?.find(row => row.entry === 'Waiting' && !row.renewal) ?? null;
  const renewalWaiting = !!entries?.some(row => row.entry === 'Waiting' && row.renewal);
  const stage = lifecycleStage({ ...company, entry: entry?.entry }, today);
  const life: LifeCompany = { company, stage, entry, renewalWaiting };
  const moves = movesOf({ ...company, entry: entry?.entry }, today);

  const done = (message: string) => {
    setMoving(null);
    setNotice(message);
    setVersion(value => value + 1);
    onChanged();
    window.dispatchEvent(new Event(companyChanged));
  };

  return <section aria-labelledby="company-lifecycle-title" className="grid gap-5 rounded-lg bg-card px-5 py-4 shadow-card">
    <div className="flex flex-wrap items-center gap-2">
      <h2 className="m-0 mr-1 text-lg font-semibold tracking-tight" id="company-lifecycle-title">{company.name}</h2>
      {entries && <StageBadge stage={stage} />}
      {renewalWaiting && <RenewalWaitingMark />}
    </div>

    {!entries ? <p className="m-0 text-sm text-muted-foreground">Carregando...</p> : <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_18rem]">
      <div className="grid content-start gap-5">
        <Trail stage={stage} />
        <p className="m-0 text-[0.9375rem] font-medium">{statusLine(life)}</p>
        {entriesDown && <p className="m-0 text-xs text-warning" role="status">Não foi possível ler Pendentes: uma compra esperando liberação pode aparecer como Inativa.</p>}
        {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
        {moves.length > 0 && <div aria-label="Mudar a etapa" className="flex flex-wrap gap-2" role="group">
          {moves.map(({ move }) => <Button key={move} onClick={() => { setNotice(''); setMoving(move); }} size="sm" variant={forward.includes(move) ? 'default' : 'outline'}>{moveNames[move]}</Button>)}
        </div>}
      </div>
      <div className="lg:border-l lg:border-border lg:pl-6">
        <LifecycleHistory companyId={company.id} renewals={company.renewals ?? 0} version={version} />
      </div>
    </div>}

    {moving && <LifecycleMoveDialog life={life} move={moving} onClose={() => setMoving(null)} onDone={done} today={today} />}
  </section>;
}
