import { ChevronDown, Layers, Play, Plus } from 'lucide-react';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { maxVideoRows, type CatalogVideo, type Subject } from '@/sipatBuilder/model';
import { videoTime } from '@/sipatBuilder/tray/VideoCard';

/** The menu of one more video of the day on the computer. */
export default function DayVideoMenu({ dayIndex, subject, videoIds, available, onVideos }: {
  dayIndex: number; subject: Subject | undefined; videoIds: string[]; available: CatalogVideo[]; onVideos: (videoIds: string[]) => void;
}) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <button aria-label={`Escolher vídeo para o dia ${dayIndex + 1}`} className="m-0 flex min-h-9 w-full cursor-pointer items-center gap-1.5 rounded-md border border-input bg-background px-2.5 short:min-h-8 short:w-auto short:min-w-0 short:flex-1 short:basis-0 text-[0.8125rem] font-semibold text-foreground transition-colors hover:border-primary hover:bg-accent data-[state=open]:border-primary data-[state=open]:bg-accent max-[760px]:hidden" type="button">
          <Plus aria-hidden="true" className="size-4 text-primary" />
          <span className="min-w-0 flex-1 truncate text-left">Adicionar<span className="short:@max-[12rem]:hidden"> vídeo</span></span>
          <span className="shrink-0 rounded-full bg-muted px-1.5 text-[0.6875rem] font-semibold tabular-nums text-muted-foreground @max-[13rem]:hidden">{available.length}</span>
          <ChevronDown aria-hidden="true" className="size-4 shrink-0 text-muted-foreground short:@max-[14rem]:hidden" />
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="max-h-80 w-(--radix-dropdown-menu-trigger-width) min-w-64 overflow-y-auto">
        <DropdownMenuLabel>{subject ? <span data-no-translate>{subject.title}</span> : 'Biblioteca'}</DropdownMenuLabel>
        {subject && available.length > 1 && <>
          <DropdownMenuItem onSelect={() => onVideos([...videoIds, ...available.map(video => video.id)].slice(0, maxVideoRows))}>
            <Layers aria-hidden="true" /> <span className="font-semibold">Todos os {available.length} vídeos</span>
          </DropdownMenuItem>
          <DropdownMenuSeparator />
        </>}
        {available.map(video => <DropdownMenuItem key={video.id} onSelect={() => onVideos([...videoIds, video.id])}>
          <Play aria-hidden="true" />
          <span className="min-w-0 flex-1 truncate" data-no-translate title={video.title}>{video.title}</span>
          <span className="shrink-0 text-xs tabular-nums text-muted-foreground">{videoTime(video)}</span>
        </DropdownMenuItem>)}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
