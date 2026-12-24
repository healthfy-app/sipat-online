import { Link } from 'react-router-dom';
import { Button, buttonVariants } from '@/components/ui/button';
import { ErrorNote } from '@/components/ui/note';
import { EmptyState, Page } from '@/components/ui/page';
import LoadingState from '@/components/LoadingState';

/** What stands in the place of the board: still coming, no catalog, no such training, or a ready one that left the list. */
export default function BuilderUnavailable({ waiting, noCatalog, missing, error, basePath, mine, onRetry }: {
  waiting: boolean; noCatalog: boolean; missing: boolean; error: string; basePath: string;
  /** Who is looking reaches only their units. */
  mine: boolean;
  onRetry: () => void;
}) {
  if (waiting) return <LoadingState>Carregando o treinamento...</LoadingState>;
  if (noCatalog) {
    return <Page><div className="grid justify-items-start gap-3">
      <ErrorNote>{error || 'Não foi possível carregar o catálogo.'}</ErrorNote>
      <Button onClick={onRetry} variant="outline">Tentar novamente</Button>
    </div></Page>;
  }

  if (missing) {
    return <Page><EmptyState action={<Link className={buttonVariants()} to={basePath}>Ver os treinamentos</Link>}
      description={mine ? 'Ele não existe mais, ou é de outra unidade.' : 'Ele não existe mais, ou o endereço está incompleto.'} title="Não encontrei este treinamento" /></Page>;
  }

  return <Page><EmptyState action={<Link className={buttonVariants()} to={basePath}>Ver os treinamentos</Link>}
    description="Ele saiu da lista de treinamentos prontos da sua empresa. Escolha outro." title="Este treinamento pronto não está mais disponível" /></Page>;
}
