import { RotateCcw } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { cancelUpload, retryUpload, type UploadItem } from '@/videoUploads/uploadQueue';
import { sendingTile } from './videoTile';

/** A video on its way: how far it is, or what went wrong with a way to try again. */
export default function SendingCard({ item }: { item: UploadItem }) {
  const failed = item.status === 'failed';
  const percent = item.totalBytes > 0 ? Math.round((item.sentBytes / item.totalBytes) * 100) : 0;
  return <article className="grid gap-2.5">
    <div className={cn(sendingTile, failed && 'bg-destructive-soft text-destructive')}>
      {failed
        ? <p className="m-0 px-4 text-center text-sm font-medium">{item.error ?? 'O envio não terminou.'}</p>
        : <span className="text-2xl font-semibold tabular-nums">{percent}%</span>}
      {!failed && <div aria-hidden="true" className="absolute inset-x-0 bottom-0 h-1 bg-white/15"><div className="h-full bg-white transition-[width] duration-300" style={{ width: `${percent}%` }} /></div>}
    </div>
    <div className="flex items-center gap-2 px-1">
      <strong className="min-w-0 flex-1 truncate text-[0.9375rem] font-semibold" data-no-translate>{item.title}</strong>
      {failed
        ? <Button data-write onClick={() => retryUpload(item.id)} size="sm" variant="outline"><RotateCcw /> Tentar de novo</Button>
        : <Button aria-label={`Cancelar o envio de ${item.title}`} data-write onClick={() => cancelUpload(item.id)} size="sm" variant="ghost">Cancelar</Button>}
    </div>
    {!failed && <p className="m-0 -mt-1.5 px-1 text-xs text-muted-foreground" role="status">{item.status === 'paused' ? 'Envio pausado' : item.status === 'offline' ? 'Sem conexão, o envio continua quando voltar' : 'Enviando…'}</p>}
  </article>;
}
