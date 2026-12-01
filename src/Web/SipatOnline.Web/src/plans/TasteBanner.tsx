import { ArrowRight, Check } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Sparkle } from '@/components/ui/sparkle';
import { stage, StageRings } from '@/learning/Stage';
import { cn } from '@/lib/utils';
import { offers, type PlanLock } from './offers';
import { usePlan } from './PlanContext';
import { AvailableIn, PlanMedallion, UpgradeButton } from './PlanPieces';

/**
 * Across the top of a page the plan does not have: the person is in, sees it and tries everything, and this says which
 * plan it is of and how to have it. What they do below is never kept.
 */
export default function TasteBanner({ lock, text, className }: {
  lock: PlanLock;
  /** What can be tried here, when the usual line does not say it. */
  text?: string;
  className?: string;
}) {
  const { companyName } = usePlan();
  const offer = offers[lock];
  return <section aria-label={`${offer.name}: demonstração`} className={cn(stage, 'grid gap-x-10 gap-y-6 rounded-3xl px-[clamp(1.25rem,2.6vw,2.25rem)] py-[clamp(1.25rem,2.4vw,2rem)] lg:grid-cols-[minmax(0,1fr)_auto] lg:items-center', className)}>
    <StageRings className="-top-64 -right-32" />
    <Sparkle className="absolute top-6 right-[32%] size-3 text-signal opacity-0 motion-safe:animate-twinkle max-lg:hidden" />
    <Sparkle className="absolute bottom-7 right-[26%] size-2 text-mint opacity-0 motion-safe:animate-twinkle [animation-delay:1000ms] max-lg:hidden" />
    <div className="flex items-start gap-5 max-sm:flex-col max-sm:gap-4">
      <PlanMedallion plan={offer.from} />
      <div className="grid min-w-0 gap-2.5">
        <AvailableIn plan={offer.from} />
        <h2 className="m-0 text-[clamp(1.375rem,2.2vw,1.875rem)] leading-[1.15] font-semibold tracking-[-0.022em] text-balance text-white">{offer.title}</h2>
        <p className="m-0 max-w-[62ch] text-[0.9375rem] leading-relaxed text-white/80">{text ?? 'Pode entrar e mexer à vontade: é uma demonstração, e nada do que você fizer aqui fica salvo. Para valer na sua empresa, é só fazer o upgrade.'}</p>
        <ul className="m-0 flex list-none flex-wrap gap-x-5 gap-y-1.5 p-0 max-sm:hidden">
          {offer.points.slice(0, 3).map(point => <li className="flex items-center gap-1.5 text-[0.8125rem] leading-snug font-medium text-white/85" key={point}>
            <Check aria-hidden="true" className="size-3.5 shrink-0 text-mint" strokeWidth={3} />{point}
          </li>)}
        </ul>
      </div>
    </div>
    <div className="grid justify-items-stretch gap-1.5 max-lg:justify-items-start max-sm:justify-items-stretch">
      <UpgradeButton companyName={companyName} plan={offer.from}>Fazer upgrade para o {offer.from}</UpgradeButton>
      <Link className="inline-flex min-h-10 items-center justify-center gap-1.5 rounded-sm text-sm font-semibold text-white/85 no-underline underline-offset-4 hover:text-white hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white" to="/admin/plano">Comparar os planos <ArrowRight aria-hidden="true" className="size-4" /></Link>
    </div>
  </section>;
}
