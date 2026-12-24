import { useDndContext, useDroppable } from '@dnd-kit/core';
import { ExternalLink, Film, Layers, X } from 'lucide-react';
import type { GameModule } from '@/api';
import { cn } from '@/lib/utils';
import type { PlanLock } from '@/plans/offers';
import DayGameRow from './DayGameRow';
import DayLockedRows from './DayLockedRows';
import DaySendRow from './DaySendRow';
import DayVideoMenu from './DayVideoMenu';
import DayVideoRow from './DayVideoRow';
import DayVideoSelect from './DayVideoSelect';
import { dropId } from './dropId';
import { daySteps, maxGameRows, maxVideoRows, themeLabel, type Catalog, type CatalogVideo, type Subject } from './model';
import { phoneSelect } from './phoneSelect';
import SubjectCover from './SubjectCover';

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
  const { setNodeRef, isOver } = useDroppable({ id: dropId(dayIndex) });
  const { active } = useDndContext();
  const editable = canCustomizeGrid && !!onVideos && !locked;
  const full = videoIds.length >= maxVideoRows;
  // a day with only games (its videos taken out) still shows them, where the participant gets them
  const empty = !subject && videoIds.length === 0 && arriving.length === 0 && games.length === 0;
  const gamesEditable = !!onMoveGame && !locked;
  // while something is dragged every day shows it can take it; the one under the pointer says what the drop will do
  const dragged = active?.data.current as { video?: CatalogVideo; subject?: Subject; game?: GameModule } | undefined;
  const preview = !isOver || !dragged ? ''
    : dragged.video
      ? videoIds.includes(dragged.video.id) ? 'Já está neste dia' : usedIn?.has(dragged.video.id) ? `Já está no ${usedIn.get(dragged.video.id)}` : full ? `Dia cheio (${maxVideoRows} vídeos)` : '+ 1 vídeo'
      : dragged.game
        ? games.some(game => game.id === dragged.game?.id) ? 'Já está neste dia' : games.length >= maxGameRows ? `Dia cheio (${maxGameRows} jogos)` : '+ 1 jogo'
        : dragged.subject ? dragged.subject.title : '';
  // on the phone the day card is the frame: no box inside the box, the chooser under the subject, then the videos and games
  const frame = cn('@container relative grid grid-cols-[minmax(0,1fr)] content-start gap-2 rounded-[0.875rem] border p-1.5 min-[761px]:flex min-[761px]:grow min-[761px]:flex-col short:gap-1.5 transition-[border-color,background-color,box-shadow] duration-150',
    isOver ? 'border-primary bg-accent ring-2 ring-primary/40' : dragged ? 'border-dashed border-primary/60 bg-accent/30' : 'border-border bg-card',
    'max-[760px]:min-h-0 max-[760px]:content-start max-[760px]:justify-stretch max-[760px]:gap-3 max-[760px]:rounded-none max-[760px]:border-0 max-[760px]:bg-transparent max-[760px]:p-0 max-[760px]:text-left max-[760px]:ring-0');
  const dropBadge = dragged && <span aria-hidden="true" className={cn('pointer-events-none absolute -top-2.5 left-1/2 z-10 max-w-[90%] -translate-x-1/2 truncate rounded-full px-2.5 py-0.5 text-[0.6875rem] font-bold whitespace-nowrap shadow-card transition-colors max-[760px]:hidden',
    isOver ? 'bg-primary text-primary-foreground' : 'bg-card text-primary')} data-no-translate={(preview && preview === dragged.subject?.title) || undefined}>{preview || 'Solte aqui'}</span>;
  // personalized grid: the assunto only narrows "+ Adicionar vídeo"; on the computer the list above does that, so it shows on the phone only
  const chooser = locked ? null : <select aria-label={editable ? `Filtrar os vídeos do dia ${dayIndex + 1} por assunto` : `Assunto do dia ${dayIndex + 1}`} className={cn('h-9 w-full rounded-md border border-input bg-background px-2 text-sm', phoneSelect, 'max-[760px]:order-1',
    editable && !subject && 'min-[761px]:hidden',
    empty ? 'max-[760px]:border-[1.5px] max-[760px]:border-primary max-[760px]:bg-accent max-[760px]:font-bold max-[760px]:text-primary' : 'max-[760px]:border-border max-[760px]:bg-card max-[760px]:font-semibold max-[760px]:text-foreground')} onChange={event => onChoose(event.target.value)} value={subject?.id ?? ''}>
    <option value="">{editable ? (subject ? 'Todos os assuntos' : 'Filtrar por assunto') : subject ? 'Trocar assunto' : 'Escolher assunto'}</option>
    {themes.map(item => <option key={item.id} value={item.id}>{themeLabel(item)}</option>)}
  </select>;
  // the subject of the day filters the picker: only its videos are offered
  const available = editable ? [...catalog.videos.values()].filter(video => !videoIds.includes(video.id) && !usedIn?.has(video.id) && (!subject || subject.videoIds.includes(video.id))).sort((a, b) => a.title.localeCompare(b.title, 'pt-BR')) : [];
  const videoPicker = editable && !full && available.length > 0 && <DayVideoSelect available={available} dayIndex={dayIndex} onVideos={onVideos!} subject={subject} videoIds={videoIds} />;
  const videoMenu = editable && !full && available.length > 0 && <DayVideoMenu available={available} dayIndex={dayIndex} onVideos={onVideos!} subject={subject} videoIds={videoIds} />;
  const sendRow = <DaySendRow arriving={arriving} dayIndex={dayIndex} full={full} onSend={onSend} />;
  // a low window has the two side by side, the sending by its icon
  const addRow = <div className="grid grid-cols-[minmax(0,1fr)] gap-2 empty:hidden short:flex short:flex-wrap short:gap-1 max-[760px]:contents">{videoMenu}{sendRow}</div>;
  const lockedRows = onLocked && <DayLockedRows held={held} lacks={lacks} onLocked={onLocked} />;
  const move = (from: number, to: number) => {
    const next = [...videoIds];
    const [item] = next.splice(from, 1);
    next.splice(to, 0, item);
    onVideos!(next);
  };
  // the day in the participant's order: each game right after the video it comes after (before the first, at the top)
  const steps = daySteps(videoIds, games);

  if (empty) {
    return <div className={cn(frame, 'min-h-40 place-content-center min-[761px]:justify-center border-dashed text-center')} ref={setNodeRef}>
      {dropBadge}
      {editable ? <Film aria-hidden="true" className="mx-auto size-6 text-muted-foreground max-[760px]:hidden" /> : <Layers aria-hidden="true" className="mx-auto size-6 text-muted-foreground max-[760px]:hidden" />}
      <p className="m-0 text-xs text-muted-foreground max-[760px]:hidden">{locked ? 'Este dia ainda não tem vídeos' : editable ? 'Arraste vídeos da lista para este dia' : 'Arraste um assunto para este dia'}</p>
      {chooser}
      {videoPicker}
      {addRow}
      {lockedRows}
    </div>;
  }
  return <div className={frame} ref={setNodeRef}>
    {dropBadge}
    {chooser}
    {locked ? null : subject
      ? <div className="flex items-center gap-2.5">
        <SubjectCover className="size-11" subject={subject} />
        <div className="grid min-w-0 flex-1 gap-0.5">
          <strong className="line-clamp-2 text-[0.8125rem] leading-tight max-[760px]:text-base" data-no-translate title={themeLabel(subject)}>{subject.title}{subject.option ? <span className="ml-1 font-normal text-muted-foreground">· {subject.option}</span> : null}</strong>
          {canEditThemes && <a className="inline-flex items-center gap-1 justify-self-start text-xs font-semibold text-primary hover:underline max-[760px]:-my-2 max-[760px]:py-2 max-[760px]:text-[0.8125rem]" href={`/platform/courses/${subject.id}/edit`} rel="noreferrer" target="_blank">
            Editar vídeos e jogos <ExternalLink aria-hidden="true" className="size-3" />
          </a>}
        </div>
        <button aria-label={`Tirar o assunto do dia ${dayIndex + 1}`} className="grid size-7 min-h-0 shrink-0 place-items-center rounded-md border-0 bg-transparent p-0 text-muted-foreground hover:bg-muted" onClick={onClear} type="button"><X className="size-4" /></button>
      </div>
      : !editable && <p className="m-0 rounded-md bg-muted px-2 py-1.5 text-xs text-muted-foreground max-[760px]:px-3 max-[760px]:py-2.5 max-[760px]:text-sm">Vídeos vindos de uma importação. <span className="max-[760px]:hidden">Arraste um assunto para trocar.</span><span className="hidden max-[760px]:inline">Escolha um assunto abaixo para trocar.</span></p>}

    <div aria-label={`Conteúdo do dia ${dayIndex + 1}`} className="grid grid-cols-[minmax(0,1fr)] content-start gap-1 min-[761px]:h-0 min-[761px]:min-h-60 min-[761px]:grow short:min-h-30 overflow-y-auto pr-0.5 [scrollbar-width:thin] max-[760px]:order-2 max-[760px]:gap-1.5 max-[760px]:overflow-visible max-[760px]:pr-0" role="group">
      <ol className="m-0 grid list-none grid-cols-[minmax(0,1fr)] gap-1 p-0">
        {steps.map((step, position) => {
          if (step.kind === 'game') return <DayGameRow dayIndex={dayIndex} editable={gamesEditable} first={position === 0} gameId={step.id} key={step.key} last={position === steps.length - 1}
            onMoveGame={onMoveGame} onOpenGame={onOpenGame} onRemoveGame={onRemoveGame} title={catalog.games.get(step.id)?.title} />;
          const { id, index } = step;
          return <DayVideoRow dayIndex={dayIndex} editable={editable} index={index} key={id} last={index === videoIds.length - 1} onMove={move}
            onRemove={() => onVideos!(videoIds.filter(item => item !== id))} video={catalog.videos.get(id)} />;
        })}
      </ol>
      {editable && full && <p className="m-0 px-1 text-[0.6875rem] text-muted-foreground">Limite de {maxVideoRows} vídeos por dia.</p>}
    </div>
    {videoPicker}
    {addRow}
    {lockedRows}
  </div>;
}
