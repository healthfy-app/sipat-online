import { useState } from 'react';
import OpenCompany from '@/companies/OpenCompany';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { SortHead, useSort, sorted, type SortValue } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { sayError } from '@/lib/errorMessage';
import { calendarDay, lastCalendarDay, whole } from '@/lib/format';
import { useLoaded } from '@/lib/useLoaded';
import LoadingState from '@/components/LoadingState';
import { getPartnerTrainings, type PartnerTrainingLine } from './api';
import { CompanyFilter, CompanyName } from './partnerLists';

type Column = 'title' | 'company' | 'period' | 'finished';

const values: Record<Column, (line: PartnerTrainingLine) => SortValue> = {
  title: line => line.title,
  company: line => line.companyName,
  period: line => Date.parse(line.startsAt),
  // nobody received it: there is no share to compare
  finished: line => (line.received === 0 ? null : line.finished / line.received),
};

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
  const { answer: trainings, down } = useLoaded(getPartnerTrainings, sayError);
  const [companyId, setCompanyId] = useState('');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  // it opens by the newest; another order is another list, read from its first page
  const order = useSort<Column>('period', 'descending', key => (key === 'title' || key === 'company' ? 'ascending' : 'descending'));
  const sort = { ...order, by: (key: Column) => { order.by(key); setPage(0); } };
  const lines = trainings ?? [];
  const companies = [...new Map(lines.map(line => [line.companyId, { id: line.companyId, name: line.companyName }])).values()]
    .sort((a, b) => a.name.localeCompare(b.name, 'pt-BR'));
  const shown = sorted(companyId ? lines.filter(line => line.companyId === companyId) : lines, values[order.key], order.direction);

  return (
    <Page>
      <PageHeader description="Os treinamentos publicados nas suas empresas e quantas pessoas já concluíram cada um." eyebrow="Acompanhamento" title="Conteúdos" />
      {!trainings && !down && <LoadingState>Carregando os treinamentos...</LoadingState>}
      {down && <EmptyState description={down} title="Não foi possível carregar os treinamentos" />}
      {trainings && (lines.length === 0
        ? <EmptyState description="Quando uma das suas empresas publicar um treinamento, ele aparece aqui com o andamento das pessoas." title="Nenhum treinamento publicado" />
        : <>
          <div className="flex flex-wrap items-end gap-3">
            <CompanyFilter companies={companies} id="trainings-company" onChange={value => { setCompanyId(value); setPage(0); }} value={companyId} />
          </div>
          <div><Table panel aria-label="Treinamentos das suas empresas">
            <TableHeader><TableRow>
              <SortHead column="title" sort={sort}>Treinamento</SortHead>
              <SortHead className="max-md:hidden" column="company" sort={sort}>Empresa</SortHead>
              <SortHead className="max-lg:hidden" column="period" sort={sort}>Período</SortHead>
              <SortHead column="finished" sort={sort}>Concluíram</SortHead>
              <TableHead scope="col"><span className="sr-only">Abrir</span></TableHead>
            </TableRow></TableHeader>
            <TableBody>{shown.slice(page * size, (page + 1) * size).map(line => <TableRow key={line.trainingId}>
              <TableCell><strong className="font-medium wrap-anywhere" data-no-translate>{line.title}</strong>
                <span className="mt-0.5 block text-xs text-muted-foreground md:hidden" data-no-translate>{line.companyName}</span></TableCell>
              <TableCell className="max-md:hidden"><CompanyName logo={line.logoReference} name={line.companyName} /></TableCell>
              <TableCell className="whitespace-nowrap text-muted-foreground tabular-nums max-lg:hidden">{`${calendarDay(line.startsAt)} a ${lastCalendarDay(line.endsAt)}`}</TableCell>
              <TableCell><Progress line={line} /></TableCell>
              <TableCell className="text-right"><OpenCompany companyId={line.companyId} label={`Abrir ${line.title} na ${line.companyName}`} page={`treinamentos/${line.trainingId}`} /></TableCell>
            </TableRow>)}</TableBody>
          </Table></div>
          <Pagination label="Paginação dos treinamentos" onPage={setPage} onSize={setSize} page={page} size={size} total={shown.length} />
        </>)}
    </Page>
  );
}
