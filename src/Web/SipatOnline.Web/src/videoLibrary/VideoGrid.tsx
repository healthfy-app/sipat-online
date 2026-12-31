import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';
import type { UploadItem } from '@/videoUploads/uploadQueue';
import type { Choice } from './AssociateVideosDialog';
import type { CaptionActions } from './captionActions';
import type { LibraryItem } from './libraryItem';
import SendingCard from './SendingCard';
import VideoCard from './VideoCard';

/** What the cards do; who has no assuntos or subtitles to decide (a company) leaves them out. */
export interface VideoCardActions {
  check: (videoId: string, checked: boolean) => void;
  play: (videoId: string) => void;
  remove: (item: LibraryItem) => void;
  rename: (item: LibraryItem, title: string) => void;
  thumbnail: (item: LibraryItem, image: File | null) => void;
  uses: (videoId: string) => void;
  associate?: (videoId: string) => void;
  captionsFor?: (item: LibraryItem) => CaptionActions;
}

type Props = {
  sending: UploadItem[];
  items: LibraryItem[];
  selected: Set<string>;
  playing: string | null;
  videoCompanies: Map<string, string[]>;
  videoSubjects: Map<string, string[]>;
  companies: Choice[];
  subjects: Choice[];
  actions: VideoCardActions;
};

/** The cards: what this browser is sending first, then the videos of the page. */
export default function VideoGrid({ sending, items, selected, playing, videoCompanies, videoSubjects, companies, subjects, actions }: Props) {
  const companyNames = new Map(companies.map(item => [item.id, item.title]));
  const subjectNames = new Map(subjects.map(item => [item.id, item.title]));
  const { associate, captionsFor } = actions;

  return <ul aria-label="Vídeos" className={cn(
    // on a phone the one column is bounded too: left to its content, a card playing its video (1920 px wide by nature) stretched the whole page
    'm-0 grid list-none grid-cols-[minmax(0,1fr)] gap-x-6 gap-y-8 p-0 sm:grid-cols-[repeat(2,minmax(0,1fr))] lg:grid-cols-[repeat(3,minmax(0,1fr))]', cascade)}>
    {sending.map(item => <li className="min-w-0" key={item.id}><SendingCard item={item} /></li>)}
    {items.map(item => <li className="min-w-0" key={item.video.id}>
      <VideoCard captions={captionsFor?.(item)} checked={selected.has(item.video.id)} item={item}
        onAssociate={associate && (() => associate(item.video.id))} onCheck={checked => actions.check(item.video.id, checked)}
        onPlay={() => actions.play(item.video.id)} onRemove={() => actions.remove(item)} onRename={title => actions.rename(item, title)}
        onThumbnail={image => actions.thumbnail(item, image)} onUses={() => actions.uses(item.video.id)} playing={playing === item.video.id}
        privateTo={(videoCompanies.get(item.video.id) ?? []).map(id => companyNames.get(id) ?? 'empresa removida')}
        subjects={(videoSubjects.get(item.video.id) ?? []).flatMap(id => subjectNames.get(id) ?? [])} />
    </li>)}
  </ul>;
}
