import { Link } from 'react-router-dom';
import { cn } from '@/lib/utils';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import { getMotivation } from '@/learning/learningHelpers';
import ProgressBar from '@/learning/ProgressBar';
import { countOf, type Training } from '@/learning/trainings';

/** How far the person is in the training; once it is all watched, the way to the certificate. */
export function HeroProgress({ training }: { training: Training }) {
  const { isParticipant } = useLearnerDoor();
  const { percentage, word } = training;
  const isComplete = training.state === 'done';
  return <>
  {isComplete && <div className="grid gap-1">
    <p className="m-0 text-[1.25rem] leading-tight font-extrabold tracking-[-0.015em] text-mint">Treinamento concluído. Parabéns!</p>
    <p className="m-0 text-base leading-normal font-medium text-white/80">Você assistiu a todos os vídeos. {isParticipant && <Link className="font-bold text-white underline decoration-signal decoration-2 underline-offset-4" to="/learning/certificates">Ver meu certificado</Link>}</p>
  </div>}

  <div className={cn('grid w-full max-w-[34rem] gap-2', isComplete && 'rounded-2xl bg-mint/10 px-4 py-3.5')}>
    <div className="flex flex-wrap justify-between gap-x-4 gap-y-1 text-[0.875rem] leading-snug font-semibold tabular-nums">
      <span>{training.partsDone} de {countOf(training.parts, word)} {training.parts === 1 ? 'concluído' : 'concluídos'}</span>
      <strong className={cn('font-extrabold', isComplete ? 'text-mint' : 'text-signal')}>{percentage}%<span className="max-[460px]:hidden"> do treinamento</span></strong>
    </div>
    <ProgressBar barClassName={cn('rounded-full', isComplete ? 'bg-mint' : 'bg-signal')} className="h-2 rounded-full bg-white/18" label={`Progresso do treinamento: ${training.partsDone} de ${countOf(training.parts, word)} ${training.parts === 1 ? 'concluído' : 'concluídos'}`} value={percentage} />
    {/* on the way, the bar says it all; the words are for who finished */}
    {isComplete && <p className="m-0 text-[0.9375rem] leading-snug font-semibold text-white/90">{getMotivation(percentage)}</p>}
  </div>
  </>;
}
