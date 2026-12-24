import type { CompanyRegistry, MovedCoordinator, ParticipantAccount, ParticipantProfile } from '@/api';
import DelegateDialog from '@/coordination/DelegateDialog';
import MovedCoordinatorsDialog from '@/coordination/MovedCoordinatorsDialog';
import { DeleteAccountsDialog } from './DeleteAccountsDialog';
import { PromoteDialog } from './PromoteDialog';
import { ResetPasswordsDialog } from './ResetPasswordsDialog';
import AddCollaboratorsDialog from './AddCollaboratorsDialog';
import EditCollaboratorDialog from './EditCollaboratorDialog';
import { may } from './levels';
import PlacementDialog from './PlacementDialog';
import ProgressDialog from './ProgressDialog';
import type { useCollaboratorDialogs } from './useCollaboratorDialogs';

/** The dialogs of the list of collaborators, and what the page does when each one is done. */
export function CollaboratorDialogs({ dialogs, chosen, me, profiles, registry, onRegistryChanged, trainingId, canDelegate, delegable, onAccountsChanged, onRefresh, onPlaced, onMoved }: {
  dialogs: ReturnType<typeof useCollaboratorDialogs>;
  /** The account of whoever is signed in. */
  me?: string;
  /** The ones selected in the list. */
  chosen: ParticipantAccount[];
  profiles: Map<string, ParticipantProfile> | null; registry: CompanyRegistry | null; onRegistryChanged: (registry: CompanyRegistry) => void;
  trainingId: string | null; canDelegate: boolean; delegable: (person: ParticipantAccount) => boolean;
  onAccountsChanged: (message: string) => void;
  /** Someone was edited or added: closes and reads the list again. */
  onRefresh: (message: string) => Promise<void>;
  /** The ones selected were put in a unit or a sector. */
  onPlaced: (message: string) => Promise<void>;
  /** Who coordinated was moved, and that was decided about. */
  onMoved: (message: string) => Promise<void>;
}) {
  const { editing, setEditing, viewing, setViewing, adding, setAdding, placing, setPlacing, accountAction, setAccountAction, moved, setMoved } = dialogs;
  const about = (person: ParticipantAccount) => ({ id: person.id, name: person.displayName, unitId: profiles?.get(person.id)?.unitId ?? null });
  /** Of the ones chosen, who can lose the access, and whose record can be corrected: the others stay as they are. */
  const removable = chosen.filter(person => person.isActive && may(person, 'Account'));
  const placeable = chosen.filter(person => may(person, 'Record'));
  const edited = async (message: string, person?: MovedCoordinator) => { await onRefresh(message); if (person && canDelegate) setMoved({ people: [person], message }); };
  const closeAccounts = () => setAccountAction(null);

  return <>
    {editing && <EditCollaboratorDialog me={me} onClose={() => setEditing(null)} onSaved={edited} person={editing} profiles={profiles ? [...profiles.values()] : []} profile={profiles ? (profiles.get(editing.id) ?? { id: editing.id, registrationNumber: null, email: null, phone: null, unitId: null, sectorId: null }) : undefined} registry={registry} />}
    {placing && registry && profiles && <PlacementDialog onClose={() => setPlacing(false)} onRegistryChanged={onRegistryChanged} people={placeable.map(person => person.id)} profiles={profiles} registry={registry}
      onSaved={async (message, people) => { setPlacing(false); await onPlaced(message); if (people.length > 0 && canDelegate) setMoved({ people, message }); }} />}
    {moved && <MovedCoordinatorsDialog moved={moved.people} onDone={async message => { setMoved(null); if (message) await onMoved(`${moved.message} ${message}`); }} />}
    {accountAction === 'delegate' && <DelegateDialog onClose={closeAccounts} onDone={onAccountsChanged} people={chosen.filter(delegable).map(about)} />}
    {accountAction === 'promote' && <PromoteDialog onClose={closeAccounts} onDone={onAccountsChanged} people={chosen} />}
    {accountAction === 'password' && <ResetPasswordsDialog onClose={closeAccounts} onDone={onAccountsChanged} people={removable} />}
    {accountAction === 'delete' && <DeleteAccountsDialog onClose={closeAccounts} onDone={onAccountsChanged} people={removable} />}
    {viewing && <ProgressDialog onClose={() => setViewing(null)} person={viewing} trainingId={trainingId} />}
    {adding && <AddCollaboratorsDialog onClose={() => setAdding(false)} onCreated={onRefresh} />}
  </>;
}
