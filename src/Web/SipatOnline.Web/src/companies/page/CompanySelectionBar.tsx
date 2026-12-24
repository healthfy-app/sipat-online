import { KeyRound, Trash2 } from 'lucide-react';
import type { PlatformCompanyEmployee } from '@/api';
import { Button } from '@/components/ui/button';
import type { DelegatePerson } from '@/coordination/DelegateDialog';
import { about, delegable } from './employeeDelegation';

/** What can be done to everyone selected. */
export default function CompanySelectionBar({ employees, total, selected, busy, onEveryone, onStatus, onDelegate, onAccounts, onClear }: {
  /** The page on screen; `total` counts the whole list. */
  employees: PlatformCompanyEmployee[] | undefined; total: number; selected: Set<string>; busy: boolean;
  onEveryone: () => void; onStatus: (isActive: boolean) => void; onDelegate: (people: DelegatePerson[]) => void;
  onAccounts: (kind: 'promote' | 'password' | 'delete') => void; onClear: () => void;
}) {
  const onPage = employees?.filter((employee) => selected.has(employee.id)) ?? [];
  const allSelected = !!employees?.length && employees.every((employee) => selected.has(employee.id));

  /** Whether the selection has someone active (true) or inactive (false); people chosen on another page count as both. */
  function selectionHas(isActive: boolean) {
    return onPage.length < selected.size || onPage.some((employee) => employee.isActive === isActive);
  }

  return (
    <div aria-label="Ações para os selecionados" className="flex flex-wrap items-center gap-2 rounded-lg bg-accent px-3 py-2" role="group">
      <strong className="text-sm">{selected.size} {selected.size === 1 ? 'selecionado' : 'selecionados'}</strong>
      {allSelected && selected.size < total && <Button disabled={busy} onClick={onEveryone} size="sm" variant="outline">Selecionar todos os {total.toLocaleString('pt-BR')}</Button>}
      {selectionHas(true) && <Button disabled={busy} onClick={() => onStatus(false)} size="sm" variant="outline">Inativar</Button>}
      {selectionHas(false) && <Button disabled={busy} onClick={() => onStatus(true)} size="sm" variant="outline">Reativar</Button>}
      {onPage.length === selected.size && onPage.some(delegable) && <Button disabled={busy} onClick={() => onDelegate(onPage.filter(delegable).map(about))} size="sm" variant="outline">Delegar coordenação</Button>}
      {!selectionHas(false) && onPage.every((employee) => employee.level !== 'Administrator') && <Button disabled={busy} onClick={() => onAccounts('promote')} size="sm" variant="outline">Tornar administrador</Button>}
      {selectionHas(true) && <Button disabled={busy} onClick={() => onAccounts('password')} size="sm" variant="outline"><KeyRound /> Redefinir senha</Button>}
      {selectionHas(true) && <Button disabled={busy} onClick={() => onAccounts('delete')} size="sm" variant="danger"><Trash2 /> Excluir {selected.size.toLocaleString('pt-BR')}</Button>}
      <Button disabled={busy} onClick={onClear} size="sm" variant="ghost">Limpar seleção</Button>
    </div>
  );
}
