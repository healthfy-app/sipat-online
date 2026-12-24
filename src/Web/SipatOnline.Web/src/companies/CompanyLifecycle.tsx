import { useEffect, useState } from 'react';
import { listEntries, type EntryRow, type PlatformCompanyOverview } from '@/api';
import { brasiliaToday } from '@/access/dates';
import { Button } from '@/components/ui/button';
import LifecycleHistory from './LifecycleHistory';
import { RenewalWaitingMark, StageBadge } from './LifecycleMarks';
import { companyChanged, moveNames, type LifeCompany } from './lifecycleLook';
import { movesOf, type Move } from './lifecycleMoves';
import LifecycleMoveDialog from './LifecycleMoveDialog';
import { lifecycleStage } from './lifecycleStage';
import LifecycleTerm from './LifecycleTerm';
import { periodStart } from './termFigure';
import LifecycleTrail from './LifecycleTrail';
import { useCompanyRenewals } from './useCompanyRenewals';

/** The moves that take the company forward: the button that stands out. The others are outlined. */
const forward: Move[] = ['extend', 'reopen', 'open', 'letIn', 'reactivate'];

/**
 * "Ciclo de vida" of one company, on its own page in the operation: where it is on its path, in a trail and in words, how many
 * times it was opened again, and the moves it may make from there. Each move asks first and goes through the route that
 * already does it (the same windows as the list of companies and Pendentes); after it, the section and the page read again.
 * On a wide screen the renewals and the history stand beside the path, so the page fills the window; under it on a narrower one.
 */
export default function CompanyLifecycle({ company, onChanged }: { company: PlatformCompanyOverview; onChanged: () => void }) {
  const today = brasiliaToday();
  const [entries, setEntries] = useState<EntryRow[] | null>(null);
  const [entriesDown, setEntriesDown] = useState(false);
  const [version, setVersion] = useState(0);
  const [moving, setMoving] = useState<Move | null>(null);
  const [notice, setNotice] = useState('');
  const { history, failure } = useCompanyRenewals(company.id, version);

  // the orders of Pendentes say if the purchase that opened it, or another SIPAT of it, waits for the operation
  useEffect(() => {
    let current = true;
    listEntries({ offset: 0, limit: 100, companyId: company.id }).then(
      found => { if (current) { setEntries(found.items); setEntriesDown(false); } },
      () => { if (current) { setEntries([]); setEntriesDown(true); } });
    return () => { current = false; };
  }, [company.id, version]);

  const entry = entries?.find(row => row.entry === 'Waiting' && !row.renewal) ?? null;
  const renewalWaiting = !!entries?.some(row => row.entry === 'Waiting' && row.renewal);
  const stage = lifecycleStage({ ...company, entry: entry?.entry }, today);
  const life: LifeCompany = { company, stage, entry, renewalWaiting };
  const moves = movesOf({ ...company, entry: entry?.entry }, today);
  const start = stage === 'open' || stage === 'soon' ? periodStart(company.accessUntil, history, today) : null;

  const done = (message: string) => {
    setMoving(null);
    setNotice(message);
    setVersion(value => value + 1);
    onChanged();
    window.dispatchEvent(new Event(companyChanged));
  };

  return <section aria-labelledby="company-lifecycle-title" className="grid items-start gap-5 min-[1280px]:grid-cols-[minmax(0,1fr)_minmax(20rem,26rem)]">
    <div className="overflow-hidden rounded-lg bg-card shadow-card">
      <div className="grid gap-5 px-7 pt-6 pb-7 max-sm:px-4 max-sm:pt-5 max-sm:pb-5">
        <div className="flex flex-wrap items-center gap-2">
          <h2 className="m-0 mr-1 text-lg font-semibold tracking-tight" id="company-lifecycle-title">{company.name}</h2>
          {entries && <StageBadge stage={stage} />}
          {renewalWaiting && <RenewalWaitingMark />}
        </div>
        {!entries ? <p className="m-0 text-sm text-muted-foreground">Carregando...</p> : <LifecycleTerm life={life} start={start} />}
        {entriesDown && <p className="m-0 text-xs text-warning" role="status">Não foi possível ler Pendentes: uma compra esperando liberação pode aparecer como Inativa.</p>}
        {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
      </div>

      {entries && <div className="border-t border-border bg-muted/30 px-7 py-7 max-sm:px-2 max-sm:py-5">
        <LifecycleTrail stage={stage} start={start} until={company.accessUntil} />
      </div>}

      {entries && moves.length > 0 && <div className="flex flex-wrap items-center gap-x-4 gap-y-2 border-t border-border px-7 py-4 max-sm:px-4">
        <span aria-hidden="true" className="text-[0.8125rem] font-medium text-muted-foreground">Mudar a etapa</span>
        <div aria-label="Mudar a etapa" className="flex flex-wrap gap-2" role="group">
          {moves.map(({ move }) => <Button key={move} onClick={() => { setNotice(''); setMoving(move); }} variant={forward.includes(move) ? 'default' : 'outline'}>{moveNames[move]}</Button>)}
        </div>
      </div>}
    </div>

    {entries && <LifecycleHistory failure={failure} history={history} renewals={company.renewals ?? 0} />}

    {moving && <LifecycleMoveDialog life={life} move={moving} onClose={() => setMoving(null)} onDone={done} today={today} />}
  </section>;
}
