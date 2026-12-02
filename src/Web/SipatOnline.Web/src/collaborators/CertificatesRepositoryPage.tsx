import { Award, Download, ExternalLink, Search } from 'lucide-react';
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

/** How many lines are drawn at a time: a company of thousands stays light. */
const pageSize = 50;

const normalize = (value: string) => value.trim().normalize('NFD').replace(/[̀-ͯ]/g, '').toLocaleLowerCase('pt-BR');
// the date printed on the certificate
const issuedOn = (value: string) => new Date(value).toLocaleDateString('pt-BR', { timeZone: 'UTC' });

/**
 * Every certificate the people in reach were given (the administrator: the whole company; the coordinator: only the
 * units he coordinates, the server decides), to find one again and open or download it. One request, filtered here.
 */
export default function CertificatesRepositoryPage() {
  const { place, mine } = useUnitScope();
  const [certificates, setCertificates] = useState<CompanyCertificate[] | null>(null);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [shown, setShown] = useState(pageSize);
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
  const found = useMemo(() => filterByTraining(rows, training.selectedId).filter(item => !query
    || [item.participantName, item.login, item.registrationNumber ?? '', item.unitName ?? '', item.sectorName ?? '']
      .some(text => normalize(text).includes(query))), [rows, training.selectedId, query]);
  useEffect(() => setShown(pageSize), [query, training.selectedId, place]);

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
          <span className="sr-only">Buscar certificado</span>
          <Search aria-hidden="true" className="pointer-events-none absolute left-2.5 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input className="pl-8" onChange={event => setSearch(event.target.value)} placeholder="Nome, login, matrícula, unidade ou setor" type="search" value={search} />
        </label>
      </div>
      <p className="m-0 text-sm text-muted-foreground">{pluralize(found.length, 'certificado', 'certificados')}</p>
      {found.length === 0
        ? <EmptyState description="Tente outro nome ou outro treinamento." title="Nenhum certificado encontrado" />
        : <div className="overflow-x-auto rounded-lg bg-card shadow-card">
          <Table aria-label="Certificados emitidos" className="min-w-[44rem]">
            <TableHeader><TableRow>
              <TableHead>Colaborador</TableHead><TableHead>Unidade e setor</TableHead><TableHead>Treinamento</TableHead>
              <TableHead>Emitido em</TableHead><TableHead className="text-right">Certificado</TableHead>
            </TableRow></TableHeader>
            <TableBody>
              {found.slice(0, shown).map(item => <TableRow key={item.id}>
                <TableCell>
                  <span className="grid min-w-0">
                    <span className="flex items-center gap-2 font-semibold">{item.participantName}{!item.isActive && <Badge variant="neutral">Inativo</Badge>}</span>
                    <span className="text-xs text-muted-foreground">{item.registrationNumber ? `Matrícula ${item.registrationNumber}` : item.login}</span>
                  </span>
                </TableCell>
                <TableCell className="text-muted-foreground">{[item.unitName, item.sectorName].filter(Boolean).join(' · ') || '—'}</TableCell>
                <TableCell>
                  <span className="flex items-center gap-2"><Award aria-hidden="true" className="size-4 shrink-0 text-primary" />{item.eventTitle}
                    {item.isDemonstration && <Badge variant="neutral">Demonstrativo</Badge>}</span>
                </TableCell>
                <TableCell className="tabular-nums">{issuedOn(item.issuedAt)}</TableCell>
                <TableCell className="text-right">
                  <span className="inline-flex gap-1.5">
                    <a aria-label={`Ver o certificado de ${item.participantName}`} className={cn(buttonVariants({ variant: 'outline', size: 'sm' }), 'no-underline')}
                      href={certificatePdfUrl(item.id, true)} rel="noopener noreferrer" target="_blank"><ExternalLink aria-hidden="true" />Ver</a>
                    <a aria-label={`Baixar o certificado de ${item.participantName}`} className={cn(buttonVariants({ variant: 'outline', size: 'sm' }), 'no-underline')}
                      href={certificatePdfUrl(item.id)}><Download aria-hidden="true" />Baixar</a>
                  </span>
                </TableCell>
              </TableRow>)}
            </TableBody>
          </Table>
        </div>}
      {found.length > shown && <Button className="justify-self-center" onClick={() => setShown(count => count + pageSize)} variant="outline">
        Mostrar mais ({found.length - shown} restantes)
      </Button>}
    </>}
  </Page>;
}
