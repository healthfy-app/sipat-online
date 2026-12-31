import { useState } from 'react';
import { Page } from '@/components/ui/page';
import { useDrill } from '@/drill/useDrill';
import { useBriefly } from '@/lib/useBriefly';
import LoadingState from '@/components/LoadingState';
import { usePlan } from '@/plans/PlanContext';
import { isActive, useUploadQueue } from '@/videoUploads/uploadQueue';
import CaptionsPanel from './CaptionsPanel';
import LibraryDialogs from './LibraryDialogs';
import LibraryIntro from './LibraryIntro';
import { libraryRights } from './libraryRights';
import LibraryShelf from './LibraryShelf';
import LibraryUpload from './LibraryUpload';
import RoomMeter from './RoomMeter';
import SampleVideos from './SampleVideos';
import { useCaptionActions } from './useCaptionActions';
import { useLibraryActions } from './useLibraryActions';
import { useLibraryFilters } from './useLibraryFilters';
import { useLibraryVideos } from './useLibraryVideos';
import { useShownVideos } from './useShownVideos';
import { useVideoSelection } from './useVideoSelection';
import UsesDrill from './uses/UsesDrill';
import { usesStep } from './uses/usesStep';

/** How long a success notice stays before it leaves on its own. */
const noticeFor = 6000;

/**
 * The videos, one page for both: the platform's library, for the operation, and a company's own videos (`company`),
 * for its administrator. One thing on top: the place to drop them (nothing to fill in before sending, the name comes
 * from the file). Below, the videos as cards: watch on click, the rest behind "⋯". A company's page shows the room it
 * has; the operation's adds what is only its to decide — the assuntos of a video and which companies see it.
 */
export default function VideoLibraryPage({ company = false }: { company?: boolean }) {
  const filters = useLibraryFilters();
  const { query, subjectFilter, page, size } = filters;
  // the videos whose assuntos and companies are being set (one from its menu, or the selection)
  const [associating, setAssociating] = useState<string[] | null>(null);
  // the video playing, in its own card (one at a time)
  const [playing, setPlaying] = useState<string | null>(null);
  const [addingLink, setAddingLink] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useBriefly('', noticeFor);
  const queue = useUploadQueue();
  const plan = usePlan();
  const drill = useDrill();

  const library = useLibraryVideos(company, setError);
  const { items, room, subjects, videoSubjects, companies, videoCompanies, load } = library;

  const views = useShownVideos({ items, queue, videoSubjects, query, subjectFilter, page, size });
  const { all, currentPage, onPageIds } = views;
  // a video whose card left the screen stops: coming back to its page does not start it again
  if (playing && items && !onPageIds.includes(playing)) setPlaying(null);

  const { tasting, canSend, needsTerms, outOfPlan } = libraryRights(company, plan, room);
  const sending = queue.items.filter(item => isActive(item.status) || item.status === 'failed');

  const { send, agree, rename, changeThumbnail } = useLibraryActions({ company, tasting, onUpgrade: () => plan.ask('videos'), load, setError, setNotice });
  const { captionsAsked, caption, actionsFor } = useCaptionActions({ all, setError, setNotice, setBusy });
  const selection = useVideoSelection({ all, shownIds: onPageIds, listKeys: [query, subjectFilter, currentPage, size], company, load, setError, setNotice, setBusy });

  if ((!items && !error) || (company && !plan.settled)) return <LoadingState>Carregando os vídeos...</LoadingState>;

  const addLink = () => { setError(''); setAddingLink(true); };

  return <Page>
    <LibraryIntro company={company} error={error} hasVideos={all.length > 0} notice={notice} outOfPlan={outOfPlan} tasting={tasting} />

    <LibraryUpload canSend={canSend} compact={sending.length > 0 || all.length > 0} company={company} needsTerms={needsTerms} onAddLink={addLink} onAgree={() => void agree()} onFiles={send} />

    {tasting && all.length === 0 && <SampleVideos onOpen={() => plan.ask('videos')} />}

    {!company && all.length > 0 && <CaptionsPanel refresh={captionsAsked} />}

    <LibraryShelf actions={{
      play: setPlaying, rename: (item, title) => void rename(item, title), thumbnail: (item, image) => void changeThumbnail(item, image), uses: videoId => drill.open(usesStep(videoId)),
      captionsFor: company ? undefined : actionsFor,
    }} busy={busy} companies={companies} company={company} filters={filters} onAssociate={setAssociating} onCaption={ids => void caption(ids)}
      playing={playing} selection={selection} sending={sending} subjects={subjects} videoCompanies={videoCompanies} videoSubjects={videoSubjects} views={views} />

    {company && room?.canSend && <RoomMeter quotaBytes={room.quotaBytes} usedBytes={room.usedBytes} />}

    <UsesDrill company={company} drill={drill} items={all} />

    <LibraryDialogs addingLink={addingLink} associating={associating} company={company} library={library} onAssociated={() => selection.setSelected(new Set())}
      onNotice={setNotice} setAddingLink={setAddingLink} setAssociating={setAssociating} />
  </Page>;
}
