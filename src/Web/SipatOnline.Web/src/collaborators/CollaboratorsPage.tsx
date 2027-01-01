import { useState } from 'react';
import AudienceNames from '@/trainings/audience/AudienceNames';
import { TrainingSelect } from '@/trainings/TrainingSelect';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { useAudiences } from '@/trainings/audience/useAudiences';
import { useTrainingFilter } from '@/trainings/useTrainingFilter';
import type { ParticipantAccount } from '@/api';
import { Page } from '@/components/ui/page';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { DrillPanel } from '@/drill/DrillPanel';
import { useDrill } from '@/drill/useDrill';
import { companyReportCsv, reportFileName } from './participantReports';
import { personKind, personStep } from './person/personStep';
import { personView } from './person/personView';
import { offeredFor } from './chosenCollaborators';
import { CollaboratorDialogs } from './dialogs/CollaboratorDialogs';
import CollaboratorSelectionBar from './CollaboratorSelectionBar';
import { CollaboratorsHeader } from './CollaboratorsHeader';
import { CollaboratorsList } from './CollaboratorsList';
import { CollaboratorsSummary } from './CollaboratorsSummary';
import { downloadCsv } from './sheet/csvFile';
import { ListFiltering } from './ListFiltering';
import UnplacedNotice from './UnplacedNotice';
import { useCollaboratorDialogs, type AccountAction } from './dialogs/useCollaboratorDialogs';
import { useCollaboratorFilters } from './useCollaboratorFilters';
import { useCompanyPeople } from './useCompanyPeople';
import { useListedCollaborators } from './useListedCollaborators';
import { useStatusChange } from './useStatusChange';

/**
 * The collaborators of the company (a coordinator's: of their units) in one list: who they are, how far each one got in
 * the SIPAT, and what can be done about them — correct their data and password, give or take away access, delegate a
 * unit, download the report. Whoever administrates is one of them too; a button that would be refused is not shown.
 */
export default function CollaboratorsPage({ canAppoint = false, canDelegate = false, me }: {
  canAppoint?: boolean; canDelegate?: boolean;
  /** The account of whoever is signed in. */
  me?: string;
}) {
  const [notice, setNotice] = useState('');
  const drill = useDrill();
  const dialogs = useCollaboratorDialogs();
  const unitScope = useUnitScope();
  const filters = useCollaboratorFilters(unitScope);
  const audiences = useAudiences();
  const { people, rows, profiles, registry, setRegistry, error, setError, reload } = useCompanyPeople(unitScope.place);
  // the list of people opens on all the trainings; one chosen shows who receives it
  const training = useTrainingFilter(rows, { startOnAll: true });
  const listed = useListedCollaborators({ people, rows, profiles, registry: registry ?? null, training, filters });
  const { trainingRows, visible, list, counts, reported } = listed;
  const { selected, setSelected } = list;
  const { busy, setStatus } = useStatusChange({ people, selected, setSelected, closed: dialogs.closed, setError, setNotice, reload });

  const showPlacement = !!profiles && !!registry;
  // one person's action from a row: refused before it leaves a selection behind
  const rowAccountAction = (person: ParticipantAccount, action: AccountAction) => {
    if (dialogs.closed()) return;
    setSelected(new Set([person.id])); dialogs.setAccountAction(action);
  };
  const groups = training.current ? audiences.get(training.current.id) : undefined;
  const audience = groups && registry && unitScope.units.length > 0 ? <AudienceNames {...groups} registry={registry} /> : null;
  const chosen = (people ?? []).filter(person => selected.has(person.id));

  /** What was changed about the ones selected: the dialog closes, the selection goes and the list is read again. */
  const changedChosen = async (message: string) => { setSelected(new Set()); setError(''); setNotice(message); await reload(); };
  const accountsChanged = (message: string) => { dialogs.setAccountAction(null); void changedChosen(message); };
  const refreshWith = async (message: string) => { dialogs.setEditing(null); dialogs.setAdding(false); if (message) setNotice(message); await reload(); };
  /** Who can be given a unit: with access, and not of the administration, who already reaches all of them. */
  const delegable = (person: ParticipantAccount) => canDelegate && person.isActive && person.level !== 'Administrator';
  const hasLevels = !unitScope.mine && (people ?? []).some(person => person.level === 'Administrator' || person.level === 'Coordinator');

  return <Page>
    <CollaboratorsHeader mine={unitScope.mine} onAdd={dialogs.add} onReport={() => downloadCsv(reportFileName(training.selected?.title ?? 'empresa'), companyReportCsv(reported, trainingRows))}
      readOnly={dialogs.readOnly} reportEmpty={reported.length === 0} />

    <TrainingSelect audience={audience} onChange={training.setSelectedId} trainings={training.trainings} value={training.selectedId} />
    <DoneNote>{notice}</DoneNote>
    <ErrorNote>{error}</ErrorNote>

    <UnplacedNotice onPlaced={refreshWith} />

    {people && <CollaboratorsSummary counts={counts} ofTraining={training.selectedId !== null} onShow={listed.show} people={people} registry={registry} showing={listed.showing} />}

    <ListFiltering filters={filters} hasLevels={hasLevels} listed={listed} read={!!people} registry={showPlacement ? registry : null} unitScope={unitScope} />

    {chosen.length > 0 && <CollaboratorSelectionBar
      {...offeredFor(chosen, { delegable, canPlace: showPlacement, canAppoint })}
      busy={busy}
      onAccounts={dialogs.setAccountAction}
      onClear={() => setSelected(new Set())}
      onPlace={dialogs.place}
      onStatus={active => void setStatus(active)}
      readOnly={dialogs.readOnly}
    />}

    <CollaboratorsList canAppoint={canAppoint} delegable={delegable} failed={!!error} onAdd={dialogs.add} onEdit={dialogs.edit} onPage={list.setPage} onRowAction={rowAccountAction}
      onSize={list.setSize} onToggle={list.toggle} onToggleAll={list.toggleAll} onView={person => drill.open(personStep(person.id))} page={list.page} people={people?.length ?? null}
      placement={showPlacement ? { profiles, registry, flagUnplaced: unitScope.units.length > 0 } : null} readOnly={dialogs.readOnly} rows={list.rows} selected={selected} size={list.size} sort={listed.order} total={list.total} visible={visible} />

    <CollaboratorDialogs canDelegate={canDelegate} chosen={chosen} delegable={delegable} dialogs={dialogs} me={me} onAccountsChanged={accountsChanged}
      onMoved={async message => { setNotice(message); await reload(); }} onPlaced={changedChosen} onRefresh={refreshWith} onRegistryChanged={setRegistry}
      profiles={profiles} registry={registry} />

    <DrillPanel drill={drill} views={{ [personKind]: id => personView(id, { known: people?.find(person => person.id === id), trainingId: training.selectedId }) }} />
  </Page>;
}
