import { Award, ChevronDown, Download, ExternalLink, Search } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import {
  certificatePdfUrl, downloadCertificatesZip, listCertificatePeople, listPersonCertificates, type CertificatePeople, type CertificatePerson, type PersonCertificate,
} from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button, buttonVariants } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { pluralize } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { brasiliaDay } from '@/lib/format';
import { saveFile } from '@/lib/saveFile';
import { cn } from '@/lib/utils';
import { TrainingSelect } from '@/trainings/TrainingSelect';
import { useUnitScope } from '@/trainings/unitScope';
import { getErrorMessage } from '@/lib/errorMessage';

// the date printed on the certificate: the day in Brasília
const issuedOn = brasiliaDay;
const small = cn(buttonVariants({ variant: 'outline', size: 'sm' }), 'no-underline');

/** The search is sent once the typing stops. */
function useSettled(value: string, delay = 300) {
  const [settled, setSettled] = useState(value);
  useEffect(() => {
    const timer = window.setTimeout(() => setSettled(value.trim()), delay);
    return () => window.clearTimeout(timer);
  }, [value, delay]);
  return settled;
}

/** Ver (the browser's viewer, in a new tab) and Baixar of one certificate. */
function Actions({ certificate, name }: { certificate: PersonCertificate; name: string }) {
  return <span className="inline-flex gap-1.5">
    <a aria-label={`Ver o certificado de ${certificate.eventTitle} de ${name}`} className={small}
      href={certificatePdfUrl(certificate.id, true)} rel="noopener noreferrer" target="_blank"><ExternalLink aria-hidden="true" />Ver</a>
    <a aria-label={`Baixar o certificado de ${certificate.eventTitle} de ${name}`} className={small}
      href={certificatePdfUrl(certificate.id)}><Download aria-hidden="true" />Baixar</a>
  </span>;
}

function Training({ certificate }: { certificate: PersonCertificate }) {
  return <span className="flex min-w-0 items-center gap-2"><Award aria-hidden="true" className="size-4 shrink-0 text-primary" />
    <span className="truncate" data-no-translate>{certificate.eventTitle}</span>
    {certificate.isDemonstration && <Badge variant="neutral">Demonstrativo</Badge>}</span>;
}

/** The certificates of one person, fetched when the line is opened (and kept while the filters stay). */
function PersonList({ person, training, cache }: {
  person: CertificatePerson; training: string | null; cache: Map<string, PersonCertificate[]>;
}) {
  const [list, setList] = useState(() => cache.get(person.participantId) ?? null);
  const [error, setError] = useState('');
  useEffect(() => {
    if (list) return;
    let current = true;
    listPersonCertificates(person.participantId, training).then(
      found => { cache.set(person.participantId, found); if (current) setList(found); },
      failure => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [cache, list, person.participantId, training]);
  if (error) return <p className="m-0 px-2 py-1.5 text-sm text-destructive" role="alert">{error}</p>;
  if (!list) return <p className="m-0 px-2 py-1.5 text-sm text-muted-foreground">Carregando certificados...</p>;
  return <ul aria-label={`Certificados de ${person.participantName}`} className="m-0 grid list-none gap-1 rounded-md border border-border bg-card p-1.5">
    {list.map(certificate => <li className="flex flex-wrap items-center gap-x-4 gap-y-1.5 rounded px-2 py-1.5 hover:bg-muted/60" key={certificate.id}>
      <span className="min-w-0 flex-1"><Training certificate={certificate} /></span>
      <span className="text-xs tabular-nums text-muted-foreground">Emitido em {issuedOn(certificate.issuedAt)}</span>
      <Actions certificate={certificate} name={person.participantName} />
    </li>)}
  </ul>;
}

/**
 * Every certificate the people in reach were given (the administrator: the whole company; the coordinator: only the
 * units they coordinate, the server decides), one line per person. The server searches, counts and sends 50 people at a
 * time; a person's list comes only when their line is opened. So a company of thousands stays light.
 */
export default function CertificatesRepositoryPage() {
  const { place, mine } = useUnitScope();
  const [search, setSearch] = useState('');
  const settled = useSettled(search);
  const [training, setTraining] = useState<string | null>(null);
  const [page, setPage] = useState<CertificatePeople | null>(null);
  const [trainings, setTrainings] = useState<{ id: string; title: string }[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState('');
  const [open, setOpen] = useState<ReadonlySet<string>>(new Set());
  const [zipping, setZipping] = useState(false);
  const cache = useRef(new Map<string, PersonCertificate[]>());

  // the filters a page belongs to: a "Mostrar mais" that arrives after they changed is dropped
  const filters = useRef('');

  useEffect(() => {
    const controller = new AbortController();
    filters.current = `${place}|${training}|${settled}`;
    setLoading(true);
    setError('');
    setOpen(new Set());
    cache.current = new Map();
    listCertificatePeople(place, { training, search: settled }, controller.signal).then(
      found => {
        setPage(found);
        // the first page carries the trainings of the place, whatever the search and the training chosen
        setTrainings(found.trainings ?? []);
        setLoading(false);
      },
      failure => { if (!controller.signal.aborted) { setError(getErrorMessage(failure)); setLoading(false); } });
    return () => controller.abort();
  }, [place, training, settled]);

  function loadMore() {
    if (!page) return;
    const asked = filters.current;
    setLoadingMore(true);
    listCertificatePeople(place, { training, search: settled, skip: page.people.length }).then(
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
            : <div className={cn('overflow-x-auto rounded-lg bg-card shadow-card transition-opacity', loading && 'opacity-60')}>
              <Table aria-busy={loading} aria-label="Certificados por colaborador" className="min-w-[44rem]">
                <TableHeader><TableRow>
                  <TableHead>Colaborador</TableHead><TableHead>Unidade e setor</TableHead><TableHead>Certificados</TableHead>
                  <TableHead>Último emitido</TableHead><TableHead className="text-right"><span className="sr-only">Ações</span></TableHead>
                </TableRow></TableHeader>
                <TableBody>
                  {page.people.map(person => {
                    const many = person.count > 1;
                    const expanded = many && open.has(person.participantId);
                    return [
                      <TableRow className={cn(expanded && 'border-b-0 bg-accent/40')} key={person.participantId}>
                        <TableCell>
                          <span className="grid min-w-0">
                            <span className="flex items-center gap-2 font-semibold"><span data-no-translate>{person.participantName}</span>{!person.isActive && <Badge variant="neutral">Inativo</Badge>}</span>
                            <span className="text-xs text-muted-foreground">{person.registrationNumber ? `Matrícula ${person.registrationNumber}` : person.login}</span>
                          </span>
                        </TableCell>
                        <TableCell className="text-muted-foreground" data-no-translate>{[person.unitName, person.sectorName].filter(Boolean).join(' · ') || '—'}</TableCell>
                        <TableCell>{many
                          ? <span className="font-semibold tabular-nums">{pluralize(person.count, 'certificado', 'certificados')}</span>
                          : <Training certificate={person.latest} />}</TableCell>
                        <TableCell className="tabular-nums">{issuedOn(person.latest.issuedAt)}</TableCell>
                        <TableCell className="text-right">{many
                          ? <Button aria-expanded={expanded} onClick={() => toggle(person.participantId)} size="sm" variant="outline">
                            {expanded ? 'Fechar' : 'Ver todos'}<ChevronDown aria-hidden="true" className={cn('transition-transform', expanded && 'rotate-180')} />
                          </Button>
                          : <Actions certificate={person.latest} name={person.participantName} />}</TableCell>
                      </TableRow>,
                      expanded && <TableRow className="bg-accent/40 hover:bg-accent/40" key={`${person.participantId}-list`}>
                        <TableCell className="pt-0" colSpan={5}><PersonList cache={cache.current} person={person} training={training} /></TableCell>
                      </TableRow>,
                    ];
                  })}
                </TableBody>
              </Table>
            </div>}
          {page.more && <Button className="justify-self-center" disabled={loadingMore} onClick={loadMore} variant="outline">
            {loadingMore ? 'Carregando...' : `Mostrar mais (${page.total - page.people.length} ${page.total - page.people.length === 1 ? 'pessoa' : 'pessoas'})`}
          </Button>}
        </>}
      </>}
  </Page>;
}
