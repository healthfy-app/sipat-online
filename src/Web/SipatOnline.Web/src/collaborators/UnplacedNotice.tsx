import { TriangleAlert } from 'lucide-react';
import { useState, type ComponentProps } from 'react';
import { listAllParticipants, listParticipantProfiles, NO_UNIT, type CompanyRegistry, type MovedCoordinator, type ParticipantProfile } from '@/api';
import { Button } from '@/components/ui/button';
import { useUnitScope } from '@/trainings/audience/unitScope';
import MovedCoordinatorsDialog from '@/coordination/MovedCoordinatorsDialog';
import PlacementDialog from './dialogs/PlacementDialog';
import { companyRegistry } from './companyPeople';
import { getErrorMessage } from '@/lib/errorMessage';

/**
 * Puts everyone who has no unit in one, with the same dialog the list of people uses: it opens with all of them, read at
 * the moment it is asked for.
 */
export function PlaceUnplaced({ label = 'Colocar em uma unidade', onPlaced, onError, ...button }: {
  label?: string; onPlaced: (message: string) => void | Promise<void>; onError: (message: string) => void;
} & Omit<ComponentProps<typeof Button>, 'onClick' | 'onError' | 'children'>) {
  const [busy, setBusy] = useState(false);
  const [open, setOpen] = useState<{ people: string[]; profiles: Map<string, ParticipantProfile>; registry: CompanyRegistry } | null>(null);
  const [moved, setMoved] = useState<{ people: MovedCoordinator[]; message: string } | null>(null);

  async function start() {
    setBusy(true);
    try {
      const [people, profiles, registry] = await Promise.all([listAllParticipants(NO_UNIT), listParticipantProfiles(NO_UNIT), companyRegistry()]);
      const waiting = people.filter(person => person.isActive).map(person => person.id);
      if (waiting.length === 0) { await onPlaced('Ninguém está sem unidade.'); return; }
      setOpen({ people: waiting, profiles: new Map(profiles.map(profile => [profile.id, profile])), registry });
    } catch (failure) { onError(getErrorMessage(failure)); } finally { setBusy(false); }
  }

  return <>
    <Button disabled={busy} onClick={() => void start()} {...button}>{busy ? 'Abrindo...' : label}</Button>
    {moved && <MovedCoordinatorsDialog moved={moved.people} onDone={async text => { setMoved(null); await onPlaced([moved.message, text].filter(Boolean).join(' ')); }} />}
    {open && <PlacementDialog {...open} onClose={() => setOpen(null)} onSaved={async (message, moved) => { setOpen(null); if (moved.length > 0) setMoved({ people: moved, message }); else await onPlaced(message); }} />}
  </>;
}

/**
 * Who is of no unit, said at the top of the pages about the people of the company while there is someone: nobody but the
 * administration sees them, and they receive nothing that is of a unit. Not while one unit is being looked at: they are
 * not of it.
 */
export default function UnplacedNotice({ canPlace = true, onPlaced, onSee }: {
  canPlace?: boolean;
  onPlaced: (message: string) => void | Promise<void>;
  /** Shows who they are, where the page does not already. */
  onSee?: () => void;
}) {
  const { unplacedCount, unitId, unplaced, setPlace } = useUnitScope();
  const [error, setError] = useState('');
  if (unplacedCount === 0 || unitId !== null) return null;
  const one = unplacedCount === 1;
  return <div className="flex flex-wrap items-center gap-x-3 gap-y-2 rounded-lg border border-warning/40 bg-warning-soft px-4 py-2.5 text-warning" role="status">
    <TriangleAlert aria-hidden="true" className="size-5 shrink-0" />
    <p className="m-0 min-w-0 flex-[1_1_18rem] text-sm">
      <strong>{unplacedCount.toLocaleString('pt-BR')} {one ? 'pessoa' : 'pessoas'} sem unidade.</strong>{' '}
      {one ? 'Ela não aparece' : 'Elas não aparecem'} para nenhum coordenador e não {one ? 'recebe' : 'recebem'} treinamento de unidade.
      {error && <span className="block font-medium text-destructive">{error}</span>}
    </p>
    <div className="flex flex-wrap gap-2">
      {!unplaced && <Button onClick={() => { setPlace(NO_UNIT); onSee?.(); }} size="sm" variant="ghost">Ver quem é</Button>}
      {canPlace && <PlaceUnplaced onError={setError} onPlaced={message => { setError(''); return onPlaced(message); }} size="sm" variant="outline" />}
    </div>
  </div>;
}
