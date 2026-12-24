import { DndContext, DragOverlay } from '@dnd-kit/core';
import { useMemo, useState } from 'react';
import type { GameModule } from '@/api';
import { opsCard } from '@/components/ui/card';
import { cn } from '@/lib/utils';
import LockedTray from '@/plans/LockedTray';
import type { PlanLock } from '@/plans/offers';
import AddDayColumn from './AddDayColumn';
import BoardCell from './BoardCell';
import BoardGameDialog from './BoardGameDialog';
import { boardLayout, boardThemes, boardWord } from './boardModel';
import BoardTray from '@/sipatBuilder/tray/BoardTray';
import { filled } from './boardCells';
import { useDayDraws } from '@/sipatBuilder/day/dayDraws';
import DayBox from '@/sipatBuilder/day/DayBox';
import DayHead from '@/sipatBuilder/day/DayHead';
import DayTime from '@/sipatBuilder/day/DayTime';
import { dragAnnouncements } from './dragAnnouncements';
import DragPreview from './DragPreview';
import EmptyDays, { weekDays } from './EmptyDays';
import { followPointer } from './followPointer';
import { maxDays, moveGame, placedGames, removeGame, themeOfDay, type Catalog, type DaySlots } from '@/sipatBuilder/model';
import { placesOf } from '@/sipatBuilder/placesOf';
import { useBoardDrag } from './useBoardDrag';
import { useGridDays } from '@/sipatBuilder/useGridDays';

/**
 * The planner board: one column per day, and each day is one box. A theme is dragged into the box and brings its
 * videos and games; the box only shows them. Changing the content of a day is done in the theme editor. A last
 * column adds a day.
 */
export default function BuilderGrid({ days, catalog, onChange, onRemoveDay, issues, onUpload, onSendToDay, onEdit, arriving, onGamesChanged, canEditThemes = true, canCustomizeGrid = false, locked = false, readOnly = false, undated = false, template = false, held = false, opensByDay = false, lacks, onLocked, onBuild, onMore, moreDisabled, drawsOf }: {
  /** A saved training, whose days show the draws set ahead on them (where the company has the draw on). */ drawsOf?: string;
  /** Opens this training in the video editor, from "Mais opções" in the list of videos. */ onMore?: () => void; moreDisabled?: boolean;
  /** Each day opens to the participants on its own date: its column says whether it has. */
  opensByDay?: boolean;
  /** Opens the board to be built as a demonstration, on a plan that holds it. */
  onBuild?: () => void;
  /** The plan takes the days as they come: everything that changes them is there, with a lock. */
  held?: boolean;
  /** What the plan does not have for a day; each shows with a lock where it would be. */
  lacks?: { videos: boolean; games: boolean };
  /** Offers the upgrade that has what was clicked. */
  onLocked?: (lock: PlanLock) => void;
  /** A game was edited or duplicated from the board: the page reads the catalog again (and says what happened). */
  onGamesChanged?: (message: string) => Promise<void> | void;
  /** A template of the operation: its games are the operation's own, edited as they are. */
  template?: boolean;
  /** A template: its days carry no date (they are "Dia 1, Dia 2…"); the dates come when a company makes its training from it. */
  undated?: boolean;
  /** Opens this training in the video editor, the same as "Mais opções" in the list; a pencil on each day. */
  onEdit?: () => void;
  /** The days came whole from a ready SIPAT (Bronze): their videos stay as they are, and no day is added or taken out. */
  locked?: boolean;
  /** Nothing can be changed: the company only views what the operation built. */
  readOnly?: boolean;
  days: DaySlots[]; catalog: Catalog; onChange: (days: DaySlots[]) => void; canEditThemes?: boolean;
  /** Opens the sending of videos (who may send them); the list above the days shows the button. */
  onUpload?: () => void;
  /** Sends videos to a day (by its key): they join the company's videos and come onto that day when ready. */
  onSendToDay?: (dayKey: string, files: File[]) => void;
  /** What is on its way to each day, by its key. */
  arriving?: Map<string, { id: string; title: string; status: string }[]>;
  /** The plan personalizes the grid (Prata and above): standalone videos go onto the days one by one. */
  canCustomizeGrid?: boolean;
  /** Removes a day; the page offers to undo it. Without it the day is simply dropped. */
  onRemoveDay?: (index: number) => void;
  /** What is missing on each day, by position; shown on the day itself. */
  issues?: Record<number, string[]>;
}) {
  const themes = boardThemes(catalog, canCustomizeGrid);
  const canAddDay = days.length < maxDays && (held || !locked);
  const word = boardWord(days, undated);
  const draws = useDayDraws({ sipatId: drawsOf, days, word, enabled: !!drawsOf });
  const columns = Math.max(days.length, weekDays);
  // where each video and each game already is, shown on its card in the list
  const usedIn = useMemo(() => placesOf(days, word, day => day.videos), [days, word]);
  const gamesUsedIn = useMemo(() => placesOf(days, word, day => day.games), [days, word]);
  // a plan with games (Diamante) puts them on the days one by one, like the videos, and moves them among the videos
  const gamesEditable = canCustomizeGrid && !readOnly && !locked;
  const [openGame, setOpenGame] = useState<{ game: GameModule; dayIndex: number | null } | null>(null);
  const { scroller, patchDay, addDay, removeDay, applyTheme, addVideo, patchGames } = useGridDays({ days, themes, canCustomizeGrid, undated, onChange, onRemoveDay });
  const { carried, sensors, onDragStart, onDragEnd, onDragCancel } = useBoardDrag({ days, canCustomizeGrid, gamesEditable, grid: { applyTheme, addVideo, patchGames }, dropDraw: draws.drop });

  const { announcements, screenReaderInstructions } = dragAnnouncements(days);

  return <DndContext accessibility={{ announcements, screenReaderInstructions }} onDragCancel={onDragCancel} onDragEnd={onDragEnd} onDragStart={onDragStart} sensors={sensors}>
    <DragOverlay modifiers={[followPointer]} dropAnimation={{ duration: 180, easing: 'cubic-bezier(0.2, 0, 0, 1)' }}>{carried && (carried.draw ? draws.preview(carried.draw) : <DragPreview data={carried} />)}</DragOverlay>{draws.editor}
    {/* on the computer the screen is as tall as the window, and the videos of the days take all that is left of it */}
    <div className="grid gap-4 short:gap-2.5 min-[761px]:flex min-[761px]:grow min-[761px]:flex-col">
      {held && onBuild && <LockedTray onBuild={onBuild} />}
      {!locked && <BoardTray canCustomizeGrid={canCustomizeGrid} canEditThemes={canEditThemes} catalog={catalog} draws={draws.tray} gamesEditable={gamesEditable} gamesUsedIn={gamesUsedIn}
        lacks={lacks} moreDisabled={moreDisabled} onLocked={onLocked} onMore={onMore} onOpenGame={game => setOpenGame({ game, dayIndex: null })} onUpload={onUpload} themes={themes} usedIn={usedIn} />}
      <div className={cn(opsCard, 'overflow-hidden min-[761px]:flex min-[761px]:grow min-[761px]:flex-col max-[760px]:overflow-visible max-[760px]:border-0 max-[760px]:bg-transparent max-[760px]:shadow-none')}>
        <div className="overflow-x-auto min-[761px]:flex min-[761px]:grow min-[761px]:flex-col max-[760px]:overflow-visible" ref={scroller}>
          <div className="grid min-w-full [grid-template-columns:var(--columns)] min-[761px]:grow min-[761px]:grid-rows-[auto_minmax(0,1fr)_auto] max-[760px]:flex max-[760px]:flex-col" role="table" style={boardLayout(days.length, canAddDay)}>
            {days.map((day, index) => <DayHead day={day} draws={draws.slot(index)} held={held} index={index} issues={issues?.[index]} key={`head-${day.key}`} locked={locked}
              onDate={date => patchDay(index, { date })} onEdit={onEdit} onlyDay={days.length === 1} onLocked={onLocked} onRemove={() => removeDay(index)}
              onTitle={title => patchDay(index, { title })} opensByDay={opensByDay} readOnly={readOnly} undated={undated} word={word} />)}

            {days.map((day, index) => {
              const subject = themeOfDay(themes, day);
              return <BoardCell index={index} key={`box-${day.key}`} order={index * 3 + 1} row={2}>
                <DayBox held={held} lacks={lacks} onLocked={onLocked} canCustomizeGrid={canCustomizeGrid} canEditThemes={canEditThemes} catalog={catalog} dayIndex={index} locked={locked}
                  onVideos={videoIds => patchDay(index, { videos: videoIds })} games={placedGames(day)} onChoose={themeId => applyTheme(index, themeId)}
                  onMoveGame={gamesEditable ? (gameId, delta) => patchGames(index, moveGame(day, gameId, delta)) : undefined}
                  onRemoveGame={gamesEditable ? gameId => patchGames(index, removeGame(day, gameId)) : undefined}
                  onOpenGame={gamesEditable ? gameId => { const game = catalog.games.get(gameId); if (game) setOpenGame({ game, dayIndex: index }); } : undefined}
                  onClear={() => applyTheme(index, '')} subject={subject} themes={themes} videoIds={filled(day.videos)} usedIn={canCustomizeGrid ? usedIn : undefined}
                  arriving={arriving?.get(day.key)} onSend={onSendToDay && !readOnly ? files => onSendToDay(day.key, files) : undefined} />
              </BoardCell>;
            })}

            {days.map((day, index) => <DayTime catalog={catalog} day={day} index={index} key={`time-${day.key}`} />)}

            <EmptyDays from={days.length} word={word} />

            {canAddDay && <AddDayColumn column={columns + 1} held={held} onAdd={addDay} onLocked={onLocked} word={word} />}
          </div>
        </div>
      </div>
    </div>
    {openGame && <BoardGameDialog dayIndex={openGame.dayIndex} days={days} game={openGame.game} onChanged={onGamesChanged} onClose={() => setOpenGame(null)}
      onPatchDay={patchDay} template={template} />}
  </DndContext>;
}
