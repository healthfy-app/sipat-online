import { Rocket } from 'lucide-react';
import { useEffect, useState } from 'react';
import { countAudience, getTrainingAudience, type AudienceTarget, type CompanyRegistry } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { DrillText } from '@/drill/DrillNumber';
import { useHeldDrill } from '@/drill/useHeldDrill';
import { plural } from '@/lib/format';
import AudienceDrill from './audience/AudienceDrill';
import AudienceNames from './audience/AudienceNames';
import { leftOutStep, receivingStep } from './audience/audienceSteps';
import { companyRegistry } from '@/collaborators/companyPeople';

/**
 * Publishing says who gets it, by name and by number, before it goes: "Publicar para Vila Velha: 300 pessoas recebem
 * agora." The number opens who they are. What cannot be read is left out, and publishing goes on.
 */
export default function PublishDialog({ title, sipatId, targets: given, opensByDay = false, onClose, onPublish }: {
  title: string;
  sipatId?: string;
  /** Who it is for, when the screen already knows; left out, it is read from the training. */
  targets?: readonly AudienceTarget[];
  opensByDay?: boolean;
  onClose: () => void; onPublish: () => void;
}) {
  const [targets, setTargets] = useState<readonly AudienceTarget[] | null>(given ?? null);
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [count, setCount] = useState<{ receiving: number; leftOutUnplaced: number } | null>(null);
  const drill = useHeldDrill();

  const known = given !== undefined;
  useEffect(() => {
    let current = true;
    companyRegistry().then(loaded => { if (current) setRegistry(loaded); }, () => undefined);
    if (!known && sipatId) getTrainingAudience(sipatId).then(loaded => { if (current) setTargets(loaded.targets); }, () => undefined);
    return () => { current = false; };
  }, [known, sipatId]);
  const key = targets && JSON.stringify(targets);
  useEffect(() => {
    if (!key) return;
    let current = true;
    countAudience({ targets: JSON.parse(key) as AudienceTarget[] }).then(result => { if (current) setCount(result); }, () => undefined);
    return () => { current = false; };
  }, [key]);

  // a company with no unit in use has nobody to tell apart
  const forWhom = targets && registry?.units.some(unit => unit.isActive) ? <AudienceNames registry={registry} targets={targets} /> : null;
  return <Dialog description={`Cada dia é entregue a quem recebe${opensByDay ? ' e abre na sua data' : ''}. Quem entrar depois recebe sozinho.`} onClose={onClose} title={`Publicar "${title}"?`}>
    <div aria-live="polite" className="grid gap-1 rounded-lg bg-accent px-4 py-3">
      <p className="m-0 text-base">
        {forWhom ? <>Publicar para <strong>{forWhom}</strong></> : 'Publicar'}
        {count && <>: <strong>{count.receiving === 0 ? 'ninguém' : <DrillText onOpen={() => drill.open(receivingStep)}>{plural(count.receiving, 'pessoa', 'pessoas')}</DrillText>}</strong>
          {' '}{count.receiving <= 1 ? 'recebe' : 'recebem'} agora</>}.
      </p>
      {count && count.leftOutUnplaced > 0 && <p className="m-0 text-sm text-muted-foreground">
        <DrillText onOpen={() => drill.open(leftOutStep)}>{plural(count.leftOutUnplaced, 'pessoa sem unidade ou setor não recebe', 'pessoas sem unidade ou setor não recebem')}</DrillText>.
      </p>}
    </div>
    {targets && <AudienceDrill drill={drill} targets={targets} />}
    <DialogActions>
      <Button onClick={onClose} variant="outline">Voltar</Button>
      <Button data-autofocus onClick={onPublish}><Rocket /> Publicar agora</Button>
    </DialogActions>
  </Dialog>;
}
