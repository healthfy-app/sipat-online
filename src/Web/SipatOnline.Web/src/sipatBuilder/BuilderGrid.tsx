import { DndContext, DragOverlay, KeyboardSensor, PointerSensor, useSensor, useSensors, type Announcements, type DragEndEvent, type DragStartEvent, type Modifier } from '@dnd-kit/core';
import { getEventCoordinates } from '@dnd-kit/utilities';
import { Pencil, Plus, Trash2 } from 'lucide-react';
import { useEffect, useMemo, useRef, useState, type CSSProperties, type ReactNode } from 'react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { extrasSuffix } from '@/courseEditor/courseFormat';
import { cn } from '@/lib/utils';
import LockedTray from '@/plans/LockedTray';
import type { PlanLock } from '@/plans/offers';
import { LockDot, PlanTag } from '@/plans/PlanPieces';
import { partWord } from '@/trainings/partWord';
import {
  addDays, addGame, dayDuration, dayVideoCounts, formatClock, isGenericDayTitle, maxDays, maxVideoRows, moveGame, newDay, placedGames, removeGame, replaceGame,
  shortDate, subjectColor, themeOfDay, withDayWord,
  type Catalog, type CatalogVideo, type DaySlots, type Subject,
} from './model';
import type { Draw, GameModule } from '@/api';
import EmptyDays, { weekDays } from './EmptyDays';
import GameDialog from './GameDialog';
import { OpeningMark } from './Opening';
import { DayBox, DragPreview, dropId, ThemeTray } from './ThemeCards';
import { useDayDraws } from './dayDraws';
import './builder.css';

export { subjectColor };

/**
 * The carried card is smaller than what was grabbed (a whole Título bar is far wider), and it starts at the grabbed
 * element's top-left corner: grabbed from the middle, the card would trail far from the pointer. This keeps the card's
 * icon under the pointer wherever the bar was grabbed. The keyboard has no pointer, so it keeps the plain movement.
 */
const pointerGrip = 28;
const followPointer: Modifier = ({ activatorEvent, draggingNodeRect, transform }) => {
  const pointer = activatorEvent && draggingNodeRect ? getEventCoordinates(activatorEvent) : null;
  if (!pointer || !draggingNodeRect || activatorEvent instanceof KeyboardEvent) {
    return transform;
  }
  return {
    ...transform,
    x: transform.x + pointer.x - draggingNodeRect.left - pointerGrip,
    y: transform.y + pointer.y - draggingNodeRect.top - draggingNodeRect.height / 2,
  };
};

/**
 * Phone (up to 760px): the columns would be too thin to read, so the days stack one below the other, each one a card of
 * its own (head, content, time). The board keeps its DOM: `--order` puts every cell back under its day. Fields use 16px
 * type (iOS zooms the page on focus below that) and every control is at least 44px tall.
 */
const phoneCell = 'max-[760px]:order-(--order) max-[760px]:min-w-0 max-[760px]:border-r-0 max-[760px]:[animation-name:builder-col-up]!';
const phoneField = 'max-[760px]:h-11 max-[760px]:min-h-11 max-[760px]:w-full max-[760px]:px-3 max-[760px]:text-base';

const filled = (items: (string | null)[]) => items.filter((id): id is string => !!id);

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
  const scroller = useRef<HTMLDivElement>(null);
  // set by "+ Dia" only: a day put back with undo returns to its own place and must not pull the grid to the end
  const addedAtEnd = useRef(false);
  // personalized grid: the assuntos of the videos are only filters; Bronze picks a ready training per day
  const themes = canCustomizeGrid ? (catalog.filters ?? []) : catalog.subjects.filter(subject => subject.id !== 'none');
  const canAddDay = days.length < maxDays && (held || !locked);
  // "Dia" when the training has dates, "Módulo" when none of its parts has one
  const word = undated ? 'Dia' : partWord(days.map(day => day.date));
  const draws = useDayDraws({ sipatId: drawsOf, days, word, enabled: !!drawsOf });
  const lower = word.toLowerCase();
  // up to 7 days always fit the width of the page, however many there are; beyond that the days keep a minimum width and scroll
  const fits = days.length <= 7;
  const columns = Math.max(days.length, weekDays);
  const layout = { '--columns': `repeat(${columns}, ${!fits ? 'minmax(11rem, 1fr)' : days.length < weekDays ? 'minmax(9.5rem, 1fr)' : 'minmax(0, 1fr)'})${canAddDay ? ' 3.5rem' : ''}` } as CSSProperties;

  // a day just added scrolls into view
  useEffect(() => {
    if (!addedAtEnd.current) return;
    addedAtEnd.current = false;
    scroller.current?.scrollTo?.({ left: scroller.current.scrollWidth, behavior: 'smooth' });
  }, [days.length]);

  // every change keeps the untyped names in step with the word: a date set turns "Módulo 2" into "Dia 2"
  const change = (next: DaySlots[]) => onChange(withDayWord(next, undated ? 'Dia' : partWord(next.map(day => day.date))));
  const patchDay = (index: number, patch: Partial<DaySlots>) => change(days.map((day, position) => (position === index ? { ...day, ...patch } : day)));
  const addDay = () => {
    const last = days[days.length - 1];
    addedAtEnd.current = true;
    change([...days, newDay(days.length, last?.date ? addDays(last.date, 1) : '')]);
  };
  const removeDay = (index: number) => (onRemoveDay ? onRemoveDay(index) : onChange(days.filter((_, position) => position !== index)));

  /** A theme brings its videos (in its order), its games and, when the day still has the default title, its name. */
  const applyTheme = (index: number, themeId: string) => {
    const subject = themes.find(item => item.id === themeId);
    if (!subject) { patchDay(index, canCustomizeGrid ? { subject: '' } : { subject: '', videos: [], games: [] }); return; }
    const day = days[index];
    // the assunto is a filter of the videos: the operator picks them one by one (Bronze still takes the ready set)
    if (canCustomizeGrid) { patchDay(index, { subject: subject.title }); return; }
    const generic = !day.title.trim() || /^Dia [0-9]+$/.test(day.title.trim());
    patchDay(index, {
      subject: subject.title, videos: subject.videoIds.slice(0, maxVideoRows), games: subject.gameIds,
      ...(generic ? { title: subject.title } : {}),
    });
  };
  /** A standalone video dropped on a day joins its videos, up to the limit of the day. A video is in one day only. */
  const addVideo = (index: number, videoId: string) => {
    const current = filled(days[index].videos);
    if (days.some(day => filled(day.videos).includes(videoId)) || current.length >= maxVideoRows) return;
    patchDay(index, { videos: [...current, videoId] });
  };
  // where each video and each game already is, shown on its card in the list
  const placesOf = (pick: (day: DaySlots) => (string | null)[]) => {
    const places = new Map<string, string>();
    days.forEach((day, index) => filled(pick(day)).forEach(id => { if (!places.has(id)) places.set(id, `${word} ${index + 1}`); }));
    return places;
  };
  const usedIn = useMemo(() => placesOf(day => day.videos), [days, word]); // eslint-disable-line react-hooks/exhaustive-deps
  const gamesUsedIn = useMemo(() => placesOf(day => day.games), [days, word]); // eslint-disable-line react-hooks/exhaustive-deps
  const looseVideos = useMemo(() => [...catalog.videos.values()].sort((a, b) => a.title.localeCompare(b.title, 'pt-BR')), [catalog]);
  // a plan with games (Diamante) puts them on the days one by one, like the videos, and moves them among the videos
  const gamesEditable = canCustomizeGrid && !readOnly && !locked;
  const games = useMemo(() => [...catalog.games.values()].sort((a, b) => a.title.localeCompare(b.title, 'pt-BR')), [catalog]);
  const [openGame, setOpenGame] = useState<{ game: GameModule; dayIndex: number | null } | null>(null);
  const patchGames = (index: number, patch: Pick<DaySlots, 'games' | 'places'> | null) => { if (patch) patchDay(index, patch); };
  // what is being dragged rides under the pointer until it is dropped
  const [carried, setCarried] = useState<{ video?: CatalogVideo; subject?: Subject; game?: GameModule; draw?: Draw } | null>(null);
  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 6 } }), useSensor(KeyboardSensor));
  const onDragStart = ({ active }: DragStartEvent) => setCarried((active.data.current as typeof carried) ?? null);
  const onDragEnd = ({ active, over }: DragEndEvent) => {
    setCarried(null);
    const subject = active.data.current?.subject as { id: string } | undefined;
    const video = active.data.current?.video as { id: string } | undefined;
    const game = active.data.current?.game as { id: string } | undefined;
    const target = typeof over?.id === 'string' ? days.findIndex((_, index) => dropId(index) === over.id) : -1;
    if (target < 0) return;
    if (active.data.current?.draw) draws.drop(active.data.current.draw as Draw, target);
    else if (subject) applyTheme(target, subject.id);
    else if (video && canCustomizeGrid) addVideo(target, video.id);
    else if (game && gamesEditable) patchGames(target, addGame(days[target], game.id));
  };
  const column = (index: number, order: number): CSSProperties => ({ '--i': index, '--order': order } as CSSProperties);

  // what a screen reader hears while something is carried: the item and the day by their names, in Portuguese
  const carriedName = (data: { video?: { title?: string }; subject?: { title?: string }; game?: { title?: string }; draw?: { name?: string | null } } | undefined) =>
    data?.draw?.name ?? data?.video?.title ?? data?.game?.title ?? data?.subject?.title ?? 'O item';
  const dayName = (id: unknown) => {
    const index = days.findIndex((_, position) => dropId(position) === id);
    return index < 0 ? null : `dia ${index + 1}`;
  };
  const announcements: Announcements = {
    onDragStart: ({ active }) => `${carriedName(active.data.current)}: item pego. Leve até um dia e solte.`,
    onDragOver: ({ active, over }) => {
      const day = dayName(over?.id);
      return day ? `${carriedName(active.data.current)} está sobre o ${day}.` : `${carriedName(active.data.current)} está fora dos dias.`;
    },
    onDragEnd: ({ active, over }) => {
      const day = dayName(over?.id);
      return day ? `${carriedName(active.data.current)} foi colocado no ${day}.` : `${carriedName(active.data.current)} foi solto fora dos dias. Nada mudou.`;
    },
    onDragCancel: ({ active }) => `${carriedName(active.data.current)} voltou para a lista. Nada mudou.`,
  };
  const screenReaderInstructions = {
    draggable: 'Para pegar o item, aperte Espaço ou Enter. Com ele pego, use as setas para levar até um dia e aperte Espaço ou Enter para soltar. Esc cancela.',
  };

  return <DndContext accessibility={{ announcements, screenReaderInstructions }} onDragCancel={() => setCarried(null)} onDragEnd={onDragEnd} onDragStart={onDragStart} sensors={sensors}>
    <DragOverlay modifiers={[followPointer]} dropAnimation={{ duration: 180, easing: 'cubic-bezier(0.2, 0, 0, 1)' }}>{carried && (carried.draw ? draws.preview(carried.draw) : <DragPreview data={carried} />)}</DragOverlay>{draws.editor}
    {/* on the computer the screen is as tall as the window, and the videos of the days take all that is left of it */}
    <div className="grid gap-4 short:gap-2.5 min-[761px]:flex min-[761px]:grow min-[761px]:flex-col">
      {held && onBuild && <LockedTray onBuild={onBuild} />}
      {!locked && <ThemeTray moreDisabled={moreDisabled} onMore={onMore} onLockedGames={lacks?.games && onLocked ? () => onLocked('games') : undefined} canCustomizeGrid={canCustomizeGrid} canEditThemes={canEditThemes} onUpload={onUpload} subjects={themes}
        games={gamesEditable ? games : []} gamesUsedIn={gamesUsedIn} onOpenGame={game => setOpenGame({ game, dayIndex: null })}
        usedIn={canCustomizeGrid ? usedIn : undefined} videos={looseVideos} draws={draws.tray} />}
      <div className="builder-board-card ops-card overflow-hidden min-[761px]:flex min-[761px]:grow min-[761px]:flex-col max-[760px]:overflow-visible max-[760px]:border-0! max-[760px]:bg-transparent! max-[760px]:shadow-none">
        <div className="builder-board-scroller overflow-x-auto min-[761px]:flex min-[761px]:grow min-[761px]:flex-col max-[760px]:overflow-visible" ref={scroller}>
          <div className="builder-board grid min-w-full [grid-template-columns:var(--columns)] min-[761px]:grow min-[761px]:grid-rows-[auto_minmax(0,1fr)_auto] max-[760px]:flex max-[760px]:flex-col" role="table" style={layout}>
            {days.map((day, index) => {
              const color = subjectColor(day.subject);
              const dayIssues = issues?.[index];
              return <div className={cn('builder-col @container grid grid-cols-[minmax(0,1fr)] content-start gap-2 border-r border-b border-border px-1.5 py-2 short:gap-1 short:py-1', phoneCell, 'max-[760px]:mt-4 max-[760px]:gap-3 max-[760px]:border max-[760px]:border-b-0 max-[760px]:rounded-t-2xl max-[760px]:px-4 max-[760px]:py-3 max-[760px]:first:mt-0', dayIssues ? 'bg-destructive-soft' : 'max-[760px]:bg-card')}
                data-day-issue={dayIssues ? true : undefined} data-part="head" key={`head-${day.key}`} role="columnheader"
                style={{ ...column(index, index * 3), borderTop: `4px solid ${dayIssues ? 'var(--color-destructive)' : color}`, gridColumn: index + 1, gridRow: 1 }}>
                {/* one row: the day, its weekday, its date and what is done with it; a column too thin for it puts the date below */}
                <div className="flex flex-wrap items-center gap-x-1 gap-y-1.5 min-[761px]:@min-[8.75rem]:flex-nowrap min-[761px]:@max-[13.125rem]:justify-between max-[760px]:gap-x-2">
                  <span className="shrink-0 rounded-full px-1.5 py-0.5 text-[0.625rem] font-extrabold text-white max-[760px]:px-3 max-[760px]:py-1 max-[760px]:text-xs max-[760px]:tracking-[0.04em]" style={{ backgroundColor: color }}>{word.toUpperCase()} {index + 1}</span>
                  {/* the date field shows the date; only the weekday is added here. The time of the day lives in the column footer. */}
                  <span className="mr-auto min-w-0 truncate text-[0.6875rem] font-semibold text-muted-foreground capitalize min-[761px]:@max-[14.5rem]:hidden max-[760px]:text-[0.9375rem] max-[760px]:text-foreground">{shortDate(day.date).split(' ')[0]}</span>
                  {!held && !undated && <Input aria-label={`Data do ${lower} ${index + 1}`} disabled={readOnly} className={cn('h-7 min-h-7 w-[5.75rem] min-w-0 px-1 text-[0.6875rem] tabular-nums [&::-webkit-calendar-picker-indicator]:m-0 [&::-webkit-calendar-picker-indicator]:size-3 [&::-webkit-calendar-picker-indicator]:p-0',
                    'min-[761px]:@max-[8.75rem]:order-last min-[761px]:@max-[8.75rem]:w-full', phoneField, 'max-[760px]:order-last')} onChange={event => patchDay(index, { date: event.target.value })} type="date" value={day.date} />}
                  <span className="flex shrink-0 items-center">
                  {/* the same editor of "Mais opções", at hand on each day */}
                  {onEdit && <Button aria-label={`Editar treinamento a partir do ${lower} ${index + 1}`} className={cn('min-[761px]:h-6 min-[761px]:min-h-6 min-[761px]:w-5.5', held ? 'relative' : 'min-[761px]:@max-[13.125rem]:hidden max-[760px]:hidden')} onClick={held ? () => onLocked?.('grid') : onEdit} size="icon-sm" title={held ? 'Editar treinamento (a partir do plano Prata)' : 'Editar treinamento'} variant="ghost"><Pencil />{held && <LockDot />}</Button>}
                  {(held || !locked) && <Button aria-label={`Remover o ${lower} ${index + 1}`} className="relative min-[761px]:h-6 min-[761px]:min-h-6 min-[761px]:w-5.5 max-[760px]:-my-1.5 max-[760px]:-mr-2.5 max-[760px]:size-11 max-[760px]:min-h-11" disabled={days.length === 1 && !held} onClick={() => (held ? onLocked?.('grid') : removeDay(index))} size="icon-sm" title={held ? 'Remover o dia (a partir do plano Prata)' : undefined} variant="ghost"><Trash2 />{held && <LockDot className="max-[760px]:right-2 max-[760px]:bottom-2" />}</Button>}
                  </span>
                </div>
                {held && !undated && <button className={cn('m-0 flex h-9 min-h-9 w-full cursor-pointer items-center gap-2 rounded-md border border-input bg-muted/60 px-3 text-left text-sm tabular-nums text-foreground transition-colors hover:border-primary', phoneField)}
                  onClick={() => onLocked?.('stage')} title="Mudar a data do dia (a partir do plano Prata)" type="button"><span className="min-w-0 flex-1 truncate">{shortDate(day.date) || 'Sem data'}</span><PlanTag compact plan="Prata" /></button>}
                {opensByDay && !undated && <OpeningMark date={day.date} />}
                {held && <button className={cn('m-0 flex min-h-9 w-full cursor-pointer items-center gap-2 rounded-md border border-input bg-muted/60 px-3 py-1.5 text-left text-sm leading-snug font-medium text-foreground transition-colors hover:border-primary', phoneField)}
                  onClick={() => onLocked?.('grid')} title="Mudar o nome do dia (a partir do plano Prata)" type="button"><span className="min-w-0 flex-1 break-words">{day.title}</span><PlanTag compact plan="Prata" /></button>}
                {!held && <Input aria-describedby={dayIssues ? `day-issues-${day.key}` : undefined} aria-invalid={!!dayIssues && !day.title.trim()}
                  disabled={readOnly} aria-label={`Título do ${lower} ${index + 1}`} className={cn('font-medium short:h-8 short:min-h-8', phoneField)} maxLength={160}
                  onChange={event => patchDay(index, { title: event.target.value })} placeholder={`Slogan do ${lower}`}
                  value={isGenericDayTitle(day.title) && day.title.trim() ? `${word} ${index + 1}` : day.title} />}
                {dayIssues && <ul className="m-0 grid list-none gap-0.5 p-0 text-xs font-semibold text-destructive" id={`day-issues-${day.key}`}>
                  {dayIssues.map(text => <li key={text}>{text}</li>)}
                </ul>}
                {draws.slot(index)}
              </div>;
            })}

            {days.map((day, index) => {
              const subject = themeOfDay(themes, day);
              return <Cell index={index} key={`box-${day.key}`} order={index * 3 + 1} row={2}>
                <DayBox held={held} lacks={lacks} onLocked={onLocked} canCustomizeGrid={canCustomizeGrid} canEditThemes={canEditThemes} catalog={catalog} dayIndex={index} locked={locked}
                  onVideos={videoIds => patchDay(index, { videos: videoIds })} games={placedGames(day)} onChoose={themeId => applyTheme(index, themeId)}
                  onMoveGame={gamesEditable ? (gameId, delta) => patchGames(index, moveGame(day, gameId, delta)) : undefined}
                  onRemoveGame={gamesEditable ? gameId => patchGames(index, removeGame(day, gameId)) : undefined}
                  onOpenGame={gamesEditable ? gameId => { const game = catalog.games.get(gameId); if (game) setOpenGame({ game, dayIndex: index }); } : undefined}
                  onClear={() => applyTheme(index, '')} subject={subject} themes={themes} videoIds={filled(day.videos)} usedIn={canCustomizeGrid ? usedIn : undefined}
                  arriving={arriving?.get(day.key)} onSend={onSendToDay && !readOnly ? files => onSendToDay(day.key, files) : undefined} />
              </Cell>;
            })}

            {days.map((day, index) => {
              const counts = dayVideoCounts(filled(day.videos), catalog);
              return <div className={cn('builder-col flex items-baseline justify-between gap-2 border-r border-border bg-muted px-4 py-3 short:py-0.5', phoneCell, 'max-[760px]:grid max-[760px]:grid-cols-[minmax(0,1fr)_auto] max-[760px]:items-center max-[760px]:gap-x-3 max-[760px]:gap-y-0 max-[760px]:border max-[760px]:rounded-b-2xl max-[760px]:pt-2.5 max-[760px]:pb-3')} data-part="time" key={`time-${day.key}`} style={{ ...column(index, index * 3 + 2), gridColumn: index + 1, gridRow: 3 }}>
                <span aria-hidden="true" className="hidden text-[0.6875rem] font-bold tracking-[0.06em] text-muted-foreground uppercase max-[760px]:col-start-1 max-[760px]:block">Tempo total</span>
                <span className="text-xl font-extrabold short:text-base tabular-nums text-foreground max-[760px]:col-start-1 max-[760px]:text-[1.375rem] max-[760px]:leading-tight">{formatClock(dayDuration(day, catalog))}</span>
                <span className="text-xs text-muted-foreground max-[760px]:col-start-2 max-[760px]:row-span-2 max-[760px]:row-start-1 max-[760px]:text-sm">{`${counts.house} ${counts.house === 1 ? 'vídeo' : 'vídeos'}${extrasSuffix(counts.extras)}`}</span>
              </div>;
            })}

            <EmptyDays from={days.length} word={word} />

            {canAddDay && <button aria-label="Adicionar dia" className="builder-add-day group flex flex-col items-center justify-center gap-2 border-l border-dashed border-border bg-muted/30 text-sm font-medium text-muted-foreground transition-colors hover:bg-accent hover:text-accent-foreground focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring max-[760px]:order-[99999] max-[760px]:mt-4 max-[760px]:min-h-14 max-[760px]:flex-row max-[760px]:gap-2.5 max-[760px]:rounded-2xl max-[760px]:border-[1.5px] max-[760px]:border-dashed max-[760px]:border-primary/55 max-[760px]:bg-transparent max-[760px]:font-bold max-[760px]:text-primary max-[760px]:transition-[background-color,color,transform] max-[760px]:duration-150 max-[760px]:ease-out max-[760px]:motion-safe:active:scale-[0.98]"
              onClick={held ? () => onLocked?.('grid') : addDay} style={{ gridColumn: columns + 1, gridRow: '1 / span 3' }} title={held ? 'Mais um dia (a partir do plano Prata)' : undefined} type="button">
              <span aria-hidden="true" className="grid size-9 place-items-center rounded-full border-2 border-dashed border-current transition-transform group-hover:scale-110 max-[760px]:size-7 max-[760px]:border-solid"><Plus className="size-4" /></span>
              <span className="text-xs max-[760px]:text-base"><span className="max-[760px]:hidden">{word}</span><span className="hidden max-[760px]:inline">Adicionar {lower}</span></span>
              {held && <PlanTag compact plan="Prata" />}
            </button>}
          </div>
        </div>
      </div>
    </div>
    {openGame && <GameDialog game={openGame.game} onClose={() => setOpenGame(null)} template={template}
      onDuplicated={async copy => {
        // the company's copy takes the game's place on the day it was opened from
        const at = openGame.dayIndex;
        if (at !== null) patchDay(at, replaceGame(days[at], openGame.game.id, copy.id));
        await onGamesChanged?.(`"${copy.title}" é um jogo da sua empresa agora: edite como quiser.`);
      }}
      onSaved={message => onGamesChanged?.(message)} />}
  </DndContext>;
}

/** `order` puts the cell back under its own day when the phone stacks the days one below the other. */
function Cell({ children, index, order, row }: { children: ReactNode; index: number; order: number; row: number }) {
  return <div className={cn('builder-col min-w-0 border-r border-b border-border p-1.5 min-[761px]:flex min-[761px]:flex-col', phoneCell, 'max-[760px]:border-x max-[760px]:border-b-0 max-[760px]:bg-card max-[760px]:px-4 max-[760px]:pt-0 max-[760px]:pb-4')} data-part="box" role="cell" style={{ '--i': index, '--order': order, gridColumn: index + 1, gridRow: row } as CSSProperties}>{children}</div>;
}
