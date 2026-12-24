import type { SipatEvent } from '@/api';
import { trainingEnded } from '@/access/dates';
import { Button } from '@/components/ui/button';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { Page, PageHeader, EmptyState } from '@/components/ui/page';
import { Pagination } from '@/components/ui/pagination';
import LoadingState from '@/components/LoadingState';
import { usePlan } from '@/plans/PlanContext';
import PlanStrip from '@/plans/PlanStrip';
import PublishDialog from '@/trainings/PublishDialog';
import type { Shut } from '@/trainings/card/TrainingCard';
import { trainingGrid } from '@/trainings/trainingGrid';
import { useUnitScope } from '@/trainings/audience/unitScope';
import NewSipatButton from './NewSipatButton';
import NoSipats from './NoSipats';
import ReadyShelf from '@/sipatBuilder/tray/ReadyShelf';
import SipatCard from './SipatCard';
import SipatsFilters from './SipatsFilters';
import { useSipatActions } from './useSipatActions';
import { useSipatList } from './useSipatList';
import { useSipatsData } from './useSipatsData';

const endedShut: ReadonlySet<Shut> = new Set<Shut>(['edit', 'cover', 'publish', 'end', 'reactivate', 'delete']);
const allShut: ReadonlySet<Shut> = new Set<Shut>([...endedShut, 'duplicate']);

/** What the page says it lists, to who builds them, to who coordinates units and to who only takes them. */
function pageDescription(held: boolean, mine: boolean): string {
  if (held) return 'Os treinamentos que a SIPAT Online preparou para a sua empresa. Entre e veja a grade de cada um.';
  return mine ? 'Os treinamentos da sua unidade, e os da empresa que chegam a ela.' : 'Os treinamentos da empresa, cada um com os seus dias.';
}

/**
 * The trainings of a company, the way Conteúdos lists its own: a search, a filter by phase and by who they are for, and
 * the same card for each. It opens on all of them, so a training just created shows up right away.
 * Newest year first; several can be published at the same time. Every plan has its trainings (sipatonline.com.br/plans.html):
 * on Bronze they are the operation's, made for the company or taken from the ready ones, to be seen and followed; what
 * changes one shows with a lock and offers the upgrade. From Prata on the company builds its own.
 * `operator`: the operation, inside a company. A coordinator has here the trainings of their units, which are theirs, and
 * the company's that reach them, to be seen, followed and copied into one of theirs.
 */
export default function SipatsPage({ basePath, operator = false }: { basePath: string; operator?: boolean }) {
  const unitScope = useUnitScope();
  const plan = usePlan();
  const held = !operator && plan.locked('grid');
  // the SIPAT is over (the company reads only), and its trainings that ended are frozen: the operation is held by neither
  const closed = plan.readOnly;
  const frozen = (event: SipatEvent): ReadonlySet<Shut> | undefined => {
    if (closed) return allShut;
    return plan.termed && trainingEnded(event.endsAt) ? endedShut : undefined;
  };
  const data = useSipatsData({ held, mine: unitScope.mine });
  const { events, summaries, registry, ready, error } = data;
  const actions = useSipatActions({ data, basePath, operator, unitScope });
  const { notice, publishing, setPublishing, publish } = actions;
  const list = useSipatList({ events, summaries, place: unitScope.place });
  const { total, shown, years, showAll, size, setSize, setPage, currentPage } = list;

  return <Page>
    <PageHeader actions={!(held && unitScope.mine) && <NewSipatButton basePath={basePath} held={held} />} description={pageDescription(held, unitScope.mine)} title="Conteúdos" />
    {!operator && <PlanStrip />}
    <ErrorNote>{error}</ErrorNote>
    <DoneNote>{notice}</DoneNote>
    {!events && !error && <LoadingState>Carregando os treinamentos...</LoadingState>}
    {events && total === 0 && <NoSipats basePath={basePath} held={held} mine={unitScope.mine} ready={ready} />}

    {total > 0 && <SipatsFilters held={held} list={list} registry={registry} />}
    {total > 0 && shown.length === 0 && <EmptyState action={<Button onClick={showAll} variant="outline">Ver todos os treinamentos</Button>} description="Tente outro nome, outra fase ou outro setor." title="Nenhum treinamento encontrado." />}

    {years.map(([year, items]) => <section aria-label={`Treinamentos de ${year}`} className="grid gap-3" key={year}>
      <h2 className="m-0 text-sm font-semibold tracking-wide text-muted-foreground">{year}</h2>
      <ul className={trainingGrid}>
        {items.map(event => <li key={event.id}>
          <SipatCard actions={actions} basePath={basePath} event={event} frozen={frozen(event)} held={held} operator={operator} registry={registry}
            summary={summaries.get(event.id)} unitCount={unitScope.units.length} />
        </li>)}
      </ul>
    </section>)}
    {shown.length > 0 && <Pagination label="Paginação dos treinamentos" onPage={setPage} onSize={setSize} page={currentPage} size={size} total={shown.length} />}

    {held && ready && ready.length > 0 && <ReadyShelf basePath={basePath} items={ready} />}
    {publishing && <PublishDialog onClose={() => setPublishing(null)} onPublish={() => publish(publishing)} opensByDay={summaries.get(publishing.id)?.opensByDay}
      sipatId={publishing.id} targets={summaries.get(publishing.id)?.targets} title={publishing.title} />}
  </Page>;
}
