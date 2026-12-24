import type { CompanyRegistry, ParticipantProfile, TeamMember, TeamUnit } from '@/api';
import type { AccountTarget } from '@/collaborators/dialogs/accountDialog';
import { DeleteAccountsDialog } from '@/collaborators/dialogs/DeleteAccountsDialog';
import { DemoteDialog } from '@/collaborators/dialogs/DemoteDialog';
import { PromoteDialog } from '@/collaborators/dialogs/PromoteDialog';
import EditCollaboratorDialog from '@/collaborators/dialogs/EditCollaboratorDialog';
import AddAdministratorDialog from '@/companies/AddAdministratorDialog';
import { ChooseAdministrator } from './ChooseAdministrator';
import DelegateDialog, { type DelegatePerson } from './DelegateDialog';

/** What is being done, one at a time. */
export type TeamAction =
  | { kind: 'choose' } | { kind: 'create' } | { kind: 'delegate'; people?: DelegatePerson[]; unit?: TeamUnit }
  | { kind: 'promote' | 'demote' | 'delete'; person: AccountTarget }
  | { kind: 'edit'; member: TeamMember; profile: ParticipantProfile; registry: CompanyRegistry };

export function TeamActionDialogs({ action, company, onAction, done }: {
  action: TeamAction | null; company?: { id: string; name: string }; onAction: (action: TeamAction | null) => void; done: (message: string) => Promise<void>;
}) {
  const close = () => onAction(null);
  return <>
    {action?.kind === 'choose' && <ChooseAdministrator onChosen={person => onAction({ kind: 'promote', person })} onClose={close} />}
    {action?.kind === 'create' && company && <AddAdministratorDialog companyId={company.id} companyName={company.name || 'empresa'} onClose={close}
      onCreated={administrator => done(`${administrator.displayName} agora administra a ${company.name || 'empresa'}.`)} />}
    {action?.kind === 'delegate' && <DelegateDialog onClose={close} onDone={done} people={action.people} unit={action.unit ?? null} />}
    {action?.kind === 'promote' && <PromoteDialog onClose={close} onDone={message => void done(message)} people={[action.person]} />}
    {action?.kind === 'demote' && <DemoteDialog onClose={close} onDone={message => void done(message)} person={action.person} />}
    {action?.kind === 'delete' && <DeleteAccountsDialog onClose={close} onDone={message => void done(message)} people={[action.person]} />}
    {action?.kind === 'edit' && <EditCollaboratorDialog onClose={close} onSaved={message => done(message)} profile={action.profile} registry={action.registry}
      person={{ id: action.member.id, displayName: action.member.name, loginIdentifier: action.member.login, isActive: action.member.isActive, level: 'Administrator', power: 'Account' }} />}
  </>;
}
