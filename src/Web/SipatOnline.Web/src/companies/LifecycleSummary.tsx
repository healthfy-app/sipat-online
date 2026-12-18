import { ArrowRight } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { getCompanyRenewals, type CompanyRenewals } from '@/api';
import { brasiliaToday, dayLabel } from '@/access/dates';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import { RenewalWaitingMark, renewalsText, StageBadge } from './LifecycleMarks';
import { moveNames, stageLooks, termOf, type LifeCompany } from './lifecycleLook';
import { movesOf, type Move } from './lifecycleMoves';
import { PlanBadge } from './PlanSelect';
import { PeopleCount } from './PeopleLimitDialog';

/** The day of a moment, as a calendar in Brasília says it. */
const dayAt = (moment: string) => dayLabel(brasiliaToday(new Date(moment)));

/** "2027-01-15→2027-02-14 · motivo" as the operator reads it. */
const changeText = (detail: string) => detail.replace(/(\d{4})-(\d{2})-(\d{2})/g, '$3/$2/$1').replace('→', ' → ');

/**
 * The summary of a company, opened from its card: plan, people, until when it is open, its stage, each time it was opened
 * again and the latest changes of its last day, with the moves it may make ("Mover para…", for who does not drag).
 */
export default function LifecycleSummary({ life, today, onMove, onClose }: {
  life: LifeCompany; today: string; onMove: (move: Move) => void; onClose: () => void;
}) {
  const { company } = life;
  const [history, setHistory] = useState<CompanyRenewals | null>(null);
  const [failure, setFailure] = useState('');
  useEffect(() => {
    let current = true;
    getCompanyRenewals(company.id).then(found => { if (current) setHistory(found); }, (error: unknown) => { if (current) setFailure(getErrorMessage(error)); });
    return () => { current = false; };
  }, [company.id]);
  const moves = movesOf({ ...company, entry: life.entry?.entry }, today);
  const renewals = company.renewals ?? 0;

  return <Dialog description={<span className="flex flex-wrap items-center gap-1.5"><StageBadge stage={life.stage} />{life.renewalWaiting && <RenewalWaitingMark />}</span>} onClose={onClose} size="lg" title={company.name}>
    <div className="grid gap-6">
      <dl className="m-0 grid grid-cols-2 gap-3 sm:grid-cols-4">
        <Fact label="Plano"><PlanBadge plan={company.plan ?? 'Diamante'} /></Fact>
        <Fact label="Pessoas"><PeopleCount company={company} /></Fact>
        <Fact label="Aberta até">{termOf(company).replace(/^aberta até /, '')}</Fact>
        <Fact label="Renovações"><span className="tabular-nums">↻ {renewals}</span></Fact>
      </dl>

      {failure && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{failure}</p>}
      <Part title={renewals === 0 ? 'Renovações' : `Renovações · ${renewalsText(renewals)}`}>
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

      <Part title="Mover para…">
        {moves.length === 0 ? <Empty>Daqui, nenhuma etapa aceita esta empresa.</Empty>
          : <div className="flex flex-wrap gap-2">{moves.map(({ to, move }) => <Button key={move} onClick={() => onMove(move)} variant="outline">
            <span aria-hidden="true" className={cn('size-2 rounded-full', stageLooks[to].bar)} />{stageLooks[to].name}{' '}
            <span className="font-normal text-muted-foreground">· {moveNames[move]}</span>
          </Button>)}</div>}
      </Part>

      <div className="flex flex-wrap justify-end gap-2 border-t border-border pt-4">
        <Button asChild variant="ghost"><Link to={`/platform/companies/${company.id}`}>Abrir a empresa <ArrowRight /></Link></Button>
        <Button onClick={onClose} variant="outline">Fechar</Button>
      </div>
    </div>
  </Dialog>;
}

function Fact({ label, children }: { label: string; children: ReactNode }) {
  return <div className="grid content-start gap-1 rounded-lg bg-muted/60 px-3 py-2.5">
    <dt className="text-xs font-medium text-muted-foreground">{label}</dt>
    <dd className="m-0 text-sm font-semibold">{children}</dd>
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
