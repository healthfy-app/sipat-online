import { Lock, Plus, Search } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  cancelSipatEvent, deleteSipat, setTrainingCover, getCompanyAdministrationId, launchSipat, listReadyTrainings, listSipatPlans, openSipatWeek, reactivateSipatEvent,
  type CompanyRegistry, type ReadyTraining, type SipatEvent, type SipatPlanSummary,
} from '@/api';
import { trainingEnded } from '@/access/dates';
import { Button, buttonVariants } from '@/components/ui/button';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { pluralize } from '@/courseEditor/courseFormat';
import { plain } from '@/lib/search';
import LoadingState from '@/LoadingState';
import { talkLink } from '@/plans/offers';
import { usePlan } from '@/plans/PlanContext';
import { PlanTag } from '@/plans/PlanPieces';
import PlanStrip from '@/plans/PlanStrip';
import { listAllSipatEvents } from './listAllSipatEvents';
import ReadyShelf from './ReadyShelf';
import { phaseGroup, phaseGroups, phaseLabel, preparing, sipatPhase, type PhaseGroup } from './sipatPhase';
import AudienceFilter from '@/trainings/AudienceFilter';
import { audienceLabel } from '@/trainings/audienceLabel';
import { duplicateTraining, myGroups } from '@/trainings/duplicateTraining';
import TrainingCard, { type Shut } from '@/trainings/TrainingCard';
import { periodLabel, runtime } from '@/trainings/trainingFormat';
import PublishDialog from '@/trainings/PublishDialog';
import { copyTrainingLink } from '@/trainings/trainingLink';
import { inChoice } from '@/trainings/UnitTree';
import { trainingInPlace, usePlaceReset, useUnitScope } from '@/trainings/unitScope';
import { trainingGrid } from '@/trainings/trainingGrid';
import { companyRegistry } from '@/collaborators/companyPeople';
import { getErrorMessage } from '@/lib/errorMessage';

const endedShut: ReadonlySet<Shut> = new Set<Shut>(['edit', 'cover', 'publish', 'end', 'reactivate', 'delete']);
const allShut: ReadonlySet<Shut> = new Set<Shut>([...endedShut, 'duplicate']);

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
  const navigate = useNavigate();
  const unitScope = useUnitScope();
  const plan = usePlan();
  const held = !operator && plan.locked('grid');
  // the SIPAT is over (the company reads only), and its trainings that ended are frozen: the operation is held by neither
  const closed = plan.readOnly;
  const frozen = (event: SipatEvent): ReadonlySet<Shut> | undefined => {
    if (closed) return allShut;
    return plan.termed && trainingEnded(event.endsAt) ? endedShut : undefined;
  };
  const [events, setEvents] = useState<SipatEvent[] | null>(null);
  const [plans, setPlans] = useState<SipatPlanSummary[]>([]);
  // the units and sectors, to say who each training is for; the list works without them
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  // the operation's trainings the company can take, on a plan that takes them (null while they load)
  const [ready, setReady] = useState<ReadyTraining[] | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  // the training an action is running on (reactivate, duplicate, delete, open in the editor)
  const [working, setWorking] = useState<string | null>(null);
  // the draft about to be published, while who receives it is said
  const [publishing, setPublishing] = useState<SipatEvent | null>(null);
  const [query, setQuery] = useState('');
  // every visit starts on all of them: a new draft must show up right away
  const [phase, setPhase] = useState<PhaseGroup | 'all'>('all');
  // the units and sectors marked in "Para quem" (none: everyone's)
  const [audience, setAudience] = useState(() => new Map<string, Set<string>>());
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  // another unit is another list, read from its first page
  usePlaceReset(() => setPage(0));

  useEffect(() => {
    let current = true;
    companyRegistry().then(loaded => { if (current) setRegistry(loaded); }, () => undefined);
    Promise.all([listAllSipatEvents(), listSipatPlans()])
      .then(([loaded, summaries]) => { if (current) { setEvents(loaded); setPlans(summaries); } })
      .catch((failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, []);

  useEffect(() => {
    // the ready ones are taken for the whole company, by its administration
    if (!held || unitScope.mine) return;
    let current = true;
    listReadyTrainings().then(loaded => { if (current) setReady(loaded); }, () => { if (current) setReady([]); });
    return () => { current = false; };
  }, [held, unitScope.mine]);

  const summaries = useMemo(() => new Map(plans.map(item => [item.sipatEventId, item])), [plans]);
  const summaryOf = (event: SipatEvent) => summaries.get(event.id);
  const phaseOf = (event: SipatEvent) => sipatPhase(event, summaryOf(event)?.days ?? 0);
  /** Theirs to change; the others, for a coordinator, are the company's: only to be seen. */
  const theirs = (event: SipatEvent) => summaryOf(event)?.own !== false;

  // with a unit chosen at the top: its trainings and the ones of the whole company
  const inScope = useMemo(
    () => (events ?? []).filter(event => trainingInPlace(summaries.get(event.id), unitScope.place)),
    [events, summaries, unitScope.place],
  );
  const shown = useMemo(() => {
    const text = plain(query.trim());
    return inScope.filter(event => (phase === 'all' || phaseGroup(sipatPhase(event, summaries.get(event.id)?.days ?? 0)) === phase)
      && inChoice(summaries.get(event.id)?.targets ?? [], audience)
      && (!text || plain(event.title).includes(text)));
  }, [inScope, summaries, query, phase, audience]);

  // what was filtered out may leave the page asked for past the end
  const currentPage = Math.min(page, Math.max(0, Math.ceil(shown.length / size) - 1));
  const years = useMemo(() => {
    const yearOf = (event: SipatEvent) => new Date(event.startsAt).getUTCFullYear();
    const onPage = [...shown].sort((a, b) => yearOf(b) - yearOf(a)).slice(currentPage * size, (currentPage + 1) * size);
    const byYear = new Map<number, SipatEvent[]>();
    for (const event of onPage) byYear.set(yearOf(event), [...(byYear.get(yearOf(event)) ?? []), event]);
    return [...byYear.entries()];
  }, [shown, currentPage, size]);

  async function run(event: SipatEvent, action: () => Promise<void>) {
    setWorking(event.id); setError(''); setNotice('');
    try { await action(); } catch (failure) { setError(getErrorMessage(failure)); } finally { setWorking(null); }
  }

  const reactivate = (event: SipatEvent) => run(event, async () => {
    const back = await reactivateSipatEvent(event.id);
    setEvents(known => (known ?? []).map(item => (item.id === back.id ? back : item)));
    setNotice(`"${back.title}" voltou como rascunho. Abra, confira os dias e publique de novo.`);
  });

  /** The pencil: the training in the video editor. The company has its own page; the operation edits in Conteúdo. */
  const edit = (event: SipatEvent) => run(event, async () => {
    if (!operator) { navigate(`${basePath}/${event.id}/editar`); return; }
    // the card already knows the training's content; an ended one opens too
    const courseId = summaryOf(event)?.courseId ?? (await openSipatWeek(event.id)).courseId;
    navigate(`/platform/courses/${courseId}/edit`);
  });

  /** A new draft for the same people (the company's, copied by a coordinator, is for their units), with the same days; the dates are set on the copy. */
  const duplicate = (event: SipatEvent) => run(event, async () => {
    const copy = await duplicateTraining(event, { hasDays: (summaryOf(event)?.days ?? 0) > 0, targets: theirs(event) ? undefined : myGroups(unitScope) });
    // in a company with units its "Para quem" opens right away, to be changed
    navigate(`${basePath}/${copy}${registry?.units.some(unit => unit.isActive) ? '?para-quem=1' : ''}`);
  });

  /** The link to hand to the people who will take the training: they sign in and land on it. */
  const share = (event: SipatEvent) => run(event, async () => {
    const { link, copied } = await copyTrainingLink(event.id, basePath, operator);
    setNotice(copied ? `Link de "${event.title}" copiado. Quem abrir entra com o seu login e cai neste treinamento.` : `Link de "${event.title}": ${link}`);
  });

  /** The picture of the training's card: sent right from the card, and the card shows it at once. */
  const changeCover = (event: SipatEvent, image: File) => run(event, async () => {
    const courseId = summaryOf(event)?.courseId;
    if (!courseId) return;
    await setTrainingCover(courseId, image);
    setPlans(await listSipatPlans());
    setNotice(`Capa de "${event.title}" trocada.`);
  });

  /** Out for the participants: each day is delivered to who the training is for. */
  const publish = (event: SipatEvent) => {
    setPublishing(null);
    void run(event, async () => {
      await launchSipat(event.id);
      setEvents(known => (known ?? []).map(item => (item.id === event.id ? { ...item, status: 'Published' } : item)));
      setNotice(`"${event.title}" foi publicado.`);
    });
  };

  /** Ended: it leaves the participants, stays in the list as "Encerrado", and can be brought back. */
  const end = (event: SipatEvent) => {
    if (!window.confirm(`Encerrar "${event.title}"? Ele sai da área dos participantes. O que já foi feito continua no histórico, e dá para reativar depois.`)) return;
    void run(event, async () => {
      const ended = await cancelSipatEvent(event.id);
      setEvents(known => (known ?? []).map(item => (item.id === ended.id ? ended : item)));
      setNotice(`"${ended.title}" foi encerrado e saiu da área dos participantes. Dá para reativá-lo pelo menu do card.`);
    });
  };

  const remove = (event: SipatEvent) => {
    if (!window.confirm(`Excluir "${event.title}"? Os dias montados e a capa são apagados e, se ele já foi encerrado, também o progresso e os pontos de quem fez. Os certificados continuam com as pessoas. Isso não pode ser desfeito.`)) return;
    void run(event, async () => {
      await deleteSipat(event.id);
      setEvents(known => (known ?? []).filter(item => item.id !== event.id));
      setNotice(`"${event.title}" foi excluído.`);
    });
  };

  const total = inScope.length;
  const filtered = query.trim() !== '' || phase !== 'all' || audience.size > 0;
  const showAll = () => { setQuery(''); setPhase('all'); setAudience(new Map()); setPage(0); };
  // building one is another plan's: the button opens the board to be tried
  const create = !(held && unitScope.mine) && (closed
    ? <Button className="opacity-70" onClick={() => plan.explain('closed')} variant="outline"><Lock /> Novo treinamento</Button>
    : <Link className={buttonVariants()} to={`${basePath}/nova${held ? '?montar=1' : ''}`}><Plus /> Novo treinamento {held && <PlanTag compact plan="Prata" />}</Link>);
  return <Page>
    <PageHeader actions={create} description={held ? 'Os treinamentos que a SIPAT Online preparou para a sua empresa. Entre e veja a grade de cada um.' : unitScope.mine ? 'Os treinamentos da sua unidade, e os da empresa que chegam a ela.' : 'Os treinamentos da empresa, cada um com os seus dias.'} title="Conteúdos" />
    {!operator && <PlanStrip />}
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
    {!events && !error && <LoadingState>Carregando os treinamentos...</LoadingState>}
    {events && total === 0 && !held && <EmptyState action={closed ? <Button onClick={() => plan.explain('closed')} variant="outline"><Lock /> Criar o primeiro treinamento</Button> : <Link className={buttonVariants()} to={`${basePath}/nova`}>Criar o primeiro treinamento</Link>}
      description="Defina a data de início, quantos dias e o assunto de cada dia." title="Nenhum treinamento ainda." />}
    {events && total === 0 && held && unitScope.mine && <EmptyState description="Quando a empresa publicar um treinamento para a sua unidade, ele aparece aqui." title="Nenhum treinamento ainda." />}
    {events && total === 0 && held && !unitScope.mine && ready && <EmptyState
      action={ready.length === 0 && <a className={buttonVariants()} href={talkLink('Oi, gostaria de colocar no ar a SIPAT da minha empresa.', plan.companyName)} rel="noreferrer" target="_blank">Falar com a SIPAT Online</a>}
      description={ready.length > 0 ? 'Escolha um dos treinamentos prontos abaixo: os dias e os vídeos já vêm montados.' : 'A SIPAT Online monta os treinamentos da sua empresa. Assim que o primeiro ficar pronto, ele aparece aqui.'}
      title="Nenhum treinamento ainda." />}

    {total > 0 && <div className="flex flex-wrap items-center gap-2.5" role="search">
      <label className="relative flex min-w-0 flex-[1_1_16rem] items-center text-muted-foreground sm:max-w-md">
        <Search aria-hidden="true" className="pointer-events-none absolute left-3 size-4" />
        <Input aria-label="Buscar treinamento" className="pl-9" onChange={event => { setQuery(event.target.value); setPage(0); }} placeholder="Buscar por nome" type="search" value={query} />
      </label>
      <NativeSelect aria-label="Fase" className="w-auto max-sm:w-full" onChange={event => { setPhase(event.target.value as PhaseGroup | 'all'); setPage(0); }} value={phase}>
        <option value="all">Todas as fases</option>
        {phaseGroups.map(item => <option key={item.value} value={item.value}>{held && item.value === 'draft' ? preparing.text : item.text}</option>)}
      </NativeSelect>
      {registry && <AudienceFilter choice={audience} onChange={choice => { setAudience(choice); setPage(0); }} registry={registry} />}
      {filtered && <Button onClick={showAll} size="sm" variant="ghost">Ver todos</Button>}
      <span aria-live="polite" className="ml-auto text-sm tabular-nums text-muted-foreground">
        {filtered ? `${shown.length} de ${pluralize(total, 'treinamento', 'treinamentos')}` : pluralize(total, 'treinamento', 'treinamentos')}
      </span>
    </div>}
    {total > 0 && shown.length === 0 && <EmptyState action={<Button onClick={showAll} variant="outline">Ver todos os treinamentos</Button>} description="Tente outro nome, outra fase ou outro setor." title="Nenhum treinamento encontrado." />}

    {years.map(([year, items]) => <section aria-label={`Treinamentos de ${year}`} className="grid gap-3" key={year}>
      <h2 className="m-0 text-sm font-semibold tracking-wide text-muted-foreground">{year}</h2>
      <ul className={trainingGrid}>
        {items.map(event => {
          const summary = summaryOf(event);
          const current = phaseOf(event);
          const cancelled = event.status === 'Cancelled';
          // an <img> cannot send the header that says which company the operation is in (also in the company's own screens, in operator mode): it loads the photo from its own route
          const cover = summary?.courseId && summary.coverVersion != null
            ? `${operator || getCompanyAdministrationId() ? '/api/platform/catalog' : '/api/admin/training-editor'}/courses/${summary.courseId}/cover?v=${summary.coverVersion}`
            : null;
          return <li key={event.id}>
            <TrainingCard
              // always said, the whole company too: one born for everyone by mistake shows right on its card
              audience={!theirs(event) ? 'Da empresa' : summary && registry?.units.some(unit => unit.isActive) ? audienceLabel(summary.targets ?? [], registry) : null}
              busy={working === event.id}
              cover={cover}
              ended={cancelled}
              live={current === 'published' || current === 'running'}
              duplicateLabel={theirs(event) ? undefined : unitScope.units.length === 1 ? 'Fazer um igual para a minha unidade' : 'Fazer um igual para as minhas unidades'}
              onCover={theirs(event) && summary?.courseId ? image => void changeCover(event, image) : undefined}
              onDelete={theirs(event) ? () => remove(event) : undefined}
              onDuplicate={() => void duplicate(event)}
              onEdit={theirs(event) ? () => void edit(event) : undefined}
              onEnd={cancelled || !theirs(event) ? undefined : () => end(event)}
              onPublish={current === 'created' && theirs(event) ? () => setPublishing(event) : undefined}
              onReactivate={cancelled && theirs(event) ? () => void reactivate(event) : undefined}
              onShare={event.status === 'Published' ? () => void share(event) : undefined}
              onShut={() => plan.explain(closed ? 'closed' : 'ended')}
              shut={frozen(event)}
              openTo={`${basePath}/${event.id}`}
              period={periodLabel(event.startsAt, event.endsAt)}
              phase={held && phaseGroup(current) === 'draft' ? preparing : phaseLabel[current]}
              // the pencil opens the editor, to be tried; the others have nothing to show before the upgrade
              onLocked={held ? what => (what === 'edit' ? void edit(event) : plan.ask(what)) : undefined}
              stats={summary && summary.days > 0
                ? `${pluralize(summary.days, 'dia', 'dias')} · ${pluralize(summary.videos, 'vídeo', 'vídeos')}${summary.durationMilliseconds ? ` · ${runtime(summary.durationMilliseconds)}` : ''}`
                : 'Dias ainda não montados'}
              title={event.title}
            />
          </li>;
        })}
      </ul>
    </section>)}
    {shown.length > 0 && <Pagination label="Paginação dos treinamentos" onPage={setPage} onSize={setSize} page={currentPage} size={size} total={shown.length} />}

    {held && ready && ready.length > 0 && <ReadyShelf basePath={basePath} items={ready} />}
    {publishing && <PublishDialog onClose={() => setPublishing(null)} onPublish={() => publish(publishing)} opensByDay={summaryOf(publishing)?.opensByDay}
      sipatId={publishing.id} targets={summaryOf(publishing)?.targets} title={publishing.title} />}
  </Page>;
}
