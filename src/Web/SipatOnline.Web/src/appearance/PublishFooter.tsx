import { Button } from '@/components/ui/button';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { cn } from '@/lib/utils';

/** The end of a look being edited, on the two pages that publish one: what happened, what is pending, saving and discarding. */
export default function PublishFooter({ error, notice, changed, publishedText, saveText, busy, reading, invalid = false, onDiscard }: {
  error: string; notice: string; changed: boolean; publishedText: string; saveText: string;
  busy: boolean; reading: boolean; invalid?: boolean; onDiscard: () => void;
}) {
  const working = busy || reading;
  return (
    <div className="grid gap-3">
      <ErrorNote>{error}</ErrorNote>
      <DoneNote>{notice}</DoneNote>
      <p className={cn('m-0 inline-flex items-center gap-2 text-sm text-muted-foreground', changed && 'text-warning')} role="status">
        <span aria-hidden="true">{changed ? '●' : '✓'}</span>
        {changed ? 'Alterações não publicadas' : publishedText}
      </p>
      {changed && (
        <div className="flex flex-wrap gap-2">
          <Button data-write aria-busy={working} disabled={working || invalid} type="submit">
            {busy ? 'Salvando...' : reading ? 'Lendo arquivo...' : saveText}
          </Button>
          <Button data-write disabled={working} onClick={onDiscard} variant="outline">Descartar alterações</Button>
        </div>
      )}
    </div>
  );
}
