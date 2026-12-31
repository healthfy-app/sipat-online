import { Link } from 'react-router-dom';
import { useLearnerDoor } from '../door/useLearnerDoor';
import LearnerButton, { LearnerLink } from '../LearnerButton';
import { errorPanel, errorText, learningPage } from '../pageStyles';

export function DayError({ message, onRetry }: { message: string; onRetry: () => void }) {
  const { paths } = useLearnerDoor();
  return (
    <main className={learningPage}>
      <Link className="mb-[0.5rem] inline-flex min-h-[2.75rem] items-center text-[0.85rem] text-foreground no-underline hover:underline" to={paths.list}>← Meus treinamentos</Link>
      <div className={errorPanel} role="alert">
        <p className={errorText}>{message || 'Não foi possível carregar este dia.'}</p>
        <div className="flex flex-wrap justify-center gap-[0.5rem]">
          <LearnerButton onClick={onRetry}>Tentar novamente</LearnerButton>
          <LearnerLink to={paths.list} variant="quiet">Voltar aos treinamentos</LearnerLink>
        </div>
      </div>
    </main>
  );
}
