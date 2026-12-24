import { cn } from '@/lib/utils';
import { maxVideoRows, type CatalogVideo, type Subject } from '@/sipatBuilder/model';
import { phoneSelect } from './phoneSelect';

/** The picker of one more video of the day on the phone, where nothing is dragged. */
export default function DayVideoSelect({ dayIndex, subject, videoIds, available, onVideos }: {
  dayIndex: number; subject: Subject | undefined; videoIds: string[]; available: CatalogVideo[]; onVideos: (videoIds: string[]) => void;
}) {
  return (
    <select aria-label={`Adicionar vídeo ao dia ${dayIndex + 1}`} className={cn('h-9 w-full rounded-md border border-dashed border-input bg-background px-2 text-sm text-muted-foreground min-[761px]:hidden', phoneSelect, 'max-[760px]:order-3')}
      onChange={event => {
        const value = event.target.value;
        if (value === 'all') onVideos([...videoIds, ...available.map(video => video.id)].slice(0, maxVideoRows));
        else if (value) onVideos([...videoIds, value]);
      }} value="">
      <option value="">Selecionar da Biblioteca</option>
      {subject && available.length > 1 && <option value="all">Todos os vídeos de {subject.title} ({available.length})</option>}
      {available.map(video => <option data-no-translate key={video.id} value={video.id}>{video.title}</option>)}
    </select>
  );
}
