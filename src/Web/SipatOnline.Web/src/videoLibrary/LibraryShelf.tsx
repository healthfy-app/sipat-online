import { EmptyState } from '@/components/ui/page';
import { Pagination } from '@/components/ui/pagination';
import type { UploadItem } from '@/videoUploads/uploadQueue';
import type { Choice } from './AssociateVideosDialog';
import LibrarySearch from './LibrarySearch';
import SelectionBar from './SelectionBar';
import type { useLibraryFilters } from './useLibraryFilters';
import type { useShownVideos } from './useShownVideos';
import type { useVideoSelection } from './useVideoSelection';
import VideoGrid, { type VideoCardActions } from './VideoGrid';

type Props = {
  company: boolean;
  busy: boolean;
  filters: ReturnType<typeof useLibraryFilters>;
  views: ReturnType<typeof useShownVideos>;
  selection: ReturnType<typeof useVideoSelection>;
  sending: UploadItem[];
  playing: string | null;
  companies: Choice[];
  subjects: Choice[];
  videoCompanies: Map<string, string[]>;
  videoSubjects: Map<string, string[]>;
  actions: Pick<VideoCardActions, 'play' | 'rename' | 'thumbnail' | 'uses' | 'captionsFor'>;
  onAssociate: (videoIds: string[]) => void;
  onCaption: (videoIds: string[]) => void;
};

/** The videos the library has: the search, what is picked, the cards of the page and the pages. */
export default function LibraryShelf({ company, busy, filters, views, selection, sending, playing, companies, subjects, videoCompanies, videoSubjects, actions, onAssociate, onCaption }: Props) {
  const { query, subjectFilter, narrowed, setParam, clear, setPage, size, setSize } = filters;
  const { all, shown, currentPage, onPage, onPageIds } = views;
  const { selected, setSelected, toggle, remove, removeSelected } = selection;

  return <>
    {all.length > 0 && <LibrarySearch company={company} narrowed={narrowed} onClear={clear} onParam={setParam}
      query={query} shown={shown.length} subjectFilter={subjectFilter} subjects={subjects} total={all.length} totalBytes={all.reduce((sum, item) => sum + (item.video.sizeBytes ?? 0), 0)} />}

    {shown.length > 0 && <SelectionBar busy={busy} company={company} onAssociate={() => onAssociate([...selected])} onCaption={() => onCaption([...selected])}
      onRemove={() => void removeSelected()} onSelect={setSelected} selected={selected} shownIds={onPageIds} />}

    {all.length > 0 && shown.length === 0 && <EmptyState description="Tente outro nome ou outro assunto." title="Nenhum vídeo encontrado." />}

    {(sending.length > 0 || shown.length > 0) && <VideoGrid companies={companies} items={onPage} playing={playing} selected={selected} sending={sending} subjects={subjects}
      videoCompanies={videoCompanies} videoSubjects={videoSubjects} actions={{
        ...actions, check: toggle, remove: item => void remove(item), associate: company ? undefined : videoId => onAssociate([videoId]),
      }} />}

    {shown.length > 0 && <Pagination label="Paginação dos vídeos" onPage={setPage} onSize={setSize} page={currentPage} size={size} total={shown.length} />}
  </>;
}
