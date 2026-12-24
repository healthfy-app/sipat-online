import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { getPlaybackQualityComparison, type PlaybackQualityComparison, type QualityIndicator, type QualityIndicators } from '@/api';
import { EmptyState, Page, PageHeader, PageContent } from '@/components/ui/page';
import { SortHead, useSort, type SortDirection } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHeader, TableRow } from '@/components/ui/table';
import LoadingState from '@/LoadingState';
import { Light } from './PlaybackQualityPage';
import { formatPercent, formatSeconds } from './qualityLabels';
import { getErrorMessage } from '@/lib/errorMessage';

type Company = PlaybackQualityComparison['companies'][number];
type SortKey = 'name' | 'started' | 'neverStarted' | 'stalledSessions' | 'startup' | 'stalledTime';

const inputClass = 'h-9 rounded-md border border-input bg-card px-3 text-sm text-foreground';

const metric: Record<Exclude<SortKey, 'name'>, (indicators: QualityIndicators) => number | null> = {
  started: indicators => (indicators.sessions === 0 ? null : indicators.startedSessions),
  neverStarted: indicators => indicators.neverStartedPercent.value,
  stalledSessions: indicators => indicators.stalledSessionsPercent.value,
  startup: indicators => indicators.averageStartupMilliseconds.value,
  stalledTime: indicators => indicators.stalledTimePercent.value,
};

const byName = (a: Company, b: Company) => a.name.localeCompare(b.name, 'pt-BR');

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

/** Companies without data always go last, whatever the direction. */
function sortCompanies(companies: Company[], key: SortKey, direction: SortDirection): Company[] {
  const sign = direction === 'ascending' ? 1 : -1;
  return [...companies].sort((a, b) => {
    if (key === 'name') return sign * byName(a, b);
    const left = metric[key](a.indicators);
    const right = metric[key](b.indicators);
    if (left === null || right === null) return left === right ? byName(a, b) : left === null ? 1 : -1;
    return left === right ? byName(a, b) : sign * (left - right);
  });
}

function Measure({ indicator, text }: { indicator: QualityIndicator; text: string }) {
  return (
    <div className="grid justify-items-start gap-1">
      <span className="tabular-nums">{indicator.value === null ? '—' : text}</span>
      <Light level={indicator.level} />
    </div>
  );
}

export default function PlaybackQualityComparisonPage() {
  const [period, setPeriod] = useState<{ from?: string; to?: string } | null>(null);
  const [data, setData] = useState<PlaybackQualityComparison | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const sort = useSort<SortKey>('stalledTime', 'descending', key => (key === 'name' ? 'ascending' : 'descending'));
  const navigate = useNavigate();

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
          actions={<>
            <label className="flex items-center gap-2 text-sm text-muted-foreground">De
              <input className={inputClass} onChange={event => event.target.value && setPeriod({ from: event.target.value, to })} type="date" value={from} />
            </label>
            <label className="flex items-center gap-2 text-sm text-muted-foreground">Até
              <input className={inputClass} onChange={event => event.target.value && setPeriod({ from, to: event.target.value })} type="date" value={to} />
            </label>
          </>}
          title="Monitor de Desempenho"
        />
        {message && <ErrorMessage>{message}</ErrorMessage>}
        {message || !data ? null : sorted.length === 0
          ? <EmptyState description="Escolha outro período para comparar as empresas." title="Nenhuma empresa teve treinamento neste período" />
          : (
            <div aria-busy={loading} className={loading ? 'opacity-50' : undefined}>
              <Table panel aria-label="Monitor de Desempenho por empresa">
                <TableHeader>
                  <TableRow>
                    <SortHead column="name" sort={sort}>Empresa</SortHead>
                    <SortHead column="started" sort={sort}>Vídeos assistidos</SortHead>
                    <SortHead column="neverStarted" sort={sort}>% não começaram</SortHead>
                    <SortHead column="stalledSessions" sort={sort}>% sessões com travamento</SortHead>
                    <SortHead column="startup" sort={sort}>Tempo médio para começar</SortHead>
                    <SortHead column="stalledTime" sort={sort}>% tempo travado</SortHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {sorted.map(({ companyId, name, indicators }) => (
                    <TableRow className="cursor-pointer" key={companyId} onClick={() => navigate(`/platform/companies/${companyId}/qualidade`)}>
                      <TableCell>
                        <Link className="font-semibold text-foreground no-underline hover:underline" data-no-translate onClick={event => event.stopPropagation()} to={`/platform/companies/${companyId}/qualidade`}>{name}</Link>
                      </TableCell>
                      <TableCell className="tabular-nums">{indicators.startedSessions}</TableCell>
                      <TableCell><Measure indicator={indicators.neverStartedPercent} text={formatPercent(indicators.neverStartedPercent.value ?? 0)} /></TableCell>
                      <TableCell><Measure indicator={indicators.stalledSessionsPercent} text={formatPercent(indicators.stalledSessionsPercent.value ?? 0)} /></TableCell>
                      <TableCell><Measure indicator={indicators.averageStartupMilliseconds} text={formatSeconds(indicators.averageStartupMilliseconds.value ?? 0)} /></TableCell>
                      <TableCell><Measure indicator={indicators.stalledTimePercent} text={formatPercent(indicators.stalledTimePercent.value ?? 0)} /></TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          )}
      </Page>
    </PageContent>
  );
}
