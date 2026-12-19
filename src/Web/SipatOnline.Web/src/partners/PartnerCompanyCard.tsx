import { ArrowRight, ArrowUpCircle, CalendarDays, Users } from 'lucide-react';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { companyAddress } from '@/companies/CompanyAddress';
import PlanMedal from '@/companies/PlanMedal';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { metalButton } from '@/plans/metal';
import type { PartnerCompanyCard as Card } from './api';

/** The company's address beside the one on screen (the partner's, or the operation's): only the first name changes. */
const besideOps = () => window.location.host.replace(/^[^.]+\./, 'ops.');

const day = (iso: string) => new Date(iso).toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' });

/** Where the company's training stands today: running, coming, over, or none yet. */
export function trainingMoment(card: Card, now = new Date()): { label: string; tone: 'live' | 'soon' | 'past' | 'none' } {
  const starts = card.currentTrainingStartsAt ? new Date(card.currentTrainingStartsAt) : null;
  const ends = card.currentTrainingEndsAt ? new Date(card.currentTrainingEndsAt) : null;
  if (!card.currentTraining) return { label: 'Nenhum treinamento ainda', tone: 'none' };
  if (starts && starts > now) return { label: `Começa em ${day(starts.toISOString())}`, tone: 'soon' };
  if (ends && ends < now) return { label: `Terminou em ${day(ends.toISOString())}`, tone: 'past' };
  return { label: ends ? `Em andamento até ${day(ends.toISOString())}` : 'Em andamento', tone: 'live' };
}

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
 * (`seeing`), there is no way in nor up.
 */
export default function PartnerCompanyCard({ card, seeing, onEnter, onUpgrade }: {
  card: Card; seeing: boolean; onEnter: (card: Card) => void; onUpgrade: (card: Card) => void;
}) {
  const moment = trainingMoment(card);
  const share = card.maxPeople ? Math.min(100, Math.round((card.people / card.maxPeople) * 100)) : null;
  return (
    <article aria-label={card.name} className={cn(
      'group grid grid-cols-[auto_minmax(0,1fr)_minmax(0,14rem)_minmax(0,16rem)_auto] items-center gap-x-6 gap-y-4 rounded-2xl bg-card p-5 shadow-card',
      'transition-[box-shadow,translate] duration-200 hover:-translate-y-0.5 hover:shadow-card-hover motion-reduce:hover:translate-y-0',
      'max-[1100px]:grid-cols-[auto_minmax(0,1fr)_auto] max-[640px]:grid-cols-[auto_minmax(0,1fr)]',
      !card.isActive && 'opacity-70',
    )}>
      <CompanyAvatar className="size-16 rounded-xl p-1.5 text-lg" logo={card.logoReference} name={card.name} />
      <div className="grid min-w-0 gap-1">
        <div className="flex flex-wrap items-center gap-2">
          <h3 className="m-0 truncate text-lg font-semibold tracking-tight">{card.name}</h3>
          <PlanMedal plan={card.plan} upgrade={false} />
          {card.isDemo && <span className="rounded-full bg-accent px-2 py-0.5 text-xs font-semibold text-accent-foreground">Demonstração</span>}
          {!card.isActive && <span className="rounded-full bg-muted px-2 py-0.5 text-xs font-semibold text-muted-foreground">Inativa</span>}
        </div>
        <p className="m-0 truncate text-sm text-muted-foreground">{companyAddress(card.key, besideOps()).replace(/^https?:\/\//, '')}</p>
      </div>
      <div className="grid gap-1.5 max-[1100px]:col-span-3 max-[1100px]:col-start-1 max-[640px]:col-span-2">
        <p className="m-0 flex items-center gap-1.5 text-sm">
          <Users aria-hidden="true" className="size-4 text-muted-foreground" />
          <strong className="font-semibold">{card.people}</strong>
          <span className="text-muted-foreground">{card.maxPeople ? `de ${card.maxPeople} pessoas` : card.people === 1 ? 'pessoa' : 'pessoas'}</span>
        </p>
        {share !== null && <div aria-hidden="true" className="h-1.5 overflow-hidden rounded-full bg-muted">
          <div className="h-full rounded-full bg-primary transition-[width] duration-500" style={{ width: `${share}%` }} />
        </div>}
      </div>
      <div className="grid min-w-0 gap-1.5 max-[1100px]:col-span-3 max-[1100px]:col-start-1 max-[640px]:col-span-2">
        <p className="m-0 truncate text-sm font-semibold" title={card.currentTraining ?? undefined}>{card.currentTraining ?? 'Sem treinamento'}</p>
        <span className={cn('inline-flex w-fit items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-semibold', tones[moment.tone])}>
          <CalendarDays aria-hidden="true" className="size-3.5" />{moment.label}
        </span>
      </div>
      {!seeing && <div className="grid gap-2 max-[1100px]:row-start-1 max-[1100px]:col-start-3 max-[640px]:col-span-2 max-[640px]:col-start-1 max-[640px]:row-start-auto">
        <Button aria-label={`Entrar na ${card.name}`} className="max-[640px]:w-full" disabled={!card.isActive} onClick={() => onEnter(card)}>
          Entrar<ArrowRight aria-hidden="true" className="transition-transform duration-200 group-hover:translate-x-0.5" />
        </Button>
        {card.isActive && card.plan !== 'Diamante' && <button aria-label={`Subir a ${card.name} para o Diamante`}
          className={cn('inline-flex min-h-9 cursor-pointer items-center justify-center gap-1.5 rounded-xl border-0 px-3 text-xs font-bold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring', metalButton.Diamante)}
          onClick={() => onUpgrade(card)} type="button"><ArrowUpCircle aria-hidden="true" className="size-4" />Diamante</button>}
      </div>}
    </article>
  );
}
