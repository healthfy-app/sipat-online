import { Award, ChevronDown, Download, ExternalLink, Search } from 'lucide-react';
import { useDeferredValue, useEffect, useMemo, useState } from 'react';
import { certificatePdfUrl, listCompanyCertificates, type CompanyCertificate } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button, buttonVariants } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { getErrorMessage, pluralize } from '@/courseEditor/courseFormat';
import LoadingState from '@/LoadingState';
import { cn } from '@/lib/utils';
import { TrainingSelect } from '@/trainings/TrainingSelect';
import { useUnitScope } from '@/trainings/unitScope';
import { filterByTraining, useTrainingFilter } from '@/trainings/useTrainingFilter';

/** How many people are drawn at a time: a company of thousands stays light. */
const pageSize = 50;

const normalize = (value: string) => value.trim().normalize('NFD').replace(/[̀-ͯ]/g, '').toLocaleLowerCase('pt-BR');
// the date printed on the certificate
const issuedOn = (value: string) => new Date(value).toLocaleDateString('pt-BR', { timeZone: 'UTC' });

/** One person and their certificates, the newest first. */
interface Person {
  id: string;
  name: string;
  detail: string;
  place: string;
  isActive: boolean;
  certificates: CompanyCertificate[];
}

function byPerson(certificates: readonly CompanyCertificate[]): Person[] {
  const people = new Map<string, Person>();
  for (const item of certificates) {
    const person = people.get(item.participantId);
    if (person) { person.certificates.push(item); continue; }
    people.set(item.participantId, {
      id: item.participantId, name: item.participantName, isActive: item.isActive, certificates: [item],
      detail: item.registrationNumber ? `Matrícula ${item.registrationNumber}` : item.login,
      place: [item.unitName, item.sectorName].filter(Boolean).join(' · '),
    });
  }
  return [...people.values()].sort((a, b) => a.name.localeCompare(b.name, 'pt-BR'));
}

const small = cn(buttonVariants({ variant: 'outline', size: 'sm' }), 'no-underline');

/** Ver (the browser's viewer, in a new tab) and Baixar of one certificate. */
function Actions({ certificate, name }: { certificate: CompanyCertificate; name: string }) {
  return <span className="inline-flex gap-1.5">
    <a aria-label={`Ver o certificado de ${certificate.eventTitle} de ${name}`} className={small}
      href={certificatePdfUrl(certificate.id, true)} rel="noopener noreferrer" target="_blank"><ExternalLink aria-hidden="true" />Ver</a>
    <a aria-label={`Baixar o certificado de ${certificate.eventTitle} de ${name}`} className={small}
      href={certificatePdfUrl(certificate.id)}><Download aria-hidden="true" />Baixar</a>
  </span>;
}

function Training({ certificate }: { certificate: CompanyCertificate }) {
  return <span className="flex min-w-0 items-center gap-2"><Award aria-hidden="true" className="size-4 shrink-0 text-primary" />
    <span className="truncate">{certificate.eventTitle}</span>
    {certificate.isDemonstration && <Badge variant="neutral">Demonstrativo</Badge>}</span>;
}

/**
 * Every certificate the people in reach were given (the administrator: the whole company; the coordinator: only the
 * units they coordinate, the server decides), one line per person: who has one opens it right there, who has many opens
 * the list of them. One request, filtered here.
 */
export default function CertificatesRepositoryPage() {
  const { place, mine } = useUnitScope();
  const [certificates, setCertificates] = useState<CompanyCertificate[] | null>(null);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [shown, setShown] = useState(pageSize);
  const [open, setOpen] = useState<ReadonlySet<string>>(new Set());
  const query = normalize(useDeferredValue(search));

  useEffect(() => {
    let current = true;
    setCertificates(null);
    setError('');
    (place ? listCompanyCertificates(place) : listCompanyCertificates()).then(
      list => { if (current) setCertificates([...list].sort((a, b) => b.issuedAt.localeCompare(a.issuedAt))); },
      failure => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [place]);

  const rows = useMemo(() => (certificates ?? []).map(item => ({ ...item, sipatTitle: item.eventTitle })), [certificates]);
  const training = useTrainingFilter(rows, { startOnAll: true });
  const people = useMemo(() => byPerson(filterByTraining(rows, training.selectedId)).filter(person => !query
    || [person.name, person.detail, person.place, person.certificates[0].login].some(text => normalize(text).includes(query))),
  [rows, training.selectedId, query]);
  const total = useMemo(() => people.reduce((sum, person) => sum + person.certificates.length, 0), [people]);
  useEffect(() => setShown(pageSize), [query, training.selectedId, place]);

  const toggle = (id: string) => setOpen(previous => {
    const next = new Set(previous);
    if (!next.delete(id)) next.add(id);
    return next;
  });

  return <Page>
    <PageHeader
      description={mine ? 'Os certificados de quem é da sua unidade, para consultar e baixar quando precisar.' : 'Todos os certificados emitidos para os colaboradores, para consultar e baixar quando precisar.'}
      eyebrow={mine ? 'Gestão da unidade' : 'Gestão da empresa'}
      title="Certificados" />
    {error && <p className="m-0 rounded-md bg-destructive/10 px-3 py-2 text-sm text-destructive" role="alert">{error}</p>}
    {!certificates && !error && <LoadingState>Carregando certificados...</LoadingState>}
    {certificates && certificates.length === 0 && <EmptyState
      description="Assim que alguém concluir um treinamento e emitir o certificado, ele aparece aqui."
      title="Nenhum certificado emitido ainda" />}
    {certificates && certificates.length > 0 && <>
      <div className="flex flex-wrap items-end gap-x-4 gap-y-3">
        <TrainingSelect onChange={training.setSelectedId} trainings={training.trainings} value={training.selectedId} />
        <label className="relative min-w-0 flex-1 basis-64">
          <span className="sr-only">Buscar pessoa</span>
          <Search aria-hidden="true" className="pointer-events-none absolute left-2.5 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input className="pl-8" onChange={event => setSearch(event.target.value)} placeholder="Nome, login, matrícula, unidade ou setor" type="search" value={search} />
        </label>
      </div>
      <p className="m-0 text-sm text-muted-foreground">
        {pluralize(people.length, 'pessoa', 'pessoas')} · {pluralize(total, 'certificado', 'certificados')}
      </p>
      {people.length === 0
        ? <EmptyState description="Tente outro nome ou outro treinamento." title="Ninguém encontrado" />
        : <div className="overflow-x-auto rounded-lg bg-card shadow-card">
          <Table aria-label="Certificados por colaborador" className="min-w-[44rem]">
            <TableHeader><TableRow>
              <TableHead>Colaborador</TableHead><TableHead>Unidade e setor</TableHead><TableHead>Certificados</TableHead>
              <TableHead>Último emitido</TableHead><TableHead className="text-right"><span className="sr-only">Ações</span></TableHead>
            </TableRow></TableHeader>
            <TableBody>
              {people.slice(0, shown).map(person => {
                const [latest] = person.certificates;
                const many = person.certificates.length > 1;
                const expanded = many && open.has(person.id);
                return [
                  <TableRow className={cn(expanded && 'border-b-0 bg-accent/40')} key={person.id}>
                    <TableCell>
                      <span className="grid min-w-0">
                        <span className="flex items-center gap-2 font-semibold">{person.name}{!person.isActive && <Badge variant="neutral">Inativo</Badge>}</span>
                        <span className="text-xs text-muted-foreground">{person.detail}</span>
                      </span>
                    </TableCell>
                    <TableCell className="text-muted-foreground">{person.place || '—'}</TableCell>
                    <TableCell>{many
                      ? <span className="font-semibold tabular-nums">{pluralize(person.certificates.length, 'certificado', 'certificados')}</span>
                      : <Training certificate={latest} />}</TableCell>
                    <TableCell className="tabular-nums">{issuedOn(latest.issuedAt)}</TableCell>
                    <TableCell className="text-right">{many
                      ? <Button aria-expanded={expanded} onClick={() => toggle(person.id)} size="sm" variant="outline">
                        {expanded ? 'Fechar' : 'Ver todos'}<ChevronDown aria-hidden="true" className={cn('transition-transform', expanded && 'rotate-180')} />
                      </Button>
                      : <Actions certificate={latest} name={person.name} />}</TableCell>
                  </TableRow>,
                  expanded && <TableRow className="bg-accent/40 hover:bg-accent/40" key={`${person.id}-list`}>
                    <TableCell className="pt-0" colSpan={5}>
                      <ul aria-label={`Certificados de ${person.name}`} className="m-0 grid list-none gap-1 rounded-md border border-border bg-card p-1.5">
                        {person.certificates.map(certificate => <li className="flex flex-wrap items-center gap-x-4 gap-y-1.5 rounded px-2 py-1.5 hover:bg-muted/60" key={certificate.id}>
                          <span className="min-w-0 flex-1"><Training certificate={certificate} /></span>
                          <span className="text-xs tabular-nums text-muted-foreground">Emitido em {issuedOn(certificate.issuedAt)}</span>
                          <Actions certificate={certificate} name={person.name} />
                        </li>)}
                      </ul>
                    </TableCell>
                  </TableRow>,
                ];
              })}
            </TableBody>
          </Table>
        </div>}
      {people.length > shown && <Button className="justify-self-center" onClick={() => setShown(count => count + pageSize)} variant="outline">
        Mostrar mais ({people.length - shown} {people.length - shown === 1 ? 'pessoa' : 'pessoas'})
      </Button>}
    </>}
  </Page>;
}
