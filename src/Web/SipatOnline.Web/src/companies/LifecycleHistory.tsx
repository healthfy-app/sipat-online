import { useEffect, useState, type ReactNode } from 'react';
import { getCompanyRenewals, type CompanyRenewals } from '@/api';
import { brasiliaToday, dayLabel } from '@/access/dates';
import { getErrorMessage } from '@/courseEditor/courseFormat';

/** The day of a moment, as a calendar in Brasília says it. */
const dayAt = (moment: string) => dayLabel(brasiliaToday(new Date(moment)));

/** "2027-01-15→2027-02-14 · motivo" as the operator reads it. */
const changeText = (detail: string) => detail.replace(/(\d{4})-(\d{2})-(\d{2})/g, '$3/$2/$1').replace('→', ' → ');

/**
 * Each time the company was opened again (by the site or by the operation, and until when) and the latest changes of its
 * last day. Read again whenever `version` changes, after a move.
 */
export default function LifecycleHistory({ companyId, renewals, version = 0 }: { companyId: string; renewals: number; version?: number }) {
  const [history, setHistory] = useState<CompanyRenewals | null>(null);
  const [failure, setFailure] = useState('');
  useEffect(() => {
    let current = true;
    setFailure('');
    getCompanyRenewals(companyId).then(found => { if (current) setHistory(found); }, (error: unknown) => { if (current) setFailure(getErrorMessage(error)); });
    return () => { current = false; };
  }, [companyId, version]);

  return <div className="grid content-start gap-5">
    {failure && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{failure}</p>}
    <Part title={`Renovações: ${renewals}`}>
      {!history ? <Waiting failed={!!failure} />
        : history.renewals.length === 0 ? <Empty>Ainda não renovou. A compra que abriu a empresa não conta.</Empty>
          : <ul className="m-0 grid list-none gap-1.5 p-0">{history.renewals.map(renewal => <li className="flex flex-wrap items-baseline gap-x-2 text-sm" key={`${renewal.at}-${renewal.origin}`}>
            <span className="font-medium tabular-nums">{dayAt(renewal.at)}</span>
            <span className="text-muted-foreground">{renewal.origin === 'site' ? 'pelo site' : 'pela operação'}{renewal.until ? ` · aberta até ${dayLabel(renewal.until)}` : ''}</span>
          </li>)}</ul>}
    </Part>
    <Part title="Últimas mudanças de prazo">
      {!history ? <Waiting failed={!!failure} />
        : history.changes.length === 0 ? <Empty>Nenhuma mudança de prazo registrada.</Empty>
          : <ul className="m-0 grid list-none gap-1.5 p-0">{history.changes.map(change => <li className="flex flex-wrap items-baseline gap-x-2 text-sm" key={`${change.at}-${change.detail}`}>
            <span className="font-medium tabular-nums">{dayAt(change.at)}</span>
            <span className="min-w-0 break-words text-muted-foreground">{changeText(change.detail)}</span>
          </li>)}</ul>}
    </Part>
  </div>;
}

function Part({ title, children }: { title: string; children: ReactNode }) {
  return <section aria-label={title} className="grid gap-2">
    <h3 className="m-0 text-sm font-semibold">{title}</h3>
    {children}
  </section>;
}

const Empty = ({ children }: { children: ReactNode }) => <p className="m-0 text-sm text-muted-foreground">{children}</p>;

const Waiting = ({ failed }: { failed: boolean }) => (failed ? <Empty>Não foi possível ler agora.</Empty> : <Empty>Carregando...</Empty>);
