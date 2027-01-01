import { Search } from 'lucide-react';
import { useMemo, useState, type CSSProperties } from 'react';
import type { CompanyCertificate } from '@/api';
import { Input, NativeSelect } from '@/components/ui/input';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { SortHead, useSort, type SortDirection } from '@/components/ui/sort';
import { PersonName } from '@/collaborators/person/PersonName';
import { openRow, rowName } from '@/drill/openRow';
import { finder } from '@/lib/search';
import { cn } from '@/lib/utils';
import { participantProgressStatuses, type ParticipantProgressFilter } from './participantProgress';
import { formatDuration, formatShortDate, statusShortLabels, type ParticipantRow } from './companyDashboardData';
import { PersonCertificates } from './PersonCertificates';
import { statusColors } from './statusColors';

type Column = 'name' | 'status' | 'days' | 'progress' | 'watched' | 'access' | 'certificate';

const always: readonly { key: Column; label: string }[] = [
  { key: 'name', label: 'Colaborador' }, { key: 'status', label: 'Situação' }, { key: 'days', label: 'Dias concluídos' },
  { key: 'progress', label: 'Progresso' }, { key: 'watched', label: 'Tempo assistido' }, { key: 'access', label: 'Último acesso' },
];

const progressBar = cn(
  'h-1.5 w-full appearance-none overflow-hidden rounded-full border-0 bg-muted',
  '[&::-webkit-progress-bar]:bg-muted [&::-webkit-progress-value]:rounded-full [&::-webkit-progress-value]:bg-[var(--meter)]',
  '[&::-moz-progress-bar]:rounded-full [&::-moz-progress-bar]:bg-[var(--meter)]',
  '[&::-webkit-progress-value]:origin-left motion-safe:[&::-webkit-progress-value]:animate-progress-arrive',
  '[&::-moz-progress-bar]:origin-left motion-safe:[&::-moz-progress-bar]:animate-progress-arrive',
);

const byName = new Intl.Collator('pt-BR', { sensitivity: 'base' });
/** Finished is the furthest a person gets, and without access the least. */
const rank = (row: ParticipantRow) => -participantProgressStatuses.indexOf(row.status);

/** What a column puts a person by; null when there is nothing to compare, which the table shows as a dash. */
const measures: Record<Exclude<Column, 'name'>, (row: ParticipantRow, certificates: readonly CompanyCertificate[]) => number | null> = {
  status: rank,
  days: row => (row.assignedTrackCount === 0 ? null : row.completedTrackCount),
  progress: row => row.progressPercentage,
  watched: row => row.watchedMilliseconds || null,
  access: row => (row.lastAccessedAt ? Date.parse(row.lastAccessedAt) : null),
  certificate: (_, certificates) => (certificates.length === 0 ? null : Math.max(...certificates.map(certificate => Date.parse(certificate.issuedAt)))),
};

/**
 * The people in the order of a column. Who has nothing in it comes last in both directions, and a draw goes to who is
 * furthest, then to who has more progress, then to the name.
 */
function inOrder(rows: readonly ParticipantRow[], key: Column, direction: SortDirection, certificates?: ReadonlyMap<string, CompanyCertificate[]>): ParticipantRow[] {
  const sign = direction === 'ascending' ? 1 : -1;
  const names = (left: ParticipantRow, right: ParticipantRow) => byName.compare(left.displayName, right.displayName);
  if (key === 'name') return [...rows].sort((left, right) => sign * names(left, right));
  const value = new Map(rows.map(row => [row.id, measures[key](row, certificates?.get(row.id) ?? [])]));
  return [...rows].sort((left, right) => {
    const [a, b] = [value.get(left.id) ?? null, value.get(right.id) ?? null];
    if (a !== b && (a === null || b === null)) return a === null ? 1 : -1;
    return (a === null || b === null ? 0 : sign * (a - b)) || rank(right) - rank(left) || right.progressPercentage - left.progressPercentage || names(left, right);
  });
}

/** `certificates`: each person's, by id; absent, the table has no Certificado column. A row opens its person. */
export function ParticipantsTable({ rows, certificates, onOpen }: {
  rows: readonly ParticipantRow[];
  certificates?: ReadonlyMap<string, CompanyCertificate[]>;
  onOpen: (personId: string) => void;
}) {
  const columns = certificates ? [...always, { key: 'certificate', label: 'Certificado' } as const] : always;
  const [query, setQuery] = useState('');
  const [status, setStatus] = useState<ParticipantProgressFilter>('all');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  // it opens by who is furthest: the ones who finished, then the rest from the most to the least progress
  const order = useSort<Column>('status', 'descending', key => (key === 'name' ? 'ascending' : 'descending'));
  // another order is another list: it is read from its first page
  const sort = { ...order, by: (key: Column) => { order.by(key); setPage(0); } };

  const filtered = useMemo(() => {
    const matches = finder(query);
    const found = rows.filter((row) => (status === 'all' || row.status === status)
      && (matches([row.displayName]) || matches([row.loginIdentifier])));
    return inOrder(found, order.key, order.direction, certificates);
  }, [certificates, order.direction, order.key, query, rows, status]);

  const pageCount = Math.max(1, Math.ceil(filtered.length / size));
  const currentPage = Math.min(page, pageCount - 1);
  const visible = filtered.slice(currentPage * size, (currentPage + 1) * size);

  return (
    <div className="grid gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <label className="relative min-w-[min(100%,16rem)] flex-1">
          <span className="sr-only">Buscar colaborador</span>
          <Search aria-hidden="true" className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            className="pl-9"
            onChange={(event) => { setQuery(event.target.value); setPage(0); }}
            placeholder="Buscar por nome ou login"
            type="search"
            value={query}
          />
        </label>
        <label className="w-full sm:w-60">
          <span className="sr-only">Filtrar por situação</span>
          <NativeSelect
            onChange={(event) => { setStatus(event.target.value as ParticipantProgressFilter); setPage(0); }}
            value={status}
          >
            <option value="all">Todas as situações ({rows.length})</option>
            {participantProgressStatuses.map((item) => {
              const count = rows.filter((row) => row.status === item).length;
              return count > 0 ? <option key={item} value={item}>{statusShortLabels[item]} ({count})</option> : null;
            })}
          </NativeSelect>
        </label>
      </div>

      <div className="overflow-x-auto">
        <table aria-label="Colaboradores da empresa" className={cn('m-0 w-full border-collapse text-sm', certificates ? 'min-w-[48rem]' : 'min-w-[44rem]')}>
          <thead>
            <tr className="border-b border-border">
              {columns.map(({ key, label }, index) => (
                <SortHead className={cn('h-9 px-3', index >= 4 && 'text-right')} column={key} key={key} sort={sort}>{label}</SortHead>
              ))}
            </tr>
          </thead>
          <tbody>
            {visible.length === 0 ? (
              <tr>
                <td className="px-3 py-10 text-center text-sm text-muted-foreground" colSpan={columns.length}>Nenhum colaborador encontrado com esses filtros.</td>
              </tr>
            ) : visible.map((row) => (
              <tr className="cursor-pointer border-b border-border last:border-0 hover:bg-muted/50" key={row.id} onClick={event => openRow(event, () => onOpen(row.id))}>
                <td className="px-3 py-2.5">
                  <button className={cn(rowName, 'min-w-44')} onClick={() => onOpen(row.id)} type="button"><PersonName login={row.loginIdentifier} name={row.displayName} /></button>
                </td>
                <td className="px-3 py-2.5">
                  <span className="inline-flex items-center gap-2 whitespace-nowrap">
                    <span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: statusColors[row.status] }} />
                    {statusShortLabels[row.status]}
                  </span>
                </td>
                <td className="px-3 py-2.5 tabular-nums">
                  {row.assignedTrackCount === 0 ? <span className="text-muted-foreground">—</span> : `${row.completedTrackCount} de ${row.assignedTrackCount}`}
                </td>
                <td className="px-3 py-2.5">
                  <div className="flex items-center gap-2.5">
                    <progress
                      aria-label={`${row.displayName}: ${row.progressPercentage}% dos vídeos`}
                      className={cn(progressBar, 'w-28')}
                      max={100}
                      style={{ '--meter': statusColors.completed } as CSSProperties}
                      value={row.progressPercentage}
                    />
                    <span className="w-9 text-right text-xs tabular-nums text-muted-foreground">{row.progressPercentage}%</span>
                  </div>
                </td>
                <td className="px-3 py-2.5 text-right tabular-nums">{row.watchedMilliseconds > 0 ? formatDuration(row.watchedMilliseconds) : <span className="text-muted-foreground">—</span>}</td>
                <td className="px-3 py-2.5 text-right tabular-nums">{formatShortDate(row.lastAccessedAt)}</td>
                {certificates && <td className="px-3 py-2.5 text-right">
                  <PersonCertificates certificates={certificates.get(row.id) ?? []} name={row.displayName} />
                </td>}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <Pagination label="Paginação dos colaboradores" onPage={setPage} onSize={setSize} page={currentPage} size={size} total={filtered.length} />
    </div>
  );
}
