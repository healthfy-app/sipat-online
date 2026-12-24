import { Link } from 'react-router-dom';
import LearnerButton, { LearnerLink } from '../LearnerButton';

export function DayError({ message, onRetry }: { message: string; onRetry: () => void }) {
  return (
    <main className="learning-page">
      <Link className="mb-[0.5rem] inline-flex min-h-[2.75rem] items-center text-[0.85rem] text-[var(--ink)] no-underline hover:underline" to="/learning">← Meus treinamentos</Link>
      <div className="learning-state learning-error" role="alert">
        <p>{message || 'Não foi possível carregar este dia.'}</p>
        <div className="learning-state-actions">
          <LearnerButton onClick={onRetry}>Tentar novamente</LearnerButton>
          <LearnerLink to="/learning" variant="quiet">Voltar aos treinamentos</LearnerLink>
        </div>
      </div>
    </main>
  );
}
