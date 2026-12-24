import type { CommentMuted } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import LoadingState from '@/components/LoadingState';
import { commentTime } from '@/comments/commentText';

/** Who is silenced, each one with the way back. */
export function MutedPeople({ muted, onRelease }: { muted: CommentMuted[] | null; onRelease: (userId: string, name: string) => void }) {
  return <>
    <p className="m-0 text-sm text-muted-foreground">Quem está silenciado lê, mas não escreve nos comentários nem no chat.</p>
    {muted === null ? <LoadingState>Carregando...</LoadingState>
      : muted.length === 0 ? <EmptyState title="Ninguém está silenciado" />
        : <ul className="m-0 grid list-none divide-y divide-border overflow-hidden rounded-lg bg-card p-0 shadow-card">
          {muted.map(person => <li className="flex items-center gap-3 px-4 py-3" key={person.userId}>
            <span className="grid min-w-0 flex-1">
              <strong className="truncate text-sm" data-no-translate="name">{person.name}</strong>
              <span className="text-xs text-muted-foreground">Silenciado {commentTime(person.mutedAt)}</span>
            </span>
            <Button onClick={() => onRelease(person.userId, person.name)} size="sm" variant="outline">Liberar</Button>
          </li>)}
        </ul>}
  </>;
}
