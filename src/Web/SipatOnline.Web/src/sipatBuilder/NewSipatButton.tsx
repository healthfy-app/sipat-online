import { Lock, Plus } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Button, buttonVariants } from '@/components/ui/button';
import { LockTag } from '@/plans/PlanPieces';
import { usePlan } from '@/plans/PlanContext';

/** Starting a training. Building one is another plan's: where it is held, the button opens the board to be tried. */
export default function NewSipatButton({ basePath, held }: { basePath: string; held: boolean }) {
  const plan = usePlan();
  return plan.readOnly
    ? <Button className="opacity-70" onClick={() => plan.explain('closed')} variant="outline"><Lock /> Novo treinamento</Button>
    : <Link className={buttonVariants()} to={`${basePath}/nova${held ? '?montar=1' : ''}`}><Plus /> Novo treinamento {held && <LockTag compact lock="grid" />}</Link>;
}
