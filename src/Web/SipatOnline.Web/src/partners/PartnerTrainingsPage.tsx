import { useState } from 'react';
import OpenCompany from '@/companies/OpenCompany';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import LoadingState from '@/LoadingState';
import { getPartnerTrainings, type PartnerTrainingLine } from './api';
import { CompanyFilter, CompanyName, useLoaded } from './partnerLists';

const day = (iso: string) => new Date(iso).toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric' });
const whole = (value: number) => value.toLocaleString('pt-BR');

/** How far the people went: who finished of who received it, in a bar. */
function Progress({ line }: { line: PartnerTrainingLine }) {
  const share = line.received === 0 ? 0 : Math.round(line.finished * 100 / line.received);
  return <span className="grid min-w-36 gap-1.5 max-md:min-w-20">
    <span className="flex items-baseline justify-between gap-2 text-sm tabular-nums">
      <span><strong className="font-semibold">{whole(line.finished)}</strong> <span className="text-muted-foreground">de {whole(line.received)}</span></span>
      <span className="text-xs text-muted-foreground">{share}%</span>
    </span>
    <span aria-hidden="true" className="h-1.5 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${share}%` }} /></span>
  </span>;
}

/**
 * The trainings of every company of the partner in one list, the newest first, with how far their people went (who has
 * the certificate of who received it). A training opens inside its company, where it is built.
 */
export default function PartnerTrainingsPage() {
  const loaded = useLoaded(getPartnerTrainings, 'trainings');
  const [companyId, setCompanyId] = useState('');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const lines = loaded.state === 'done' ? loaded.value : [];
  const companies = [...new Map(lines.map(line => [line.companyId, { id: line.companyId, name: line.companyName }])).values()]
    .sort((a, b) => a.name.localeCompare(b.name, 'pt-BR'));
  const shown = companyId ? lines.filter(line => line.companyId === companyId) : lines;

  return (
    <Page>
      <PageHeader description="Os treinamentos publicados nas suas empresas e quantas pessoas já concluíram cada um." eyebrow="Acompanhamento" title="Conteúdos" />
      {loaded.state === 'loading' && <LoadingState>Carregando os treinamentos...</LoadingState>}
      {loaded.state === 'failed' && <EmptyState description={loaded.error} title="Não foi possível carregar os treinamentos" />}
      {loaded.state === 'done' && (lines.length === 0
        ? <EmptyState description="Quando uma das suas empresas publicar um treinamento, ele aparece aqui com o andamento das pessoas." title="Nenhum treinamento publicado" />
        : <>
          <div className="flex flex-wrap items-end gap-3">
            <CompanyFilter companies={companies} id="trainings-company" onChange={value => { setCompanyId(value); setPage(0); }} value={companyId} />
          </div>
          <div className="ops-table"><Table aria-label="Treinamentos das suas empresas">
            <TableHeader><TableRow>
              <TableHead scope="col">Treinamento</TableHead>
              <TableHead className="max-md:hidden" scope="col">Empresa</TableHead>
              <TableHead className="max-lg:hidden" scope="col">Período</TableHead>
              <TableHead scope="col">Concluíram</TableHead>
              <TableHead scope="col"><span className="sr-only">Abrir</span></TableHead>
            </TableRow></TableHeader>
            <TableBody>{shown.slice(page * size, (page + 1) * size).map(line => <TableRow key={line.trainingId}>
              <TableCell><strong className="font-medium wrap-anywhere">{line.title}</strong>
                <span className="mt-0.5 block text-xs text-muted-foreground md:hidden">{line.companyName}</span></TableCell>
              <TableCell className="max-md:hidden"><CompanyName logo={line.logoReference} name={line.companyName} /></TableCell>
              <TableCell className="whitespace-nowrap text-muted-foreground tabular-nums max-lg:hidden">{day(line.startsAt)} a {day(line.endsAt)}</TableCell>
              <TableCell><Progress line={line} /></TableCell>
              <TableCell className="text-right"><OpenCompany companyId={line.companyId} label={`Abrir ${line.title} na ${line.companyName}`} page={`treinamentos/${line.trainingId}`} /></TableCell>
            </TableRow>)}</TableBody>
          </Table></div>
          <Pagination label="Paginação dos treinamentos" onPage={setPage} onSize={setSize} page={page} size={size} total={shown.length} />
        </>)}
    </Page>
  );
}
