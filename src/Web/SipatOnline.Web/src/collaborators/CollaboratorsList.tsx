import { Lock } from 'lucide-react';
import type { ComponentProps } from 'react';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import LoadingState from '@/components/LoadingState';
import CollaboratorsTable from './CollaboratorsTable';

/** The list itself: being read, with nobody at all, with nobody found, or the table. */
export function CollaboratorsList({ people, failed, visible, onAdd, ...table }: ComponentProps<typeof CollaboratorsTable> & {
  /** How many the company has on the list, before the search and the filters; null while being read. */
  people: number | null; failed: boolean;
  /** How many the search and the filters found. */
  visible: number; onAdd: () => void;
}) {
  const { readOnly } = table;
  return <>
    {people === null && <LoadingState>Carregando os colaboradores...</LoadingState>}
    {people === 0 && !failed && <EmptyState action={<Button onClick={onAdd} variant={readOnly ? 'outline' : 'default'}>{readOnly && <Lock />} Adicionar colaboradores</Button>} description="Adicione um a um ou importe uma planilha." title="Nenhum colaborador ainda." />}
    {people !== null && people > 0 && visible === 0 && <EmptyState description="Tente outro nome ou login, ou mude o filtro." title="Nenhum colaborador encontrado." />}
    {visible > 0 && <CollaboratorsTable {...table} />}
  </>;
}
