import { ChartNoAxesColumn, Lock, MapPinned, MoreHorizontal, Pencil, ShieldCheck, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { partnerActing, type CompanyRegistry, type ParticipantAccount, type ParticipantProfile } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import type { ParticipantProgressSummary } from '@/participantProgress';
import { unplacedName } from '@/trainings/unitScope';
import { initials, statusText } from './collaboratorsLists';
import { LevelBadge, may } from './levels';

export type RowAction = 'promote' | 'delete' | 'delegate' | 'password';

const nameOf = (items: { id: string; name: string }[] | undefined, id: string | null | undefined) => items?.find(item => item.id === id)?.name ?? '—';

/**
 * The collaborators found, 100 a page (or the size the person chose for every list). `resetKey` names the search and the
 * filters: when it changes the list is another one and is read from its first page. "Selecionar todos" takes every one
 * found, not only the page on screen.
 */
export default function CollaboratorsTable({ rows, resetKey, selected, onToggle, onToggleAll, placement, readOnly, canAppoint, delegable, onView, onEdit, onRowAction }: {
  rows: ParticipantProgressSummary[]; resetKey: string;
  selected: ReadonlySet<string>; onToggle: (id: string) => void; onToggleAll: () => void;
  /** Unit and sector columns, when both could be read; `flagUnplaced` marks who has no unit while the company has units. */
  placement: { profiles: Map<string, ParticipantProfile>; registry: CompanyRegistry; flagUnplaced: boolean } | null;
  readOnly: boolean; canAppoint: boolean; delegable: (person: ParticipantAccount) => boolean;
  onView: (person: ParticipantAccount) => void; onEdit: (person: ParticipantAccount) => void;
  onRowAction: (person: ParticipantAccount, action: RowAction) => void;
}) {
  const [size, setSize] = usePageSize();
  // the page belongs to the list it was chosen in: another search or filter starts again at the first, with no effect after the render
  const [chosenPage, setChosenPage] = useState({ key: resetKey, page: 0 });
  const pageCount = Math.max(1, Math.ceil(rows.length / size));
  const page = Math.min(chosenPage.key === resetKey ? chosenPage.page : 0, pageCount - 1);
  const setPage = (next: number) => setChosenPage({ key: resetKey, page: next });
  const shown = rows.slice(page * size, (page + 1) * size);
  const allSelected = rows.length > 0 && rows.every(item => selected.has(item.participant.id));

  return <>
    <Table aria-label="Colaboradores da empresa">
      <TableHeader>
        <TableRow>
          <TableHead className="w-10" scope="col">
            <input aria-label="Selecionar todos os listados" checked={allSelected} className="size-4 accent-[var(--brand-primary)]" onChange={onToggleAll} type="checkbox" />
          </TableHead>
          <TableHead scope="col">Colaborador</TableHead>
          {placement && <TableHead className="max-md:hidden" scope="col">Unidade</TableHead>}
          {placement && <TableHead className="max-md:hidden" scope="col">Setor</TableHead>}
          <TableHead className="max-sm:hidden" scope="col">Situação</TableHead>
          <TableHead scope="col">Andamento</TableHead>
          <TableHead className="text-right" scope="col"><span className="sr-only">Ações</span></TableHead>
          <TableHead className="sticky right-0 bg-card" scope="col"><span className="sr-only">Excluir</span></TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {shown.map(summary => {
          const person = summary.participant;
          const profile = placement?.profiles.get(person.id);
          return <TableRow data-state={selected.has(person.id) ? 'selected' : undefined} key={person.id}>
            <TableCell>
              <input aria-label={`Selecionar ${person.displayName}`} checked={selected.has(person.id)} className="size-4 accent-[var(--brand-primary)]" onChange={() => onToggle(person.id)} type="checkbox" />
            </TableCell>
            {/* the name is what the row is found by: it keeps its room, and the table scrolls before it is cut */}
            <TableCell className="min-w-52">
              <div className="flex min-w-0 items-center gap-3">
                <span aria-hidden="true" className="grid size-9 shrink-0 place-items-center rounded-full bg-accent text-xs font-bold text-accent-foreground">{initials(person.displayName)}</span>
                <div className="grid min-w-0"><span className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-0.5"><strong className="truncate text-sm">{person.displayName}</strong><LevelBadge level={person.level} /></span><span className="truncate text-xs text-muted-foreground">{person.loginIdentifier}</span></div>
              </div>
            </TableCell>
            {placement && <TableCell className="max-md:hidden text-sm">
              {placement.flagUnplaced && person.isActive && !profile?.unitId ? <Badge variant="warning">{unplacedName}</Badge> : nameOf(placement.registry.units, profile?.unitId)}
            </TableCell>}
            {placement && <TableCell className="max-md:hidden text-sm">{nameOf(placement.registry.sectors, profile?.sectorId)}</TableCell>}
            <TableCell className="max-sm:hidden"><Badge variant={person.isActive ? (summary.status === 'completed' ? 'success' : 'default') : 'neutral'}>{statusText[summary.status]}</Badge></TableCell>
            <TableCell>
              <div aria-label={`${summary.overallProgressPercentage}% concluído`} aria-valuemax={100} aria-valuemin={0} aria-valuenow={summary.overallProgressPercentage} className="flex min-w-28 items-center gap-2" role="progressbar">
                <span aria-hidden="true" className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${summary.overallProgressPercentage}%` }} /></span>
                <strong className="w-10 text-right text-xs tabular-nums">{summary.overallProgressPercentage}%</strong>
              </div>
            </TableCell>
            <TableCell className="text-right">
              <div className="inline-flex gap-1.5">
                <Button aria-label={`Ver andamento de ${person.displayName}`} onClick={() => onView(person)} size="sm" title="Ver andamento" variant="ghost"><ChartNoAxesColumn className="min-[1600px]:hidden" /><span className="max-[1599px]:sr-only">Ver andamento</span></Button>
                {may(person, 'Record') && <Button aria-label={`Editar ${person.displayName}`} onClick={() => onEdit(person)} size="sm" variant="outline">{readOnly ? <Lock /> : <Pencil />} Editar</Button>}
                {(delegable(person) || (canAppoint && person.isActive && person.level !== 'Administrator')) && <DropdownMenu modal={false}>
                  <DropdownMenuTrigger asChild><Button aria-label={`Ações de ${person.displayName}`} size="icon-sm" variant="ghost"><MoreHorizontal /></Button></DropdownMenuTrigger>
                  <DropdownMenuContent>
                    {delegable(person) && <DropdownMenuItem onSelect={() => onRowAction(person, 'delegate')}><MapPinned /> {person.level === 'Coordinator' ? 'Mudar coordenação' : 'Delegar coordenação'}</DropdownMenuItem>}
                    {canAppoint && <DropdownMenuItem onSelect={() => onRowAction(person, 'promote')}>{readOnly ? <Lock /> : <ShieldCheck />} Tornar administrador</DropdownMenuItem>}
                  </DropdownMenuContent>
                </DropdownMenu>}
              </div>
            </TableCell>
            {/* held at the right edge: never hidden by the table scroll */}
            <TableCell className="sticky right-0 bg-card">{person.isActive && may(person, 'Account') && !partnerActing() && <Button aria-label={`Excluir ${person.displayName}`} onClick={() => onRowAction(person, 'delete')} size="sm" variant="danger">{readOnly ? <Lock /> : <Trash2 />} <span className="max-sm:sr-only">Excluir</span></Button>}</TableCell>
          </TableRow>;
        })}
      </TableBody>
    </Table>
    <Pagination label="Paginação dos colaboradores" onPage={setPage} onSize={setSize} page={page} size={size} total={rows.length} />
  </>;
}
