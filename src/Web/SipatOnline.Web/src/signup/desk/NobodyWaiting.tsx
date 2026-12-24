import { EmptyState } from '@/components/ui/page';
import BlankBadge from '@/signup/badge/BlankBadge';

/** An empty line: nobody found by the search, or nobody waiting at all. */
export function NobodyWaiting({ searched, color }: { searched: boolean; color: string | null }) {
  return searched
    ? <EmptyState description="Tente outro nome ou matrícula." title="Ninguém encontrado" />
    : <div className="overflow-clip rounded-lg border border-dashed border-border">
      <BlankBadge color={color} />
      <EmptyState className="border-0 pt-4" description="Quem se cadastrar pela tela de login ou por um link aparece aqui, sem precisar recarregar a página." title="Ninguém esperando" />
    </div>;
}
