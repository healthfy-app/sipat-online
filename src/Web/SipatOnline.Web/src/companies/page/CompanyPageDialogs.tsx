import { DeleteAccountsDialog } from '@/collaborators/dialogs/DeleteAccountsDialog';
import { PromoteDialog } from '@/collaborators/dialogs/PromoteDialog';
import { ResetPasswordsDialog } from '@/collaborators/dialogs/ResetPasswordsDialog';
import AddCollaboratorsDialog from '@/collaborators/dialogs/AddCollaboratorsDialog';
import DelegateDialog from '@/coordination/DelegateDialog';
import AddAdministratorDialog from '@/companies/AddAdministratorDialog';
import type { useCompanyEmployees } from './useCompanyEmployees';
import type { useCompanyTasks } from './useCompanyTasks';

type Props = {
  companyId: string;
  companyName: string;
  onCompanyChanged: () => void;
  list: ReturnType<typeof useCompanyEmployees>;
  tasks: ReturnType<typeof useCompanyTasks>;
};

/** The windows of the company's page, one at a time. */
export default function CompanyPageDialogs({ companyId, companyName, onCompanyChanged, list, tasks }: Props) {
  const { importing, setImporting, accountAction, setAccountAction, delegating, setDelegating, addingAdmin, setAddingAdmin, accountsChanged, setNotice } = tasks;
  return <>
    {importing && (
      <AddCollaboratorsDialog
        companyId={companyId}
        onClose={() => setImporting(false)}
        onCreated={async (message) => {
          setImporting(false);
          setNotice(message);
          list.setOffset(0);
          list.reload();
          onCompanyChanged();
        }}
      />
    )}
    {accountAction?.kind === 'promote' && <PromoteDialog onClose={() => setAccountAction(null)} onDone={accountsChanged} people={accountAction.people} />}
    {delegating && <DelegateDialog onClose={() => setDelegating(null)} onDone={(message) => { setDelegating(null); accountsChanged(message); }} people={delegating} />}
    {accountAction?.kind === 'password' && <ResetPasswordsDialog companyId={companyId} onClose={() => setAccountAction(null)} onDone={accountsChanged} people={accountAction.people} />}
    {accountAction?.kind === 'delete' && <DeleteAccountsDialog onClose={() => setAccountAction(null)} onDone={accountsChanged} people={accountAction.people} />}
    {addingAdmin && (
      <AddAdministratorDialog
        companyId={companyId}
        companyName={companyName || 'empresa'}
        onClose={() => setAddingAdmin(false)}
        onCreated={async (administrator) => {
          setAddingAdmin(false);
          setNotice(`${administrator.displayName} agora administra a ${companyName}.`);
          onCompanyChanged();
        }}
      />
    )}
  </>;
}
