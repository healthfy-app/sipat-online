import { useState } from 'react';
import { saveTrainingAudience, type AudienceTarget, type CompanyRegistry, type ParticipantProfile, type TrainingAudience } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import AudiencePicker from './AudiencePicker';

/** Changes who a training is for. */
export default function AudienceDialog({ sipatId, audience, registry: givenRegistry, profiles, whole = true, onClose, onSaved, onRegistryChanged, onLocked }: {
  /** The plan holds it back: the choice is tried here, and keeping it offers the upgrade. */
  onLocked?: () => void;
  sipatId: string; audience: TrainingAudience; registry: CompanyRegistry;
  /** Where each person is, to say how many of a unit are in each sector. */
  profiles: readonly ParticipantProfile[];
  /** False for who reaches only some units (see AudiencePicker). */
  whole?: boolean;
  onClose: () => void; onSaved: (audience: TrainingAudience) => void | Promise<void>;
  onRegistryChanged?: (registry: CompanyRegistry) => void;
}) {
  const [registry, setRegistry] = useState(givenRegistry);
  const [targets, setTargets] = useState<AudienceTarget[] | null>(audience.targets);
  const [creating, setCreating] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const changed = JSON.stringify(targets) !== JSON.stringify(audience.targets);

  async function save() {
    if (onLocked) { onLocked(); return; }
    if (!targets) return;
    setBusy(true); setError('');
    try { await onSaved(await saveTrainingAudience(sipatId, { targets })); }
    catch (failure) { setError(getErrorMessage(failure)); setBusy(false); }
  }

  return <Dialog busy={busy} description="Quem recebe este treinamento. Quem entrar depois na unidade ou no setor recebe sozinho." onClose={onClose} size="lg" title="Para quem">
    <div className="grid gap-4">
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <AudiencePicker canCreate={whole} disabled={busy} onBusy={setCreating} onChange={setTargets} onRegistryChanged={next => { setRegistry(next); onRegistryChanged?.(next); }}
        profiles={profiles} registry={registry} value={audience.targets} whole={whole} />
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || creating || !changed || targets === null} onClick={() => void save()} type="button">{busy ? 'Salvando...' : 'Salvar'}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}
