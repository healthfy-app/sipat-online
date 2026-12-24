import { Badge } from '@/components/ui/badge';

/** Active is the normal case and stays quiet; only an inactive person stands out. */
export default function ActiveStatus({ isActive }: { isActive: boolean }) {
  return isActive
    ? <span className="inline-flex items-center gap-1.5 text-sm text-muted-foreground"><span aria-hidden="true" className="size-1.5 rounded-full bg-success" />Ativo</span>
    : <Badge variant="warning">Inativo</Badge>;
}
