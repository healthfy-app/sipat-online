import { BadgeCheck, Building2, CalendarCheck, Users } from 'lucide-react';
import type { ComponentType } from 'react';
import { CountUp } from '@/components/ui/count-up';
import { DrillBox } from '@/drill/DrillBox';
import type { PartnerPanel } from './api';

function Number({ icon: Icon, label, value, onOpen, says, pressed }: {
  icon: ComponentType<{ className?: string }>; label: string; value: number; onOpen: () => void; says: string; pressed?: boolean;
}) {
  return (
    <div className="relative grid gap-1.5 rounded-2xl bg-white/[0.08] px-5 py-4 ring-1 ring-white/15 backdrop-blur-sm transition-colors duration-200 hover:bg-white/[0.12]">
      <span className="flex items-center gap-2 text-xs font-semibold tracking-[0.06em] text-white/75 uppercase"><Icon className="size-4" />{label}</span>
      <CountUp className="text-3xl font-semibold tracking-tight tabular-nums" value={value} />
      {value > 0 && <DrillBox label={label} onOpen={onOpen} pressed={pressed} says={says} />}
    </div>
  );
}

const sinceText = (iso: string) => new Date(iso).toLocaleDateString('pt-BR', { month: 'long', year: 'numeric', timeZone: 'America/Sao_Paulo' });

/**
 * The top of the partner's panel, on its own colour: its logo, who is in, its name, the seal that says it is a partner
 * of SIPAT Online (and since when), and its three numbers. It is what makes the portal the partner's own place. Two of
 * the numbers are of the companies listed right under it, and choose which ones are there (`onlyRunning`, `onShow`).
 */
export default function PartnerHero({ panel, running, logo, manager, onlyRunning, onShow, onPeople }: {
  panel: PartnerPanel; /** How many of its companies have a training running. */ running: number; logo?: string | null; manager?: string;
  onlyRunning: boolean; onShow: (onlyRunning: boolean) => void; onPeople: () => void;
}) {
  const first = manager?.trim().split(/\s+/)[0];
  return (
    <section className="relative isolate grid gap-7 overflow-hidden rounded-3xl bg-[radial-gradient(130%_150%_at_0%_0%,var(--rank-glow),var(--rank-mid)_45%,var(--rank-deep))] p-8 text-white shadow-card max-sm:gap-5 max-sm:p-5">
      <div aria-hidden="true" className="pointer-events-none absolute -top-28 -right-20 -z-10 size-80 rounded-full bg-white/10 blur-3xl" />
      <div aria-hidden="true" className="pointer-events-none absolute inset-x-0 bottom-0 -z-10 h-px bg-linear-to-r from-transparent via-white/40 to-transparent" />
      <div className="flex flex-wrap items-center gap-x-5 gap-y-4">
        {logo && <span className="grid size-[4.5rem] shrink-0 place-items-center overflow-hidden rounded-2xl bg-white p-2.5 shadow-[0_18px_40px_-18px_rgb(0_0_0/55%)] ring-1 ring-white/60"><img alt="" className="max-h-full max-w-full object-contain" src={logo} /></span>}
        <div className="grid min-w-0 flex-[1_1_12rem] gap-1.5">
          <p className="m-0 text-sm font-medium text-white/80">{first ? `Olá, ${first}. Este é o painel da` : 'Painel do parceiro'}</p>
          <h1 className="m-0 text-[clamp(1.6rem,3vw,2.25rem)] font-semibold leading-tight tracking-[-0.025em] text-balance" data-no-translate>{panel.name}</h1>
        </div>
        <p className="m-0 inline-flex items-center gap-2.5 rounded-full bg-white/[0.12] py-2 pr-4 pl-2.5 text-sm ring-1 ring-white/25 backdrop-blur-sm">
          <span className="grid size-7 place-items-center rounded-full bg-white text-[color:var(--rank-deep)]"><BadgeCheck aria-hidden="true" className="size-[1.125rem]" /></span>
          <span className="grid leading-tight">
            <strong className="font-semibold">Parceiro SIPAT Online</strong>
            {panel.since && <span className="text-xs text-white/75">desde {sinceText(panel.since)}</span>}
          </span>
        </p>
      </div>
      <div className="grid grid-cols-3 gap-3 max-[720px]:grid-cols-1">
        <Number icon={Building2} label="Empresas" onOpen={() => onShow(false)} pressed={!onlyRunning} says="Ver todas as empresas" value={panel.companies} />
        <Number icon={Users} label="Pessoas" onOpen={onPeople} says="Ver as pessoas de cada empresa" value={panel.people} />
        <Number icon={CalendarCheck} label="Treinamentos em andamento" onOpen={() => onShow(!onlyRunning)} pressed={onlyRunning} says="Ver as empresas com treinamento em andamento" value={running} />
      </div>
    </section>
  );
}
