import type { PlanLock } from '@/plans/offers';
import DayLockedRows from './DayLockedRows';
import DaySendRow from './DaySendRow';
import DayVideoMenu from './DayVideoMenu';
import DayVideoSelect from './DayVideoSelect';
import { maxVideoRows, type Catalog, type Subject } from '@/sipatBuilder/model';

/** What can be added at the end of a day: a video of the library, one sent from the computer, or what the plan locks. */
export default function DayAdding({ dayIndex, subject, catalog, videoIds, usedIn, editable, onVideos, onSend, arriving, held, lacks, onLocked }: {
  dayIndex: number; subject: Subject | undefined; catalog: Catalog; videoIds: string[]; usedIn?: Map<string, string>; editable: boolean;
  onVideos?: (videoIds: string[]) => void; onSend?: (files: File[]) => void; arriving: { id: string; title: string; status: string }[];
  held: boolean; lacks?: { videos: boolean; games: boolean }; onLocked?: (lock: PlanLock) => void;
}) {
  const full = videoIds.length >= maxVideoRows;
  // the subject of the day filters the picker: only its videos are offered
  const available = editable ? [...catalog.videos.values()].filter(video => !videoIds.includes(video.id) && !usedIn?.has(video.id) && (!subject || subject.videoIds.includes(video.id))).sort((a, b) => a.title.localeCompare(b.title, 'pt-BR')) : [];
  const videoPicker = editable && !full && available.length > 0 && <DayVideoSelect available={available} dayIndex={dayIndex} onVideos={onVideos!} subject={subject} videoIds={videoIds} />;
  const videoMenu = editable && !full && available.length > 0 && <DayVideoMenu available={available} dayIndex={dayIndex} onVideos={onVideos!} subject={subject} videoIds={videoIds} />;
  const sendRow = <DaySendRow arriving={arriving} dayIndex={dayIndex} full={full} onSend={onSend} />;
  // a low window has the two side by side, the sending by its icon
  const addRow = <div className="grid grid-cols-[minmax(0,1fr)] gap-2 empty:hidden short:flex short:flex-wrap short:gap-1 max-[760px]:contents">{videoMenu}{sendRow}</div>;
  const lockedRows = onLocked && <DayLockedRows held={held} lacks={lacks} onLocked={onLocked} />;

  return <>
    {videoPicker}
    {addRow}
    {lockedRows}
  </>;
}
