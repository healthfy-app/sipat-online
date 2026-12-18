import { Building2, CalendarCheck, Search, Users } from 'lucide-react';
import { useEffect, useMemo, useState, type ComponentType } from 'react';
import { CountUp } from '@/components/ui/count-up';
import { Input } from '@/components/ui/input';
import { EmptyState, Page } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import LoadingState from '@/LoadingState';
import { getPartnerPanel, type PartnerCompanyCard as Card, type PartnerPanel } from './api';
import PartnerCompanyCard, { trainingMoment } from './PartnerCompanyCard';
import { enterPartnerCompany } from './partnerMode';

/** What comes first on the panel: what runs now, then what is coming, then the rest; the inactive ones last. */
const weight = (card: Card) => (!card.isActive ? 9 : { live: 0, soon: 1, past: 2, none: 3 }[trainingMoment(card).tone]);
export const panelOrder = (cards: Card[]) =>
  [...cards].sort((a, b) => weight(a) - weight(b) || a.name.localeCompare(b.name, 'pt-BR'));

function Number({ icon: Icon, label, value }: { icon: ComponentType<{ className?: string }>; label: string; value: number }) {
  return (
    <div className="grid gap-1 rounded-2xl bg-white/10 px-5 py-4 ring-1 ring-white/15 backdrop-blur-sm">
      <span className="flex items-center gap-2 text-xs font-semibold tracking-[0.06em] text-white/75 uppercase"><Icon className="size-4" />{label}</span>
      <CountUp className="text-3xl font-semibold tracking-tight tabular-nums" value={value} />
    </div>
  );
}

/**
 * The partner's panel: its name and numbers on its own colour, then one wide card per company. `seeAs` is the
 * operation seeing a partner's panel as the partner does: it reads, and goes into no company from here.
 */
export default function PartnerHomePage({ seeAs, logo }: { seeAs?: string; logo?: string | null }) {
  const [panel, setPanel] = useState<PartnerPanel | null>(null);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();

  useEffect(() => {
    let alive = true;
    setPanel(null);
    getPartnerPanel(seeAs).then(value => { if (alive) setPanel(value); },
      failure => { if (alive) setError(failure instanceof Error ? failure.message : 'Não foi possível abrir o painel.'); });
    return () => { alive = false; };
  }, [seeAs]);

  const shown = useMemo(() => {
    const term = search.trim().toLocaleLowerCase('pt-BR');
    return panelOrder(panel?.cards ?? []).filter(card => !term || card.name.toLocaleLowerCase('pt-BR').includes(term));
  }, [panel, search]);

  if (error) return <Page><p className="form-error" role="alert">{error}</p></Page>;
  if (!panel) return <LoadingState>Carregando o painel...</LoadingState>;

  return (
    <Page className="gap-6">
      <section className="relative grid gap-6 overflow-hidden rounded-3xl bg-[radial-gradient(130%_150%_at_0%_0%,var(--rank-glow),var(--rank-mid)_45%,var(--rank-deep))] p-8 text-white shadow-card max-sm:p-5">
        <div className="flex items-center gap-4">
          {logo && <span className="grid size-16 shrink-0 place-items-center overflow-hidden rounded-2xl bg-white p-2 shadow-card"><img alt="" className="max-h-full max-w-full object-contain" src={logo} /></span>}
          <div className="grid gap-1">
            <p className="m-0 text-[0.6875rem] font-bold tracking-[0.12em] text-white/70 uppercase">Painel do parceiro · SIPAT Online</p>
            <h1 className="m-0 text-[clamp(1.6rem,3vw,2.25rem)] font-semibold leading-tight tracking-[-0.025em]">{panel.name}</h1>
          </div>
        </div>
        <div className="grid grid-cols-3 gap-3 max-[720px]:grid-cols-1">
          <Number icon={Building2} label="Empresas" value={panel.companies} />
          <Number icon={Users} label="Pessoas" value={panel.people} />
          <Number icon={CalendarCheck} label="Treinamentos em andamento" value={panel.trainingsRunning} />
        </div>
      </section>

      {panel.cards.length === 0 ? (
        <EmptyState description={seeAs ? 'Este parceiro ainda não tem empresas.' : 'Quando uma empresa for contratada por você, ela aparece aqui, pronta para montar o treinamento.'}
          title="Sua primeira empresa começa aqui" />
      ) : (
        <section aria-label="Empresas" className="grid gap-3">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="m-0 text-lg font-semibold tracking-tight">Empresas</h2>
            <label className="relative flex min-w-56 items-center text-muted-foreground max-sm:w-full">
              <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
              <Input aria-label="Buscar empresa" className="pl-9" onChange={event => { setSearch(event.target.value); setPage(0); }} placeholder="Buscar empresa" value={search} />
            </label>
          </div>
          {shown.length === 0 && <p className="m-0 text-sm text-muted-foreground">Nenhuma empresa com esse nome.</p>}
          {shown.slice(page * size, (page + 1) * size).map(card => (
            <PartnerCompanyCard card={card} key={card.id} onEnter={target => enterPartnerCompany(target.id)}
              onUpgrade={target => enterPartnerCompany(target.id, '/admin/plano')} seeing={!!seeAs} />
          ))}
          {shown.length > size && <Pagination label="empresas" onPage={setPage} onSize={setSize} page={page} size={size} total={shown.length} />}
        </section>
      )}
    </Page>
  );
}
