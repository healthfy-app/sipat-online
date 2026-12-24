import { Link, useNavigate } from 'react-router-dom';
import type { PlaybackQualityComparison, QualityIndicator, QualityIndicators } from '@/api';
import { SortHead, type SortDirection, type useSort } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHeader, TableRow } from '@/components/ui/table';
import { Light } from './PlaybackQualityPage';
import { formatPercent, formatSeconds } from './qualityLabels';

type Company = PlaybackQualityComparison['companies'][number];
export type SortKey = 'name' | 'started' | 'neverStarted' | 'stalledSessions' | 'startup' | 'stalledTime';

const metric: Record<Exclude<SortKey, 'name'>, (indicators: QualityIndicators) => number | null> = {
  started: indicators => (indicators.sessions === 0 ? null : indicators.startedSessions),
  neverStarted: indicators => indicators.neverStartedPercent.value,
  stalledSessions: indicators => indicators.stalledSessionsPercent.value,
  startup: indicators => indicators.averageStartupMilliseconds.value,
  stalledTime: indicators => indicators.stalledTimePercent.value,
};

const byName = (a: Company, b: Company) => a.name.localeCompare(b.name, 'pt-BR');

/** Companies without data always go last, whatever the direction. */
export function sortCompanies(companies: Company[], key: SortKey, direction: SortDirection): Company[] {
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

export default function CompanyComparisonTable({ companies, sort, loading }: { companies: Company[]; sort: ReturnType<typeof useSort<SortKey>>; loading: boolean }) {
  const navigate = useNavigate();
  return (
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
          {companies.map(({ companyId, name, indicators }) => (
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
  );
}
