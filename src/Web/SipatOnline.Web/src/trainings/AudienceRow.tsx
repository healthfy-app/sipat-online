import { Users } from 'lucide-react';
import { useEffect, useState } from 'react';
import { getTrainingAudience, listParticipantProfiles,
  type CompanyRegistry, type ParticipantProfile, type TrainingAudience,
} from '@/api';
import { Button } from '@/components/ui/button';
import AudienceDialog from './AudienceDialog';
import AudienceNames from './AudienceNames';
import { companyRegistry } from '@/collaborators/companyPeople';
import { LockTag } from '@/plans/PlanPieces';

/**
 * Who the training is for, in one line on its page, with the way to change it. It reads what it needs by itself and
 * shows nothing if that cannot be read, so the page it sits on never depends on it.
 */
export default function AudienceRow({ sipatId, canEdit, openAtStart = false, whole = true, company = false, onLocked, onChanged }: {
  sipatId: string; canEdit: boolean;
  /** It also reaches others, who are not for whoever looks to know: it is said to be the company's. */
  company?: boolean;
  /** False for who reaches only some units: they choose only among them. */
  whole?: boolean;
  /** The plan holds it back: the way to change it shows with a lock, and offers the upgrade. */
  onLocked?: () => void;
  /** Opens the dialog as soon as it can (a training just duplicated for another unit). */
  openAtStart?: boolean;
  onChanged?: (audience: TrainingAudience) => void;
}) {
  const [audience, setAudience] = useState<TrainingAudience | null>(null);
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [profiles, setProfiles] = useState<ParticipantProfile[]>([]);
  const [editing, setEditing] = useState(false);

  const held = !!onLocked;
  useEffect(() => {
    let current = true;
    Promise.all([getTrainingAudience(sipatId), companyRegistry()]).then(([loaded, company]) => {
      if (!current) return;
      setAudience(loaded); setRegistry(company);
      if (openAtStart && canEdit && !held) setEditing(true);
    }, () => undefined);
    // only for the counts beside each sector: without them the dialog still works
    listParticipantProfiles().then(list => { if (current) setProfiles(list); }, () => undefined);
    return () => { current = false; };
  }, [sipatId, openAtStart, canEdit, held]);

  if (!audience || !registry) return null;
  return <>
    <p className="m-0 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
      <Users aria-hidden="true" className="size-4 text-muted-foreground" />
      <span className="text-muted-foreground">Para quem:</span>
      <strong className="font-semibold"><AudienceNames own={!company} registry={registry} targets={audience.targets} /></strong>
      {onLocked
        ? <Button aria-label="Mudar para quem é o treinamento" onClick={() => setEditing(true)} size="sm" variant="outline">Mudar <LockTag compact lock="audience" /></Button>
        : canEdit && <Button aria-label="Mudar para quem é o treinamento" onClick={() => setEditing(true)} size="sm" variant="outline">Mudar</Button>}
    </p>
    {editing && <AudienceDialog onLocked={onLocked} whole={whole} audience={audience} onClose={() => setEditing(false)} onRegistryChanged={setRegistry} profiles={profiles} registry={registry} sipatId={sipatId}
      onSaved={saved => { setAudience(saved); setEditing(false); onChanged?.(saved); }} />}
  </>;
}
