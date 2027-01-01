import { ChartNoAxesColumn, Lock, MapPinned, MoreHorizontal, Pencil, ShieldCheck, Trash2 } from 'lucide-react';
import { partnerActing, type CompanyRegistry, type ParticipantAccount, type ParticipantProfile } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { TableCell, TableRow } from '@/components/ui/table';
import type { ParticipantProgressSummary } from '@/dashboard/participantProgress';
import { openRow, rowName } from '@/drill/openRow';
import { unplacedName } from '@/trainings/audience/unitScope';
import { initials, statusText } from './collaboratorsLists';
import { LevelBadge, may } from './levels';
import type { AccountAction } from './dialogs/useCollaboratorDialogs';

const nameOf = (items: { id: string; name: string }[] | undefined, id: string | null | undefined) => items?.find(item => item.id === id)?.name ?? '—';

/** What the unit and sector columns are told from. */
export interface Placement { profiles: Map<string, ParticipantProfile>; registry: CompanyRegistry; flagUnplaced: boolean }

export interface RowHandlers {
  readOnly: boolean; canAppoint: boolean; delegable: (person: ParticipantAccount) => boolean;
  onView: (person: ParticipantAccount) => void; onEdit: (person: ParticipantAccount) => void;
  onRowAction: (person: ParticipantAccount, action: AccountAction) => void;
}

function Progress({ percentage }: { percentage: number }) {
  return <div aria-label={`${percentage}% concluído`} aria-valuemax={100} aria-valuemin={0} aria-valuenow={percentage} className="flex min-w-28 items-center gap-2" role="progressbar">
    <span aria-hidden="true" className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${percentage}%` }} /></span>
    <strong className="w-10 text-right text-xs tabular-nums">{percentage}%</strong>
  </div>;
}

/** What can be done about one person from their row. */
function RowActions({ person, readOnly, canAppoint, delegable, onView, onEdit, onRowAction }: RowHandlers & { person: ParticipantAccount }) {
  return <div className="inline-flex gap-1.5">
    <Button aria-label={`Ver andamento de ${person.displayName}`} onClick={() => onView(person)} size="sm" title="Ver andamento" variant="ghost"><ChartNoAxesColumn className="min-[1600px]:hidden" /><span className="max-[1599px]:sr-only">Ver andamento</span></Button>
    {may(person, 'Record') && <Button aria-label={`Editar ${person.displayName}`} onClick={() => onEdit(person)} size="sm" variant="outline">{readOnly ? <Lock /> : <Pencil />} Editar</Button>}
    {(delegable(person) || (canAppoint && person.isActive && person.level !== 'Administrator')) && <DropdownMenu modal={false}>
      <DropdownMenuTrigger asChild><Button aria-label={`Ações de ${person.displayName}`} size="icon-sm" variant="ghost"><MoreHorizontal /></Button></DropdownMenuTrigger>
      <DropdownMenuContent>
        {delegable(person) && <DropdownMenuItem onSelect={() => onRowAction(person, 'delegate')}><MapPinned /> {person.level === 'Coordinator' ? 'Mudar coordenação' : 'Delegar coordenação'}</DropdownMenuItem>}
        {canAppoint && <DropdownMenuItem onSelect={() => onRowAction(person, 'promote')}>{readOnly ? <Lock /> : <ShieldCheck />} Tornar administrador</DropdownMenuItem>}
      </DropdownMenuContent>
    </DropdownMenu>}
  </div>;
}

/** One collaborator of the list. */
export function CollaboratorRow({ summary, selected, placement, onToggle, ...handlers }: RowHandlers & {
  summary: ParticipantProgressSummary; selected: boolean; placement: Placement | null; onToggle: (id: string) => void;
}) {
  const person = summary.participant;
  const profile = placement?.profiles.get(person.id);
  const { readOnly, onRowAction, onView } = handlers;
  return <TableRow className="cursor-pointer" data-state={selected ? 'selected' : undefined} onClick={event => openRow(event, () => onView(person))}>
    <TableCell>
      <input aria-label={`Selecionar ${person.displayName}`} checked={selected} className="size-4 accent-primary" onChange={() => onToggle(person.id)} type="checkbox" />
    </TableCell>
    {/* the name is what the row is found by: it keeps its room, and the table scrolls before it is cut */}
    <TableCell className="min-w-52">
      <div className="flex min-w-0 items-center gap-3">
        <span aria-hidden="true" className="grid size-9 shrink-0 place-items-center rounded-full bg-accent text-xs font-bold text-accent-foreground">{initials(person.displayName)}</span>
        <button className={rowName} onClick={() => onView(person)} type="button">
          <span className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-0.5"><strong className="truncate text-sm" data-no-translate>{person.displayName}</strong><LevelBadge level={person.level} /></span>
          <span className="block truncate text-xs text-muted-foreground">{person.loginIdentifier}</span>
        </button>
      </div>
    </TableCell>
    {placement && <TableCell className="max-md:hidden text-sm">
      {placement.flagUnplaced && person.isActive && !profile?.unitId ? <Badge variant="warning">{unplacedName}</Badge> : <span data-no-translate>{nameOf(placement.registry.units, profile?.unitId)}</span>}
    </TableCell>}
    {placement && <TableCell className="max-md:hidden text-sm" data-no-translate>{nameOf(placement.registry.sectors, profile?.sectorId)}</TableCell>}
    <TableCell className="max-sm:hidden"><Badge variant={person.isActive ? (summary.status === 'completed' ? 'success' : 'default') : 'neutral'}>{statusText[summary.status]}</Badge></TableCell>
    <TableCell>
      <Progress percentage={summary.overallProgressPercentage} />
    </TableCell>
    <TableCell className="text-right">
      <RowActions person={person} {...handlers} />
    </TableCell>
    {/* held at the right edge: never hidden by the table scroll */}
    <TableCell className="sticky right-0 bg-card">{person.isActive && may(person, 'Account') && !partnerActing() && <Button aria-label={`Excluir ${person.displayName}`} onClick={() => onRowAction(person, 'delete')} size="sm" variant="danger">{readOnly ? <Lock /> : <Trash2 />} <span className="max-sm:sr-only">Excluir</span></Button>}</TableCell>
  </TableRow>;
}
