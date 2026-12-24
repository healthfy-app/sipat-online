import { ArrowDown, ArrowUp, X } from 'lucide-react';
import ExtraBadge from '@/courseEditor/ExtraBadge';
import { isExtra } from '@/api';
import { cn } from '@/lib/utils';
import type { CatalogVideo } from '@/sipatBuilder/model';
import { videoTime } from '@/sipatBuilder/tray/VideoCard';

/** A video of the day, with its place among the videos; who changes the day moves it and takes it out. */
export default function DayVideoRow({ dayIndex, index, last, video, editable, onMove, onRemove }: {
  dayIndex: number; index: number; last: boolean; video: CatalogVideo | undefined; editable: boolean;
  onMove: (from: number, to: number) => void; onRemove: () => void;
}) {
  // out of the company's catalog: taken out of the library, or of an assunto outside its plan
  const title = video?.title ?? 'Vídeo indisponível para a empresa';
  return <li className="group/video flex items-center gap-1.5 rounded-lg bg-muted px-1.5 py-1.5 max-[760px]:px-2.5 max-[760px]:py-2" data-no-translate={video ? 'hints' : undefined}
    title={video ? `${title} · ${videoTime(video)}` : 'Este vídeo saiu da biblioteca ou é de um assunto fora do plano da empresa: o participante não consegue assistir. Troque por outro.'}>
    <span aria-hidden="true" className="grid size-5 shrink-0 place-items-center rounded-full bg-primary text-[0.6875rem] font-bold text-primary-foreground">{index + 1}</span>
    <span className="min-w-0 flex-1 text-[0.6875rem] leading-snug font-medium break-words short:line-clamp-2 max-[760px]:text-sm">{video ? <span data-no-translate>{title}</span> : title}{video && isExtra(video) && <> <ExtraBadge className="align-middle" /></>}</span>
    {video && <span className={cn('shrink-0 text-[0.6875rem] tabular-nums text-muted-foreground short:@max-[12rem]:hidden', editable && 'group-hover/video:hidden group-focus-within/video:hidden max-[640px]:hidden')}>{videoTime(video)}</span>}
    {editable && <span className="hidden shrink-0 items-center group-hover/video:flex group-focus-within/video:flex max-[640px]:flex">
      <button aria-label={`Subir ${title}`} className="grid size-6 min-h-0 place-items-center rounded border-0 bg-transparent p-0 text-muted-foreground hover:bg-card disabled:opacity-30 max-[640px]:size-8" disabled={index === 0} onClick={() => onMove(index, index - 1)} type="button"><ArrowUp className="size-3.5" /></button>
      <button aria-label={`Descer ${title}`} className="grid size-6 min-h-0 place-items-center rounded border-0 bg-transparent p-0 text-muted-foreground hover:bg-card disabled:opacity-30 max-[640px]:size-8" disabled={last} onClick={() => onMove(index, index + 1)} type="button"><ArrowDown className="size-3.5" /></button>
      <button aria-label={`Tirar ${title} do dia ${dayIndex + 1}`} className="grid size-6 min-h-0 place-items-center rounded border-0 bg-transparent p-0 text-muted-foreground hover:bg-card hover:text-destructive max-[640px]:size-8" onClick={onRemove} type="button"><X className="size-3.5" /></button>
    </span>}
  </li>;
}
