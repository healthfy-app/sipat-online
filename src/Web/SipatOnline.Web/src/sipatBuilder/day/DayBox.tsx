import { cn } from '@/lib/utils';
import type { PlanLock } from '@/plans/offers';
import DayAdding from './DayAdding';
import DayContent from './DayContent';
import { useDayDrop } from '@/sipatBuilder/board/dayDrop';
import DayDropBadge from '@/sipatBuilder/board/DayDropBadge';
import DaySubject from './DaySubject';
import DaySubjectChooser from './DaySubjectChooser';
import EmptyDayMark from '@/sipatBuilder/board/EmptyDayMark';
import type { Catalog, Subject } from '@/sipatBuilder/model';

/**
 * One day, whole: the subject dropped on it (a label and a shortcut), its videos and its games, each game between
 * the videos where the participant gets it. With a plan that personalizes the grid the videos are the operator's:
 * videos are dropped or picked one by one, reordered and removed right here.
 */
export default function DayBox({ dayIndex, subject, themes, catalog, videoIds, games, onChoose, onClear, onVideos, onMoveGame, onRemoveGame, onOpenGame, canEditThemes = true, canCustomizeGrid = false, locked = false, onSend, arriving = [], usedIn, held = false, lacks, onLocked }: {
  /** The plan takes the day as it comes: what would change it is there, with a lock. */
  held?: boolean;
  lacks?: { videos: boolean; games: boolean };
  onLocked?: (lock: PlanLock) => void;
  /** Moves a game one step among the day's videos and games; with it the game rows get their arrows and x. */
  onMoveGame?: (gameId: string, delta: -1 | 1) => void;
  onRemoveGame?: (gameId: string) => void;
  /** Opens a game of the day (to see or edit its texts). */
  onOpenGame?: (gameId: string) => void;
  /** Sends videos to this day: they join the company's videos and come onto the day when ready. */
  onSend?: (files: File[]) => void;
  /** The videos on their way to this day: sending, or being prepared. */
  arriving?: { id: string; title: string; status: string }[];
  /** The day came from a ready SIPAT: its videos are shown as they are, nothing to pick or change. */
  locked?: boolean;
  dayIndex: number; subject: Subject | undefined; themes: Subject[]; catalog: Catalog; videoIds: string[];
  /** The day's games and after how many of its videos each one opens (0: before the first), from `placedGames`. */
  games: { id: string; afterVideo: number }[];
  onChoose: (title: string) => void; onClear: () => void; canEditThemes?: boolean;
  canCustomizeGrid?: boolean;
  /** The new list of videos of the day; only with canCustomizeGrid. */
  onVideos?: (videoIds: string[]) => void;
  /** Where each video of the training already is ("Dia 1"): a video is in one day only. */
  usedIn?: Map<string, string>;
}) {
  const { setNodeRef, isOver, dragged, preview } = useDayDrop(dayIndex, { videoIds, games, usedIn });
  const editable = canCustomizeGrid && !!onVideos && !locked;
  // a day with only games (its videos taken out) still shows them, where the participant gets them
  const empty = !subject && videoIds.length === 0 && arriving.length === 0 && games.length === 0;
  const gamesEditable = !!onMoveGame && !locked;
  // on the phone the day card is the frame: no box inside the box, the chooser under the subject, then the videos and games
  const frame = cn('@container relative grid grid-cols-[minmax(0,1fr)] content-start gap-2 rounded-[0.875rem] border p-1.5 min-[761px]:flex min-[761px]:grow min-[761px]:flex-col short:gap-1.5 transition-[border-color,background-color,box-shadow] duration-150',
    isOver ? 'border-primary bg-accent ring-2 ring-primary/40' : dragged ? 'border-dashed border-primary/60 bg-accent/30' : 'border-border bg-card',
    'max-[760px]:min-h-0 max-[760px]:content-start max-[760px]:justify-stretch max-[760px]:gap-3 max-[760px]:rounded-none max-[760px]:border-0 max-[760px]:bg-transparent max-[760px]:p-0 max-[760px]:text-left max-[760px]:ring-0');
  const dropBadge = dragged && <DayDropBadge isOver={isOver} preview={preview} subject={dragged.subject} />;
  // personalized grid: the assunto only narrows "+ Adicionar vídeo"; on the computer the list above does that, so it shows on the phone only
  const chooser = !locked && <DaySubjectChooser dayIndex={dayIndex} editable={editable} empty={empty} onChoose={onChoose} subject={subject} themes={themes} />;
  const adding = <DayAdding arriving={arriving} catalog={catalog} dayIndex={dayIndex} editable={editable} held={held} lacks={lacks} onLocked={onLocked} onSend={onSend} onVideos={onVideos}
    subject={subject} usedIn={usedIn} videoIds={videoIds} />;

  if (empty) {
    return <div className={cn(frame, 'min-h-40 place-content-center min-[761px]:justify-center border-dashed text-center')} ref={setNodeRef}>
      {dropBadge}
      <EmptyDayMark editable={editable} locked={locked} />
      {chooser}
      {adding}
    </div>;
  }
  return <div className={frame} ref={setNodeRef}>
    {dropBadge}
    {chooser}
    {!locked && <DaySubject canEditThemes={canEditThemes} dayIndex={dayIndex} editable={editable} onClear={onClear} subject={subject} />}

    <DayContent catalog={catalog} dayIndex={dayIndex} editable={editable} games={games} gamesEditable={gamesEditable} onMoveGame={onMoveGame} onOpenGame={onOpenGame}
      onRemoveGame={onRemoveGame} onVideos={onVideos} videoIds={videoIds} />
    {adding}
  </div>;
}
