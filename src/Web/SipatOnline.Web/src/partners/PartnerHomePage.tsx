import { Search } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { ErrorNote } from '@/components/ui/error-note';
import { Input } from '@/components/ui/input';
import { EmptyState, Page } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { plain } from '@/lib/search';
import LoadingState from '@/LoadingState';
import { getPartnerPanel, type PartnerCompanyCard as Card, type PartnerPanel } from './api';
import PartnerCompanyCard, { trainingMoment } from './PartnerCompanyCard';
import NewCompanyButton from './NewCompanyButton';
import PartnerDemoCard from './PartnerDemoCard';
import PartnerHero from './PartnerHero';
import { enterPartnerCompany } from './partnerMode';
import PartnerResaleTable from './PartnerResaleTable';
import { getErrorMessage } from '@/lib/errorMessage';

/** What comes first on the panel: what runs now, then what is coming, then the rest; the inactive ones last. */
const weight = (card: Card) => (!card.isActive ? 9 : { live: 0, soon: 1, past: 2, none: 3 }[trainingMoment(card).tone]);
export const panelOrder = (cards: Card[]) =>
  [...cards].sort((a, b) => weight(a) - weight(b) || a.name.localeCompare(b.name, 'pt-BR'));

/**
 * The partner's panel: its name, its seal and its numbers on its own colour, the invitation to its demonstration company
 * while it has none, one wide card per company, and its resale table. `seeAs` is the operation seeing a partner's
 * panel as the partner does: it reads, opens nothing and goes into no company from here.
 */
export default function PartnerHomePage({ seeAs, logo, manager }: { seeAs?: string; logo?: string | null; manager?: string }) {
  const [panel, setPanel] = useState<PartnerPanel | null>(null);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const [opened, setOpened] = useState(0);

  useEffect(() => {
    let alive = true;
    if (!opened) setPanel(null);
    getPartnerPanel(seeAs).then(value => { if (alive) setPanel(value); },
      failure => { if (alive) setError(getErrorMessage(failure, 'Não foi possível abrir o painel.')); });
    return () => { alive = false; };
  }, [seeAs, opened]);

  const shown = useMemo(() => {
    const term = plain(search.trim());
    return panelOrder(panel?.cards ?? []).filter(card => !term || plain(card.name).includes(term));
  }, [panel, search]);

  if (error) return <Page><ErrorNote framed>{error}</ErrorNote></Page>;
  if (!panel) return <LoadingState>Carregando o painel...</LoadingState>;

  return (
    <Page className="gap-6">
      <PartnerHero logo={logo} manager={seeAs ? undefined : manager} panel={panel} />
      {!seeAs && !panel.cards.some(card => card.isDemo) && <PartnerDemoCard onOpened={() => setOpened(count => count + 1)} partner={panel.name} />}

      {panel.cards.length === 0 ? (
        <EmptyState className="rounded-2xl bg-card py-14" action={seeAs ? undefined : <NewCompanyButton />}
          description={seeAs ? 'Este parceiro ainda não tem empresas.' : 'Contrate a SIPAT do seu cliente pela sua tabela de revenda. Paga, a empresa aparece aqui, pronta para você montar o treinamento.'}
          title="Sua primeira empresa começa aqui" />
      ) : (
        <section aria-label="Empresas" className="grid gap-3">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="m-0 mr-auto text-lg font-semibold tracking-tight">Empresas</h2>
            <label className="relative flex min-w-56 items-center text-muted-foreground max-sm:w-full">
              <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
              <Input aria-label="Buscar empresa" className="pl-9" onChange={event => { setSearch(event.target.value); setPage(0); }} placeholder="Buscar empresa" value={search} />
            </label>
            {!seeAs && <NewCompanyButton className="max-sm:w-full" />}
          </div>
          {shown.length === 0 && <p className="m-0 text-sm text-muted-foreground">Nenhuma empresa com esse nome.</p>}
          {shown.slice(page * size, (page + 1) * size).map(card => (
            <PartnerCompanyCard card={card} key={card.id} onEnter={target => enterPartnerCompany(target.id)}
              onUpgrade={target => enterPartnerCompany(target.id, '/admin/plano')} seeing={!!seeAs} />
          ))}
          {shown.length > 0 && <Pagination label="empresas" onPage={setPage} onSize={setSize} page={page} size={size} total={shown.length} />}
        </section>
      )}
      {panel.prices && panel.prices.length > 0 && <PartnerResaleTable prices={panel.prices} />}
    </Page>
  );
}
