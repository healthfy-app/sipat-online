import { Plus } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { changeUserStatus, getCompanyTeam, listParticipantProfiles, type CompanyTeam, type TeamMember } from '@/api';
import type { AccountTarget } from '@/collaborators/dialogs/accountDialog';
import { companyRegistry } from '@/collaborators/companyPeople';
import { Button } from '@/components/ui/button';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { PageHeader } from '@/components/ui/page';
import { DrillPanel } from '@/drill/DrillPanel';
import { useDrill } from '@/drill/useDrill';
import { getErrorMessage } from '@/lib/errorMessage';
import LoadingState from '@/components/LoadingState';
import { placeStep } from '@/registry/people/placeStep';
import { placeViews } from '@/registry/people/placeViews';
import { AddAdministratorMenu } from './AddAdministratorMenu';
import { Administrators } from './Administrators';
import { Coordinators } from './Coordinators';
import { TeamActionDialogs, type TeamAction } from './TeamActionDialogs';
import { TeamHistory } from './TeamHistory';

/**
 * Who takes care of the company and of each unit of it, and what was given and taken: the same in the portal, where the
 * administrator delegates the units, and in the operation, which also chooses the administrators and looks after their
 * accounts.
 */
export default function AdministrationPanel({ company, unitsHref, onChanged }: {
  /** The company the operation is looking at; none in the company's own portal. */
  company?: { id: string; name: string };
  /** Where units are made. */
  unitsHref?: string;
  onChanged?: () => void;
}) {
  const [team, setTeam] = useState<CompanyTeam | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [action, setAction] = useState<TeamAction | null>(null);
  const drill = useDrill();

  const load = useCallback(async () => {
    try { setTeam(await getCompanyTeam()); } catch (failure) { setError(getErrorMessage(failure)); }
  }, []);
  useEffect(() => { void load(); }, [load]);

  async function done(message: string) {
    setAction(null); setError(''); setNotice(message);
    await load();
    onChanged?.();
  }

  async function edit(member: TeamMember) {
    setError('');
    try {
      const [profiles, registry] = await Promise.all([listParticipantProfiles(), companyRegistry()]);
      const profile = profiles.find(item => item.id === member.id) ?? { id: member.id, registrationNumber: null, email: null, phone: null, unitId: member.unitId, sectorId: null };
      setAction({ kind: 'edit', member, profile, registry });
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  async function reactivate(member: TeamMember) {
    try { await changeUserStatus(member.id, true); await done(`O acesso de ${member.name} foi reativado.`); } catch (failure) { setNotice(''); setError(getErrorMessage(failure)); }
  }

  const appoints = team?.appoints ?? false;
  const target = (member: TeamMember): AccountTarget => ({ id: member.id, displayName: member.name });
  const add = <AddAdministratorMenu onPick={kind => setAction({ kind })} />;
  const delegate = <Button onClick={() => setAction({ kind: 'delegate' })}><Plus /> Delegar coordenação</Button>;
  const actions = team && <>{appoints && team.administrators.length > 0 && add}{delegate}</>;

  return <div className="grid min-w-0 gap-5">
    {company
      ? <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="grid gap-1">
          <h2 className="m-0 text-lg font-semibold tracking-tight">Administração</h2>
          <p className="m-0 text-sm text-muted-foreground">Quem cuida da empresa e de cada unidade.</p>
        </div>
        <div className="flex flex-wrap gap-2">{actions}</div>
      </div>
      : <PageHeader actions={actions} description="Quem cuida da empresa e de cada unidade." eyebrow="Gestão da empresa" title="Administração" />}
    <DoneNote>{notice}</DoneNote>
    <ErrorNote>{error}</ErrorNote>
    {!team && !error && <LoadingState>Carregando a administração...</LoadingState>}

    {team && <>
      <Administrators add={add} appoints={appoints} members={team.administrators} onDelete={member => setAction({ kind: 'delete', person: target(member) })}
        onDemote={member => setAction({ kind: 'demote', person: target(member) })} onEdit={member => void edit(member)} onReactivate={member => void reactivate(member)} />
      <Coordinators onPeople={unit => drill.open(placeStep({ unitId: unit.id }))} onPerson={person => setAction({ kind: 'delegate', people: [person] })}
        onUnit={unit => setAction({ kind: 'delegate', unit })} units={team.units} unitsHref={unitsHref} />
      <TeamHistory history={team.history} />
      <DrillPanel drill={drill} views={placeViews(drill, team)} />
    </>}

    <TeamActionDialogs action={action} company={company} done={done} onAction={setAction} />
  </div>;
}
