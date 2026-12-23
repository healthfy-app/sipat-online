import { Link } from 'react-router-dom';

export function DayError({ message, onRetry }: { message: string; onRetry: () => void }) {
  return (
    <main className="learning-page">
      <Link className="learning-back-to-courses" to="/learning">← Meus treinamentos</Link>
      <div className="learning-state learning-error" role="alert">
        <p>{message || 'Não foi possível carregar este dia.'}</p>
        <div className="learning-state-actions">
          <button className="button button-secondary" onClick={onRetry} type="button">
            Tentar novamente
          </button>
          <Link className="button button-quiet" to="/learning">Voltar aos treinamentos</Link>
        </div>
      </div>
    </main>
  );
}
