import { Check, Pause, Play, RotateCw, X } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { percent, statusText } from './trayView';
import { cancelUpload, checkVideoFile, isActive, pauseUpload, resumeUpload, retryUpload, type UploadItem } from './uploadQueue';

/** One video of the queue: its name, where it is, its bar and what can be done with it. */
export default function UploadRow({ item }: { item: UploadItem }) {
  return (
    <li className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-2 gap-y-1.5 border-b border-border/70 py-2.5 pr-2 pl-4 last:border-b-0">
      <div className="grid min-w-0 gap-0.5">
        <span className="truncate text-[0.8125rem] font-medium" data-no-translate title={item.file.name}>{item.title}</span>
        <span className={cn(
          'truncate text-xs tabular-nums',
          item.status === 'failed' ? 'font-medium text-destructive'
            : item.status === 'done' ? 'text-primary'
              : item.status === 'retrying' || item.status === 'offline' ? 'text-warning'
                : 'text-muted-foreground',
        )} title={statusText(item)}>
          {statusText(item)}
        </span>
      </div>
      <ItemActions item={item} />
      {isActive(item.status) && item.status !== 'waiting' && (
        <div aria-hidden="true" className="col-span-2 mr-2 h-1 overflow-hidden rounded-full bg-border/60">
          <div className={cn(
            'h-full rounded-full transition-[width] duration-300 ease-out',
            item.status === 'paused' || item.status === 'retrying' || item.status === 'offline' ? 'bg-signal' : 'bg-primary',
            (item.status === 'finishing' || item.status === 'preparing') && 'animate-pulse',
          )} style={{ width: `${item.status === 'preparing' ? Math.max(percent(item), 3) : percent(item)}%` }} />
        </div>
      )}
    </li>
  );
}

function ItemActions({ item }: { item: UploadItem }) {
  const touch = 'max-[640px]:size-10';
  if (item.status === 'done') {
    return <Check aria-label="Enviado" className="mr-2 size-4 text-primary" role="img" />;
  }
  if (isActive(item.status)) {
    return (
      <div className="flex">
        {item.status === 'paused' ? (
          <Button aria-label={`Continuar envio de ${item.title}`} className={touch} onClick={() => resumeUpload(item.id)} size="icon-sm" variant="ghost">
            <Play />
          </Button>
        ) : item.status !== 'waiting' && item.status !== 'finishing' && (
          <Button aria-label={`Pausar envio de ${item.title}`} className={touch} onClick={() => pauseUpload(item.id)} size="icon-sm" variant="ghost">
            <Pause />
          </Button>
        )}
        {item.status !== 'finishing' && (
          <Button aria-label={`Cancelar envio de ${item.title}`} className={touch} onClick={() => cancelUpload(item.id)} size="icon-sm" variant="ghost">
            <X />
          </Button>
        )}
      </div>
    );
  }
  return checkVideoFile(item.file) === null ? (
    <Button aria-label={`Tentar de novo ${item.title}`} className={touch} onClick={() => retryUpload(item.id)} size="icon-sm" variant="ghost">
      <RotateCw />
    </Button>
  ) : <span />;
}
