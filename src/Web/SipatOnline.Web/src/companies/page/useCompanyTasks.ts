import { useState } from 'react';
import { changePlatformCompanyEmployeesStatus } from '@/api';
import type { AccountTarget } from '@/collaborators/dialogs/accountDialog';
import type { DelegatePerson } from '@/coordination/DelegateDialog';
import { getErrorMessage } from '@/lib/errorMessage';
import type { useCompanyEmployees } from './useCompanyEmployees';

/** What the operator is doing on the company's page: the window that is open, what is being changed and what was done. */
export function useCompanyTasks(companyId: string, list: ReturnType<typeof useCompanyEmployees>, refresh: () => void) {
  const { page, selected, setSelected, setOffset, setError } = list;
  const [notice, setNotice] = useState('');
  const [addingAdmin, setAddingAdmin] = useState(false);
  const [importing, setImporting] = useState(false);
  const [accountAction, setAccountAction] = useState<{ kind: 'promote' | 'delete' | 'password'; people: AccountTarget[] } | null>(null);
  const [delegating, setDelegating] = useState<DelegatePerson[] | null>(null);
  const [isChangingStatus, setIsChangingStatus] = useState(false);

  /** Everyone the list has with this search, the other pages too. */
  async function selectEveryone() {
    setIsChangingStatus(true);
    setError('');
    try {
      setSelected(await list.everyone());
    } catch (failure) {
      setError(getErrorMessage(failure, 'Não foi possível selecionar todos.'));
    } finally {
      setIsChangingStatus(false);
    }
  }

  async function changeStatus(isActive: boolean) {
    const ids = [...selected];
    if (ids.length === 0) return;
    const target = ids.length === 1 ? 'o colaborador escolhido' : `os ${ids.length} colaboradores escolhidos`;
    if (!window.confirm(isActive ? `Deseja reativar ${target}? Eles voltam a acessar a plataforma.` : `Deseja inativar ${target}? Eles deixam de acessar a plataforma, mas o histórico é mantido.`)) return;
    setIsChangingStatus(true);
    setError('');
    try {
      const result = await changePlatformCompanyEmployeesStatus(companyId, ids, isActive);
      setNotice(result.changed === 0
        ? 'Nada mudou: os colaboradores escolhidos já estavam nesse estado.'
        : `${result.changed} ${result.changed === 1 ? 'colaborador' : 'colaboradores'} ${isActive ? 'reativado' : 'inativado'}${result.changed === 1 ? '' : 's'}.`);
      setSelected(new Set());
      list.reload();
      refresh();
    } catch (failure) {
      setError(getErrorMessage(failure, 'Não foi possível alterar os colaboradores.'));
    } finally {
      setIsChangingStatus(false);
    }
  }

  function accountsChanged(message: string) {
    setAccountAction(null);
    setSelected(new Set());
    setError('');
    setNotice(message);
    setOffset(0);
    list.reload();
    refresh();
  }

  /** The people selected; someone chosen on another page comes without the name. */
  const chosen = (): AccountTarget[] => [...selected].map((id) => page?.items.find((employee) => employee.id === id) ?? { id });

  return {
    notice, setNotice, addingAdmin, setAddingAdmin, importing, setImporting, accountAction, setAccountAction, delegating, setDelegating,
    isChangingStatus, selectEveryone, changeStatus, accountsChanged, chosen,
  };
}
