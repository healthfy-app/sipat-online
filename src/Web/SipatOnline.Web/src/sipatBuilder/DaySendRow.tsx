import { CloudUpload } from 'lucide-react';

/** Sending videos straight to the day, and the ones on their way to it. */
export default function DaySendRow({ dayIndex, full, arriving, onSend }: {
  dayIndex: number; full: boolean; arriving: { id: string; title: string; status: string }[]; onSend?: (files: File[]) => void;
}) {
  return <>
    {onSend && !full && <label className="m-0 flex min-h-9 cursor-pointer items-center justify-center short:min-h-8 gap-1.5 relative rounded-md border border-dashed border-input px-2 text-[0.8125rem] font-semibold text-primary transition-colors hover:border-primary hover:bg-accent focus-within:border-primary max-[760px]:order-3 max-[760px]:min-h-12" title="Enviar vídeo">
      <CloudUpload aria-hidden="true" className="size-4" /> <span className="short:sr-only">Enviar vídeo</span>
      <input accept="video/mp4,video/webm,.mp4,.webm" aria-label={`Enviar vídeo para o dia ${dayIndex + 1}`} className="sr-only" multiple
        onChange={event => { const files = Array.from(event.target.files ?? []); event.target.value = ''; if (files.length > 0) onSend(files); }} type="file" />
    </label>}
    {arriving.length > 0 && <ul aria-label={`Vídeos a caminho do dia ${dayIndex + 1}`} className="m-0 grid list-none gap-1 p-0 short:basis-full max-[760px]:order-3">
      {arriving.map(item => <li className="flex items-center gap-2 rounded-lg border border-dashed border-primary/40 bg-accent/40 px-2 py-1.5" key={item.id}>
        <span aria-hidden="true" className="size-2 shrink-0 animate-pulse rounded-full bg-primary motion-reduce:animate-none" />
        <span className="min-w-0 flex-1 truncate text-xs font-medium" data-no-translate title={item.title}>{item.title}</span>
        <span className="shrink-0 text-[0.6875rem] text-muted-foreground">{item.status}</span>
      </li>)}
    </ul>}
  </>;
}
