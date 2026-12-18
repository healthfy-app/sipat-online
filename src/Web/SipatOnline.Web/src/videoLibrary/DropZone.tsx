import { CloudUpload } from 'lucide-react';
import { useRef, useState, type DragEvent } from 'react';
import { cn } from '@/lib/utils';

/** The one thing on top of the page: drop the files, or pick them. With videos on the page it is a slim strip. */
export default function DropZone({ onFiles, compact = false }: { onFiles: (files: FileList | File[] | null) => void; compact?: boolean }) {
  const [over, setOver] = useState(false);
  const depth = useRef(0);
  const drop = (event: DragEvent<HTMLLabelElement>) => {
    event.preventDefault();
    depth.current = 0;
    setOver(false);
    onFiles(event.dataTransfer.files);
  };
  return <label
    data-write
    className={cn('m-0 cursor-pointer border-dashed transition-[border-color,background-color,padding] duration-200 focus-within:border-primary',
      compact ? 'flex items-center gap-3 rounded-2xl border px-4 py-3 text-left' : 'grid justify-items-center gap-2 rounded-3xl border-2 px-6 py-12 text-center',
      over ? 'border-primary bg-accent' : 'border-border bg-card hover:border-primary/60')}
    onDragEnter={event => { event.preventDefault(); depth.current += 1; setOver(true); }}
    onDragLeave={() => { depth.current -= 1; if (depth.current <= 0) setOver(false); }}
    onDragOver={event => event.preventDefault()}
    onDrop={drop}>
    <CloudUpload aria-hidden="true" className={cn('shrink-0 transition-colors', compact ? 'size-5' : 'size-8', over ? 'text-primary' : 'text-muted-foreground')} />
    {compact
      ? <span className="min-w-0 flex-1 text-sm text-muted-foreground"><strong className="font-semibold text-foreground">{over ? 'Pode soltar' : 'Enviar mais vídeos'}</strong> · arraste aqui ou <span className="font-semibold text-primary underline-offset-2 hover:underline">escolha do computador</span></span>
      : <>
        <strong className="text-lg font-semibold tracking-tight">{over ? 'Pode soltar' : 'Arraste seus vídeos aqui'}</strong>
        <span className="text-sm text-muted-foreground">ou <span className="font-semibold text-primary underline-offset-2 hover:underline">escolha do computador</span> · MP4 ou WebM, até 2 GB cada</span>
      </>}
    <input accept="video/mp4,video/webm,.mp4,.webm" aria-label="Enviar vídeos" data-write className="sr-only" multiple onChange={event => { onFiles(event.target.files); event.target.value = ''; }} type="file" />
  </label>;
}
