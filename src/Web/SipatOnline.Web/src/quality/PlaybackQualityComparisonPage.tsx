import { useEffect, useMemo, useState } from 'react';
import { getPlaybackQualityComparison, type PlaybackQualityComparison } from '@/api';
import { EmptyState, Page, PageHeader, PageContent } from '@/components/ui/page';
import { useSort } from '@/components/ui/sort';
import LoadingState from '@/components/LoadingState';
import CompanyComparisonTable, { sortCompanies, type SortKey } from './CompanyComparisonTable';
import { getErrorMessage } from '@/lib/errorMessage';

const inputClass = 'h-9 rounded-md border border-input bg-card px-3 text-sm text-foreground';

const dayInMilliseconds = 86_400_000;

/** Same limits as the API (from <= to, at most 366 days counting both ends), so a bad period never reaches the server. */
function periodProblem(from: string, to: string): string {
  const start = Date.parse(from);
  const end = Date.parse(to);
  if (Number.isNaN(start) || Number.isNaN(end)) return '';
  if (start > end) return 'A data inicial deve ser anterior à final.';
  if ((end - start) / dayInMilliseconds + 1 > 366) return 'Escolha um período de até um ano.';
  return '';
}

function ErrorMessage({ children }: { children: string }) {
  return <p className="m-0 rounded-md border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-foreground" role="alert">{children}</p>;
}

function PeriodFilter({ from, to, onChange }: { from: string; to: string; onChange: (period: { from: string; to: string }) => void }) {
  return <>
    <label className="flex items-center gap-2 text-sm text-muted-foreground">De
      <input className={inputClass} onChange={event => event.target.value && onChange({ from: event.target.value, to })} type="date" value={from} />
    </label>
    <label className="flex items-center gap-2 text-sm text-muted-foreground">Até
      <input className={inputClass} onChange={event => event.target.value && onChange({ from, to: event.target.value })} type="date" value={to} />
    </label>
  </>;
}

export default function PlaybackQualityComparisonPage() {
  const [period, setPeriod] = useState<{ from?: string; to?: string } | null>(null);
  const [data, setData] = useState<PlaybackQualityComparison | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const sort = useSort<SortKey>('stalledTime', 'descending', key => (key === 'name' ? 'ascending' : 'descending'));

  const problem = period?.from && period.to ? periodProblem(period.from, period.to) : '';

  useEffect(() => {
    if (problem) return;
    let current = true;
    setError('');
    setLoading(true);
    getPlaybackQualityComparison(period ?? undefined)
      .then(result => { if (current) { setData(result); setLoading(false); } })
      .catch(failure => {
        if (!current) return;
        setData(null);
        setLoading(false);
        setError(getErrorMessage(failure, 'Não foi possível carregar a comparação.'));
      });
    return () => { current = false; };
  }, [period, problem]);

  const sorted = useMemo(() => (data ? sortCompanies(data.companies, sort.key, sort.direction) : []), [data, sort.key, sort.direction]);

  if (!data && !period) return <PageContent>{error ? <ErrorMessage>{error}</ErrorMessage> : <LoadingState>Carregando a comparação...</LoadingState>}</PageContent>;

  const from = period?.from ?? data?.from ?? '';
  const to = period?.to ?? data?.to ?? '';
  const message = problem || error;

  return (
    <PageContent>
      <Page>
        <PageHeader
          actions={<PeriodFilter from={from} onChange={setPeriod} to={to} />}
          title="Monitor de Desempenho"
        />
        {message && <ErrorMessage>{message}</ErrorMessage>}
        {message || !data ? null : sorted.length === 0
          ? <EmptyState description="Escolha outro período para comparar as empresas." title="Nenhuma empresa teve treinamento neste período" />
          : <CompanyComparisonTable companies={sorted} loading={loading} sort={sort} />}
      </Page>
    </PageContent>
  );
}
