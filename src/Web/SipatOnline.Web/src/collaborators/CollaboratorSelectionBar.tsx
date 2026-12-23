import { KeyRound, Lock, Trash2 } from 'lucide-react';
import { partnerActing } from '@/api';
import { Button } from '@/components/ui/button';

/** What can be done to the ones selected; a button that would be refused is not shown. */
export default function CollaboratorSelectionBar({ count, removable, canReactivate, canPlace, canDelegate, canPromote, busy, readOnly, onStatus, onPlace, onAccounts, onClear }: {
  count: number;
  /** Of the ones chosen, how many can lose the access. */
  removable: number; canReactivate: boolean; canPlace: boolean; canDelegate: boolean; canPromote: boolean; busy: boolean; readOnly: boolean;
  onStatus: (active: boolean) => void; onPlace: () => void; onAccounts: (action: 'promote' | 'delete' | 'delegate' | 'password') => void; onClear: () => void;
}) {
  return (
    <div aria-label="Ações para os selecionados" className="flex flex-wrap items-center gap-2 rounded-lg bg-accent px-3 py-2" role="group">
      <strong className="text-sm">{count} {count === 1 ? 'selecionado' : 'selecionados'}</strong>
      {canReactivate && <Button disabled={busy} onClick={() => onStatus(true)} size="sm" variant="outline">{readOnly && <Lock />} Reativar</Button>}
      {removable > 0 && <Button disabled={busy} onClick={() => onStatus(false)} size="sm" variant="outline">{readOnly && <Lock />} Inativar</Button>}
      {/* always there: a company with no unit yet makes the first one right in the dialog */}
      {canPlace && <Button disabled={busy} onClick={onPlace} size="sm" variant="outline">{readOnly && <Lock />} Unidade e setor</Button>}
      {canDelegate && <Button disabled={busy} onClick={() => onAccounts('delegate')} size="sm" variant="outline">{readOnly && <Lock />} Delegar coordenação</Button>}
      {canPromote && <Button disabled={busy} onClick={() => onAccounts('promote')} size="sm" variant="outline">{readOnly && <Lock />} Tornar administrador</Button>}
      {removable > 0 && <Button disabled={busy} onClick={() => onAccounts('password')} size="sm" variant="outline">{readOnly ? <Lock /> : <KeyRound />} Redefinir senha</Button>}
      {removable > 0 && !partnerActing() && <Button disabled={busy} onClick={() => onAccounts('delete')} size="sm" variant="danger">{readOnly ? <Lock /> : <Trash2 />} Excluir {removable.toLocaleString('pt-BR')}</Button>}
      <Button disabled={busy} onClick={onClear} size="sm" variant="ghost">Limpar seleção</Button>
    </div>
  );
}
