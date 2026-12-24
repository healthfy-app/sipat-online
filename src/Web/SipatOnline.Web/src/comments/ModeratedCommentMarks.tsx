import { Archive, EyeOff, Flag, Trash2 } from 'lucide-react';
import type { ModeratedComment } from '@/api';
import { kindName } from '@/chat/reportKinds';
import { Badge } from '@/components/ui/badge';

/** What happened to a comment: what it was reported for, hidden, removed, kept as evidence. */
export function ModeratedCommentMarks({ item }: { item: ModeratedComment }) {
  if (!(item.reports.length > 0 || item.hidden || item.removed || (item.preserved && item.removed))) return null;
  return (
    <p className="m-0 flex flex-wrap gap-1.5">
      {[...new Set(item.reports)].map(kind => {
        const count = item.reports.filter(other => other === kind).length;
        return <Badge key={kind} variant="warning"><Flag aria-hidden="true" />{kindName(kind)}{count > 1 && ` (${count})`}</Badge>;
      })}
      {item.hidden && !item.removed && <Badge variant="destructive"><EyeOff aria-hidden="true" />Oculto até a decisão</Badge>}
      {item.removed && <Badge variant="neutral"><Trash2 aria-hidden="true" />{item.removedBy === null ? 'Apagado pela própria pessoa' : `Removido por ${item.removedBy}`}</Badge>}
      {item.preserved && item.removed && <Badge variant="outline"><Archive aria-hidden="true" />Guardado como prova</Badge>}
    </p>
  );
}
