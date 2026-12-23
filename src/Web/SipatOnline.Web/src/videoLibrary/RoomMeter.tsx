import { formatBytes } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';

/** How much of the company's room for videos is taken. */
export default function RoomMeter({ usedBytes, quotaBytes }: { usedBytes: number; quotaBytes: number }) {
  const used = usedBytes / quotaBytes;
  return (
    <footer aria-label="Espaço usado" className="grid max-w-[14rem] gap-1.5">
      <div aria-hidden="true" className="h-1 overflow-hidden rounded-full bg-muted">
        <div className={cn('h-full rounded-full transition-[width] duration-500', used > 0.9 ? 'bg-destructive' : 'bg-primary/60')} style={{ width: `${Math.min(100, Math.max(used > 0 ? 2 : 0, used * 100))}%` }} />
      </div>
      <p className={cn('m-0 text-xs tabular-nums', used > 0.9 ? 'font-semibold text-destructive' : 'text-muted-foreground')}>{formatBytes(usedBytes)} de {formatBytes(quotaBytes)}</p>
    </footer>
  );
}
