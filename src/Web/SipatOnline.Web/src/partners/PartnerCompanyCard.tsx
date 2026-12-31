import { ArrowRight, ArrowUpCircle, CalendarDays, Users } from 'lucide-react';
import { trainingEnded, trainingStarted } from '@/access/dates';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { addressBeside } from '@/companies/insideCompanyAddress';
import PlanMedal from '@/companies/plan/PlanMedal';
import { Button } from '@/components/ui/button';
import { DrillNumber, DrillText } from '@/drill/DrillNumber';
import { calendarDay, lastCalendarDay, whole } from '@/lib/format';
import { cn } from '@/lib/utils';
import { metalButton } from '@/plans/metal';
import { topPlan } from '@/plans/planCatalog';
import type { PartnerCompanyCard as Card } from './api';

/** Where the company's training stands today: running, coming, over, or none yet. */
export function trainingMoment(card: Card, now = new Date()): { label: string; tone: 'live' | 'soon' | 'past' | 'none' } {
  const { currentTrainingStartsAt, currentTrainingEndsAt } = card;
  const starts = currentTrainingStartsAt ? new Date(currentTrainingStartsAt) : null;
  const ends = currentTrainingEndsAt ? new Date(currentTrainingEndsAt) : null;
  if (!card.currentTraining) return { label: 'Nenhum treinamento ainda', tone: 'none' };
  if (starts && !trainingStarted(currentTrainingStartsAt!, now)) return { label: `Começa em ${calendarDay(starts, true)}`, tone: 'soon' };
  if (ends && trainingEnded(currentTrainingEndsAt!, now)) return { label: `Terminou em ${lastCalendarDay(ends, true)}`, tone: 'past' };
  return { label: ends ? `Em andamento até ${lastCalendarDay(ends, true)}` : 'Em andamento', tone: 'live' };
}

/** Whether the company's training is running today. */
export const isRunning = (card: Card): boolean => trainingMoment(card).tone === 'live';

const tones = {
  live: 'bg-accent text-accent-foreground',
  soon: 'bg-warning-soft text-warning',
  past: 'bg-muted text-muted-foreground',
  none: 'bg-muted text-muted-foreground',
};

/**
 * One company of the partner, wide and alone on its line: the logo, the name and address, the plan, how many people of
 * how many, the training and where it stands, and the way in. A company below the Diamante has the way up to it, made of
 * its metal: it opens the company's plans, where the partner buys it at the site's checkout. Seen by the operation
 * (`seeing`), there is no way in nor up. `onSee` opens the partner's own page of its people or of its trainings.
 */
export default function PartnerCompanyCard({ card, seeing, onEnter, onUpgrade, onSee }: {
  card: Card; seeing: boolean; onEnter: (card: Card) => void; onUpgrade: (card: Card) => void; onSee: (card: Card, page: 'colaboradores' | 'conteudos') => void;
}) {
  const moment = trainingMoment(card);
  const share = card.maxPeople ? Math.min(100, Math.round((card.people / card.maxPeople) * 100)) : null;
  return (
    <article aria-label={card.name} className={cn(
      'group grid grid-cols-[auto_minmax(0,1fr)_minmax(0,14rem)_minmax(0,16rem)_auto] items-center gap-x-6 gap-y-4 rounded-2xl bg-card p-5 shadow-card',
      'transition-[box-shadow,translate] duration-200 hover:-translate-y-0.5 hover:shadow-card-hover motion-reduce:hover:translate-y-0',
      'max-[1100px]:grid-cols-[auto_minmax(0,1fr)_auto] max-[640px]:grid-cols-[auto_minmax(0,1fr)]',
      !card.isActive && 'opacity-70',
    )} data-no-translate="hints">
      <CompanyAvatar className="size-16 rounded-xl p-1.5 text-lg" logo={card.logoReference} name={card.name} />
      <div className="grid min-w-0 gap-1">
        <div className="flex flex-wrap items-center gap-2">
          <h3 className="m-0 truncate text-lg font-semibold tracking-tight" data-no-translate>{card.name}</h3>
          <PlanMedal plan={card.plan} upgrade={false} />
          {card.isDemo && <span className="rounded-full bg-accent px-2 py-0.5 text-xs font-semibold text-accent-foreground">Demonstração</span>}
          {!card.isActive && <span className="rounded-full bg-muted px-2 py-0.5 text-xs font-semibold text-muted-foreground">Inativa</span>}
        </div>
        <p className="m-0 truncate text-sm text-muted-foreground">{addressBeside(card.key).replace(/^https?:\/\//, '')}</p>
      </div>
      <div className="grid gap-1.5 max-[1100px]:col-span-3 max-[1100px]:col-start-1 max-[640px]:col-span-2">
        <p className="m-0 flex items-center gap-1.5 text-sm">
          <Users aria-hidden="true" className="size-4 text-muted-foreground" />
          <DrillNumber onOpen={() => onSee(card, 'colaboradores')} says="Ver as pessoas" value={card.people}>
            <strong className="font-semibold">{whole(card.people)}</strong>{' '}
            <span className="text-muted-foreground">{card.maxPeople ? `de ${whole(card.maxPeople)} pessoas` : card.people === 1 ? 'pessoa' : 'pessoas'}</span>
          </DrillNumber>
        </p>
        {share !== null && <div aria-hidden="true" className="h-1.5 overflow-hidden rounded-full bg-muted">
          <div className="h-full rounded-full bg-primary transition-[width] duration-500" style={{ width: `${share}%` }} />
        </div>}
      </div>
      <div className="grid min-w-0 gap-1.5 max-[1100px]:col-span-3 max-[1100px]:col-start-1 max-[640px]:col-span-2">
        <p className="m-0 truncate text-sm font-semibold">{card.currentTraining
          ? <DrillText className="text-foreground" onOpen={() => onSee(card, 'conteudos')} says="Ver quem concluiu"><span data-no-translate title={card.currentTraining}>{card.currentTraining}</span></DrillText>
          : 'Sem treinamento'}</p>
        <span className={cn('inline-flex w-fit items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-semibold', tones[moment.tone])}>
          <CalendarDays aria-hidden="true" className="size-3.5" />{moment.label}
        </span>
      </div>
      {!seeing && <div className="grid min-w-28 gap-2 max-[1100px]:row-start-1 max-[1100px]:col-start-3 max-[640px]:col-span-2 max-[640px]:col-start-1 max-[640px]:row-start-auto">
        <Button aria-label={`Entrar na ${card.name}`} className="max-[640px]:w-full" disabled={!card.isActive} onClick={() => onEnter(card)}>
          Entrar<ArrowRight aria-hidden="true" className="transition-transform duration-200 group-hover:translate-x-0.5" />
        </Button>
        {card.isActive && card.plan !== topPlan && <button aria-label={`Subir a ${card.name} para o ${topPlan}`}
          className={cn('inline-flex min-h-9 cursor-pointer items-center justify-center gap-1.5 rounded-xl border-0 px-3 text-xs font-bold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring', metalButton[topPlan])}
          onClick={() => onUpgrade(card)} type="button"><ArrowUpCircle aria-hidden="true" className="size-4" />{topPlan}</button>}
      </div>}
    </article>
  );
}
