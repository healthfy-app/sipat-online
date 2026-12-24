import {
  changeEmployeeLogin, changeUserStatus, renameUser, resetEmployeePassword, saveParticipantProfile,
  type MovedCoordinator, type ParticipantAccount, type ParticipantProfile,
} from '@/api';

/** What is on the fields of a collaborator being corrected. */
export interface CollaboratorDraft {
  name: string; login: string; password: string; active: boolean;
  registration: string; email: string; phone: string; unit: string; sector: string;
}

export const draftOf = (person: ParticipantAccount, profile: ParticipantProfile | undefined): CollaboratorDraft => ({
  name: person.displayName, login: person.loginIdentifier, password: '', active: person.isActive,
  registration: profile?.registrationNumber ?? '', email: profile?.email ?? '', phone: profile?.phone ?? '',
  unit: profile?.unitId ?? '', sector: profile?.sectorId ?? '',
});

/** Which of the things kept apart on the server were changed: only those are sent. */
export function changesOf(person: ParticipantAccount, profile: ParticipantProfile | undefined, draft: CollaboratorDraft) {
  const before = draftOf(person, profile);
  const name = draft.name.trim() !== before.name;
  const login = draft.login.trim() !== before.login;
  const status = draft.active !== before.active;
  const record = !!profile && (
    draft.registration.trim() !== before.registration || draft.email.trim() !== before.email || draft.phone.trim() !== before.phone
    || draft.unit !== before.unit || draft.sector !== before.sector);
  return { name, login, status, record, any: name || login || status || draft.password !== '' || record };
}

/**
 * Saves what changed, one thing after the other. What got saved is written in `done` as it goes, so a failure on the way
 * can still say what is already there. Answers with who moved and coordinates another unit, if so.
 */
export async function saveChanges(id: string, draft: CollaboratorDraft, changed: ReturnType<typeof changesOf>, done: string[]): Promise<MovedCoordinator | undefined> {
  if (changed.name) { await renameUser(id, draft.name.trim()); done.push('nome'); }
  if (changed.login) { await changeEmployeeLogin(id, draft.login.trim()); done.push('login'); }
  if (draft.password !== '') { await resetEmployeePassword(id, draft.password); done.push('senha'); }
  if (changed.status) { await changeUserStatus(id, draft.active); done.push(draft.active ? 'acesso reativado' : 'acesso inativado'); }
  if (!changed.record) return undefined;
  const saved = await saveParticipantProfile(id, {
    registrationNumber: draft.registration.trim() || null, email: draft.email.trim() || null, phone: draft.phone.trim() || null,
    unitId: draft.unit || null, sectorId: draft.sector || null,
  });
  done.push('cadastro');
  return saved?.moved ?? undefined;
}
