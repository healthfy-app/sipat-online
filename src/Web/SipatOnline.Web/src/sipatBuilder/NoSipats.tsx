import { Lock } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { ReadyTraining } from '@/api';
import { Button, buttonVariants } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { talkLink } from '@/plans/offers';
import { usePlan } from '@/plans/PlanContext';

/** What a list with no training says, to who builds them and to who takes the ready ones. */
export default function NoSipats({ basePath, held, mine, ready }: { basePath: string; held: boolean; mine: boolean; ready: ReadyTraining[] | null }) {
  const plan = usePlan();
  if (!held) {
    return <EmptyState action={plan.readOnly ? <Button onClick={() => plan.explain('closed')} variant="outline"><Lock /> Criar o primeiro treinamento</Button> : <Link className={buttonVariants()} to={`${basePath}/nova`}>Criar o primeiro treinamento</Link>}
      description="Defina a data de início, quantos dias e o assunto de cada dia." title="Nenhum treinamento ainda." />;
  }
  if (mine) return <EmptyState description="Quando a empresa publicar um treinamento para a sua unidade, ele aparece aqui." title="Nenhum treinamento ainda." />;
  return ready && <EmptyState
    action={ready.length === 0 && <a className={buttonVariants()} href={talkLink('Oi, gostaria de colocar no ar a SIPAT da minha empresa.', plan.companyName)} rel="noreferrer" target="_blank">Falar com a SIPAT Online</a>}
    description={ready.length > 0 ? 'Escolha um dos treinamentos prontos abaixo: os dias e os vídeos já vêm montados.' : 'A SIPAT Online monta os treinamentos da sua empresa. Assim que o primeiro ficar pronto, ele aparece aqui.'}
    title="Nenhum treinamento ainda." />;
}
