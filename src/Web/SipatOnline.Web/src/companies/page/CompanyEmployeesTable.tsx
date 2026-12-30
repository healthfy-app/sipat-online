import { MapPinned, MoreHorizontal, ShieldCheck, Trash2 } from 'lucide-react';
import type { PlatformCompanyEmployee, PlatformEmployeeColumn } from '@/api';
import { LevelBadge } from '@/collaborators/levels';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { SortHead, type Sort } from '@/components/ui/sort';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import type { DelegatePerson } from '@/coordination/DelegateDialog';
import ParticipantOutcomesPanel from '@/collaborators/ParticipantOutcomesPanel';
import { unplacedName } from '@/trainings/audience/unitScope';
import ActiveStatus from './ActiveStatus';
import { about } from './employeeDelegation';

/** One page of the collaborators, with what can be done to each. The order is the server's: a title asks for another. */
export default function CompanyEmployeesTable({ companyId, employees, hasUnits, sort, selected, onSelected, onDelegate, onPromote, onDelete }: {
  companyId: string; employees: PlatformCompanyEmployee[]; hasUnits: boolean; sort: Sort<PlatformEmployeeColumn>; selected: Set<string>; onSelected: (selected: Set<string>) => void;
  onDelegate: (people: DelegatePerson[]) => void; onPromote: (employee: PlatformCompanyEmployee) => void; onDelete: (employee: PlatformCompanyEmployee) => void;
}) {
  const pageIds = employees.map((employee) => employee.id);
  const allSelected = pageIds.length > 0 && pageIds.every((id) => selected.has(id));

  function toggleOne(id: string) {
    const next = new Set(selected);
    if (!next.delete(id)) next.add(id);
    onSelected(next);
  }

  return (
    <Table aria-label="Colaboradores da empresa">
      <TableHeader>
        <TableRow>
          <TableHead className="w-10" scope="col">
            <input aria-label="Selecionar todos desta página" checked={allSelected} className="size-4 accent-primary" type="checkbox"
              onChange={() => onSelected(allSelected ? new Set() : new Set(pageIds))} />
          </TableHead>
          <SortHead column="name" sort={sort}>Nome</SortHead>
          <SortHead className="max-lg:hidden" column="login" sort={sort}>Login</SortHead>
          {hasUnits && <SortHead className="max-sm:hidden" column="unit" sort={sort}>Unidade</SortHead>}
          <SortHead className="max-sm:hidden" column="level" sort={sort}>Papel</SortHead>
          <SortHead column="progress" sort={sort}>Conclusão</SortHead>
          <SortHead className="max-md:hidden" column="status" sort={sort}>Status</SortHead>
          <TableHead className="w-64 max-sm:w-auto" scope="col"><span className="sr-only">Histórico</span></TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {employees.map((employee) => (
          <TableRow
            className="cursor-pointer"
            data-state={selected.has(employee.id) ? 'selected' : undefined}
            key={employee.id}
            // the whole row opens the history; checkboxes, buttons and the history dialog itself keep their own clicks
            onClick={(event) => {
              const target = event.target as HTMLElement;
              if (!event.currentTarget.contains(target) || target.closest('input, button, a, label')) return;
              event.currentTarget.querySelector<HTMLButtonElement>('[data-outcomes-trigger]')?.click();
            }}
          >
            <TableCell>
              <input aria-label={`Selecionar ${employee.displayName}`} checked={selected.has(employee.id)} className="size-4 accent-primary" type="checkbox"
                onChange={() => toggleOne(employee.id)} />
            </TableCell>
            <TableCell className="font-semibold" data-no-translate>{employee.displayName}</TableCell>
            <TableCell className="text-muted-foreground max-lg:hidden">{employee.loginIdentifier}</TableCell>
            {hasUnits && <TableCell className="text-sm max-sm:hidden">
              {employee.unitName ? <span className="grid"><span data-no-translate>{employee.unitName}</span>{employee.sectorName && <span className="text-xs text-muted-foreground" data-no-translate>{employee.sectorName}</span>}</span>
                : employee.isActive ? <Badge variant="warning">{unplacedName}</Badge> : '—'}
            </TableCell>}
            <TableCell className="text-sm text-muted-foreground max-sm:hidden">
              {employee.level === 'Administrator' || employee.level === 'Coordinator' ? <LevelBadge level={employee.level} /> : 'Colaborador'}
            </TableCell>
            <TableCell>
              <div
                aria-label={`${employee.progressPercentage}% concluído; ${employee.completedLessonCount} de ${employee.lessonCount} vídeos`}
                aria-valuemax={100}
                aria-valuemin={0}
                aria-valuenow={employee.progressPercentage}
                className="flex items-center gap-2"
                role="progressbar"
              >
                <span aria-hidden="true" className="h-1.5 w-24 shrink-0 overflow-hidden rounded-full bg-muted">
                  <span className="block h-full rounded-full bg-primary" style={{ width: `${employee.progressPercentage}%` }} />
                </span>
                <strong className="text-sm tabular-nums">{employee.progressPercentage}%</strong>
              </div>
            </TableCell>
            <TableCell className="max-md:hidden"><ActiveStatus isActive={employee.isActive} /></TableCell>
            <TableCell className="py-2 pr-2 text-right">
              <span className="inline-flex items-center gap-1">
              <ParticipantOutcomesPanel companyId={companyId} participantId={employee.id} participantName={employee.displayName} quiet />
              {employee.isActive && <>
                <Button aria-label={`Excluir ${employee.displayName}`} onClick={() => onDelete(employee)} size="sm" variant="danger"><Trash2 /> <span className="max-sm:sr-only">Excluir</span></Button>
                {/* an administrator has no menu: an empty slot of the same width keeps Histórico and Excluir in line with the other rows */}
                {employee.level === 'Administrator' && <span aria-hidden="true" className="invisible"><Button size="sm" tabIndex={-1} variant="ghost"><MoreHorizontal /></Button></span>}
                {employee.level !== 'Administrator' && <DropdownMenu modal={false}>
                  <DropdownMenuTrigger asChild><Button aria-label={`Ações de ${employee.displayName}`} size="sm" variant="ghost"><MoreHorizontal /></Button></DropdownMenuTrigger>
                  <DropdownMenuContent>
                    <DropdownMenuItem onSelect={() => onDelegate([about(employee)])}><MapPinned /> {employee.level === 'Coordinator' ? 'Mudar coordenação' : 'Delegar coordenação'}</DropdownMenuItem>
                    <DropdownMenuItem onSelect={() => onPromote(employee)}><ShieldCheck /> Tornar administrador</DropdownMenuItem>
                  </DropdownMenuContent>
                </DropdownMenu>}
              </>}
              </span>
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}
