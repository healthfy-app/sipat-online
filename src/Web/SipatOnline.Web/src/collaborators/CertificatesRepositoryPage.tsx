import { Download, Search } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { downloadCertificatesZip, listCertificatePeople, type CertificatePeople, type CertificatePeopleColumn, type PersonCertificate } from '@/api';
import { useSort } from '@/components/ui/sort';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { pluralize } from '@/courseEditor/courseFormat';
import LoadingState from '@/components/LoadingState';
import { DrillPanel } from '@/drill/DrillPanel';
import { useDrill } from '@/drill/useDrill';
import { saveFile } from '@/lib/saveFile';
import { cn } from '@/lib/utils';
import { TrainingSelect } from '@/trainings/TrainingSelect';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { getErrorMessage } from '@/lib/errorMessage';
import { CertificatePeopleTable } from './CertificatePeopleTable';
import { personKind, personStep } from './person/personStep';
import { personView } from './person/personView';
import { useDebounced } from '@/lib/useDebounced';

/**
 * Every certificate the people in reach were given (the administrator: the whole company; the coordinator: only the
 * units they coordinate, the server decides), one line per person. The server searches, counts and sends 50 people at a
 * time; a person's list comes only when their line is opened. So a company of thousands stays light.
 */
export default function CertificatesRepositoryPage() {
  const { place, mine } = useUnitScope();
  const [search, setSearch] = useState('');
  const settled = useDebounced(search.trim(), 300);
  const [training, setTraining] = useState<string | null>(null);
  const [page, setPage] = useState<CertificatePeople | null>(null);
  const [trainings, setTrainings] = useState<{ id: string; title: string }[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState('');
  const [open, setOpen] = useState<ReadonlySet<string>>(new Set());
  const [zipping, setZipping] = useState(false);
  const cache = useRef(new Map<string, PersonCertificate[]>());
  const drill = useDrill();
  // by name unless a title asks the server for another order of the whole list
  const sort = useSort<CertificatePeopleColumn>('name', 'ascending', key => (key === 'count' || key === 'latest' ? 'descending' : 'ascending'));
  const descending = sort.direction === 'descending';

  // the filters a page belongs to: a "Mostrar mais" that arrives after they changed is dropped
  const filters = useRef('');

  useEffect(() => {
    const controller = new AbortController();
    filters.current = `${place}|${training}|${settled}|${sort.key}|${descending}`;
    setLoading(true);
    setError('');
    setOpen(new Set());
    cache.current = new Map();
    listCertificatePeople(place, { training, search: settled, sort: sort.key, descending }, controller.signal).then(
      found => {
        setPage(found);
        // the first page carries the trainings of the place, whatever the search and the training chosen
        setTrainings(found.trainings ?? []);
        setLoading(false);
      },
      failure => { if (!controller.signal.aborted) { setError(getErrorMessage(failure)); setLoading(false); } });
    return () => controller.abort();
  }, [place, training, settled, sort.key, descending]);

  function loadMore() {
    if (!page) return;
    const asked = filters.current;
    setLoadingMore(true);
    listCertificatePeople(place, { training, search: settled, skip: page.people.length, sort: sort.key, descending }).then(
      next => {
        if (asked === filters.current) setPage(previous => previous && { ...previous, people: [...previous.people, ...next.people], more: next.more });
      },
      failure => setError(getErrorMessage(failure)))
      .finally(() => setLoadingMore(false));
  }

  async function downloadAll() {
    setZipping(true); setError('');
    try { saveFile(await downloadCertificatesZip(place, { training, search: settled }), 'certificados.zip'); }
    catch (failure) { setError(getErrorMessage(failure)); }
    finally { setZipping(false); }
  }

  const toggle = (id: string) => setOpen(previous => {
    const next = new Set(previous);
    if (!next.delete(id)) next.add(id);
    return next;
  });

  const nothingAtAll = page && page.total === 0 && !settled && !training;
  const known = (id: string) => {
    const person = page?.people.find(item => item.participantId === id);
    return person && { displayName: person.participantName, loginIdentifier: person.login };
  };

  return <Page>
    <PageHeader
      description={mine ? 'Os certificados de quem é da sua unidade, para consultar e baixar quando precisar.' : 'Todos os certificados emitidos para os colaboradores, para consultar e baixar quando precisar.'}
      eyebrow={mine ? 'Gestão da unidade' : 'Gestão da empresa'}
      title="Certificados" />
    {error && <p className="m-0 rounded-md bg-destructive/10 px-3 py-2 text-sm text-destructive" role="alert">{error}</p>}
    {nothingAtAll
      ? <EmptyState description="Assim que alguém concluir um treinamento e emitir o certificado, ele aparece aqui." title="Nenhum certificado emitido ainda" />
      : <>
        <div className="flex flex-wrap items-end gap-x-4 gap-y-3">
          <TrainingSelect onChange={setTraining} trainings={trainings} value={training} />
          <label className="relative min-w-0 flex-1 basis-64">
            <span className="sr-only">Buscar pessoa</span>
            <Search aria-hidden="true" className="pointer-events-none absolute left-2.5 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
            <Input className="pl-8" onChange={event => setSearch(event.target.value)} placeholder="Nome, login, matrícula, unidade ou setor" type="search" value={search} />
          </label>
        </div>
        {!page && loading && <LoadingState>Carregando certificados...</LoadingState>}
        {page && <>
          <div className="flex flex-wrap items-center justify-between gap-3">
            <p aria-live="polite" className={cn('m-0 text-sm text-muted-foreground', loading && 'opacity-60')}>
              {pluralize(page.total, 'pessoa', 'pessoas')} · {pluralize(page.certificates, 'certificado', 'certificados')}
            </p>
            {page.certificates > 0 && <Button disabled={zipping || loading} onClick={() => void downloadAll()} size="sm" variant="outline">
              <Download aria-hidden="true" />{zipping ? 'Preparando o arquivo...' : page.certificates === 1 ? 'Baixar' : `Baixar todos (${page.certificates})`}
            </Button>}
          </div>
          {page.total === 0
            ? <EmptyState description="Tente outro nome ou outro treinamento." title="Ninguém encontrado" />
            : <CertificatePeopleTable cache={cache.current} loading={loading} onPerson={id => drill.open(personStep(id))} onToggle={toggle} open={open} page={page} sort={sort} training={training} />}
          {page.more && <Button className="justify-self-center" disabled={loadingMore} onClick={loadMore} variant="outline">
            {loadingMore ? 'Carregando...' : `Mostrar mais (${page.total - page.people.length} ${page.total - page.people.length === 1 ? 'pessoa' : 'pessoas'})`}
          </Button>}
        </>}
      </>}
    <DrillPanel drill={drill} views={{ [personKind]: id => personView(id, { known: known(id), trainingId: training }) }} />
  </Page>;
}
