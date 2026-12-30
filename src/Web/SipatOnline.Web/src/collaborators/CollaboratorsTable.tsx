import { Pagination } from '@/components/ui/pagination';
import { SortHead, type Sort } from '@/components/ui/sort';
import { Table, TableBody, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import type { ParticipantProgressSummary } from '@/dashboard/participantProgress';
import type { CollaboratorColumn } from './collaboratorOrder';
import { CollaboratorRow, type Placement, type RowHandlers } from './CollaboratorRow';

/**
 * The page of collaborators on screen, 100 rows (or the size the person chose for every list) of the `total` found.
 * A title puts the whole list in its order, not only the page.
 */
export default function CollaboratorsTable({ rows, total, page, size, sort, onPage, onSize, selected, onToggle, onToggleAll, placement, ...handlers }: RowHandlers & {
  rows: ParticipantProgressSummary[]; total: number; page: number; size: number; sort: Sort<CollaboratorColumn>;
  onPage: (page: number) => void; onSize: (size: number) => void;
  selected: ReadonlySet<string>; onToggle: (id: string) => void; onToggleAll: () => void;
  /** Unit and sector columns, when both could be read; `flagUnplaced` marks who has no unit while the company has units. */
  placement: Placement | null;
}) {
  const allSelected = rows.length > 0 && rows.every(item => selected.has(item.participant.id));

  return <>
    <Table aria-label="Colaboradores da empresa">
      <TableHeader>
        <TableRow>
          <TableHead className="w-10" scope="col">
            <input aria-label="Selecionar todos os listados" checked={allSelected} className="size-4 accent-primary" onChange={onToggleAll} type="checkbox" />
          </TableHead>
          <SortHead column="name" sort={sort}>Colaborador</SortHead>
          {placement && <SortHead className="max-md:hidden" column="unit" sort={sort}>Unidade</SortHead>}
          {placement && <SortHead className="max-md:hidden" column="sector" sort={sort}>Setor</SortHead>}
          <SortHead className="max-sm:hidden" column="status" sort={sort}>Situação</SortHead>
          <SortHead column="progress" sort={sort}>Andamento</SortHead>
          <TableHead className="text-right" scope="col"><span className="sr-only">Ações</span></TableHead>
          <TableHead className="sticky right-0 bg-card" scope="col"><span className="sr-only">Excluir</span></TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {rows.map(summary => <CollaboratorRow key={summary.participant.id} onToggle={onToggle} placement={placement} selected={selected.has(summary.participant.id)} summary={summary} {...handlers} />)}
      </TableBody>
    </Table>
    <Pagination label="Paginação dos colaboradores" onPage={onPage} onSize={onSize} page={page} size={size} total={total} />
  </>;
}
