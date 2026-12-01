import { ChevronRight, CirclePlus, CornerDownRight, Gamepad2 } from 'lucide-react';
import { Fragment, useState, type Ref } from 'react';
import { isExtra, type PlatformCourse, type PlatformCourseStatus } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { durationLabel, extrasSuffix, formatDuration, houseVideos, pluralize, statusLabels } from './courseFormat';
import ExtraBadge from './ExtraBadge';
import { gameTypeLabel, placementOf, type LessonGroup } from './courseTrack';
import InlineText from './InlineText';
import { maxGameRows } from '@/sipatBuilder/model';
import { metalButton } from '@/plans/metal';
import type { PlanLock } from '@/plans/offers';
import { PlanTag } from '@/plans/PlanPieces';
import TrainingTitle from '@/trainings/TrainingTitle';

export const editorPanel = 'relative z-[1] flex min-h-0 min-w-0 flex-col overflow-y-auto bg-card shadow-panel max-[1180px]:min-h-auto max-[1180px]:overflow-visible';

/** What cannot be changed in the editor: the names and cover, the grid of videos, the games and questions. */
export interface EditorLocks {
  details: boolean; grid: boolean; activities: boolean; plan?: string;
  /** Offers the upgrade that has the games: what adds one shows with a lock, and calls it. */
  onLockedGames?: () => void;
  /** The plan holds the training as it is: the editor opens to be tried, and what would be kept offers the upgrade. */
  onLocked?: (lock: PlanLock) => void;
}
export const noLocks: EditorLocks = { details: false, grid: false, activities: false };

export interface OutlineActions {
  onSelect: (key: string) => void;
  onTitle: (title: string) => void;
  onAddLesson: () => void;
  onAddVideo: (lessonId: string) => void;
  onRenameLesson: (lessonId: string, title: string) => void;
  onMoveLesson: (lessonId: string, offset: -1 | 1) => void;
  onRemoveLesson: (lessonId: string) => void;
  onRenameVideo: (videoId: string, title: string) => void;
  onMoveVideo: (videoId: string, offset: -1 | 1) => void;
  onRemoveVideo: (videoId: string) => void;
  /** Opens the choice of a game that comes after that many videos (the end of a título); the arrows take it from there. */
  onAddActivity: (afterVideoCount: number) => void;
  /** Moves an activity (by its placement) one step in the participant's order. */
  onMoveActivity: (placementIndex: number, delta: -1 | 1) => void;
  /** Takes an activity (by its placement) out of the training; the game stays in the list of games. */
  onRemoveActivity: (placementIndex: number) => void;
  onDuplicate: () => void;
}

/** What a título offers at its end: one more video, one more game. */
const addLink = 'm-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 border-0 bg-transparent p-0 text-sm text-primary hover:underline hover:underline-offset-4 disabled:cursor-default disabled:no-underline disabled:opacity-50';
/**
 * The arrows and the cross of a row show on the row in hand (and always where there is no pointer), in the cell its
 * duration has: a click on a row never lands on a cross that came under the pointer, and the row keeps its height.
 */
const rowActions = 'relative z-[1] col-start-3 row-start-1 hidden gap-0.5 max-[860px]:flex';

/**
 * The training as a list: its títulos, and in each the videos and the games in the order the participant gets them.
 * It is where things go in and out and change places; what the item in hand has inside is over the preview.
 */
export default function CourseOutlinePanel({
  course,
  status,
  title,
  headingRef,
  groups,
  selectedKey,
  busy,
  actions,
  week = false,
  locks = noLocks,
  onCover,
  onRename,
}: {
  course: PlatformCourse;
  status: PlatformCourseStatus;
  title: string;
  headingRef: Ref<HTMLHeadingElement>;
  groups: LessonGroup[];
  selectedKey: string | null;
  busy: boolean;
  actions: OutlineActions;
  /** The week of a SIPAT: no status to publish and nothing to duplicate, each título is a day. */
  week?: boolean;
  /** What the company's plan does not let it change here; the operation has no locks. */
  locks?: EditorLocks;
  /** Opens the cover of the training (a company's training has no Configurar step to change it in). */
  onCover?: () => void;
  /** Keeps a new name of a company's training, changed in its title. */
  onRename?: (title: string) => Promise<void>;
}) {
  const house = houseVideos(course.videos);
  const totalMilliseconds = house.reduce((total, video) => total + video.durationMilliseconds, 0);
  const flatItems = groups.flatMap((group) => group.items);
  // the games between the videos and the ones that stop a video
  const gamesIn = (items: LessonGroup['items']) => items.reduce((total, item) => total + (item.kind === 'activity' ? 1 : item.checkpoints.length), 0);
  const gameCount = gamesIn(flatItems);
  const flatVideoIds = flatItems.flatMap((item) => (item.kind === 'video' ? [item.video.id] : []));
  const [collapsed, setCollapsed] = useState<ReadonlySet<string>>(() => new Set());
  const toggleGroup = (key: string) => setCollapsed((current) => {
    const next = new Set(current);
    if (next.has(key)) next.delete(key); else next.add(key);
    return next;
  });

  const tasting = locks.grid && !!locks.onLocked;
  const gridBusy = busy || (locks.grid && !tasting);
  const actBusy = busy || locks.activities;
  // one line saying what the plan leaves out, instead of a note on every disabled control
  const lockNote = locks.grid
    ? 'Neste plano o treinamento é só para visualizar.'
    : locks.activities ? 'Perguntas, atividades e jogos estão disponíveis no plano Diamante.' : '';
  return (
    <section aria-labelledby="ce-track-title" className={editorPanel}>
      <header className="flex items-center gap-3 border-b border-border p-4">
        {onCover && (!locks.details || locks.onLocked)
          ? <button aria-label="Trocar a capa do treinamento" className="m-0 min-h-0 shrink-0 cursor-pointer rounded-sm border-0 bg-transparent p-0 transition-opacity hover:opacity-80" onClick={onCover} title="Trocar a capa" type="button"><CourseThumb coverUrl={course.coverUrl} title={title} /></button>
          : <CourseThumb coverUrl={course.coverUrl} title={title} />}
        <div className="grid min-w-0 flex-1 gap-1">
          {week && onRename
            ? <div className="flex min-w-0 flex-wrap items-center gap-x-2.5 gap-y-1 px-1.5">
              <TrainingTitle className="m-0 text-sm font-semibold leading-snug focus:outline-none" compact editable fallback={course.title} headingRef={headingRef} onCommit={onRename} openClassName="w-full" value={title} />
            </div>
            : <h1 className="m-0 text-sm font-semibold leading-snug focus:outline-none" ref={headingRef} tabIndex={-1}>
              {/* where the plan holds it, the training's own name is only read */}
              {week ? title : <InlineText className="font-semibold" disabled={busy || locks.details} label="Renomear treinamento" onCommit={actions.onTitle} value={title || course.title} />}
            </h1>}
          <div className="flex flex-wrap items-center gap-2 px-1.5 text-xs text-muted-foreground">
            {week
              ? <Badge variant="default">Treinamento da empresa</Badge>
              : <Badge variant={status === 'Published' ? 'default' : 'warning'}>{statusLabels[status]}</Badge>}
            <span>{pluralize(house.length, 'vídeo', 'vídeos')}{extrasSuffix(course.videos.length - house.length)}</span>
          </div>
        </div>
      </header>

      <div className="flex flex-wrap items-baseline justify-between gap-x-3 gap-y-0.5 border-b border-border px-4 py-2.5 text-xs text-muted-foreground">
        <h2 className="m-0 text-xs font-medium text-muted-foreground" id="ce-track-title">Vídeos do treinamento</h2>
        {flatItems.length > 0 && (
          <span className="tabular-nums">
            {pluralize(groups.length, 'título', 'títulos')} · {formatDuration(totalMilliseconds)}{gameCount > 0 && ` · ${pluralize(gameCount, 'jogo', 'jogos')}`}
          </span>
        )}
      </div>

      {tasting && <div className="grid justify-items-start gap-2.5 border-b border-border bg-forest-deep bg-[radial-gradient(120%_160%_at_100%_0%,#226050_0%,#12332c_46%,#0b241f_100%)] px-4 py-3.5 text-white" role="status">
        <p className="m-0 text-sm leading-snug font-semibold">Este conteúdo está disponível a partir do plano Prata</p>
        <p className="m-0 text-xs leading-snug text-white/75">Pode mexer à vontade: é uma demonstração, e nada fica salvo.</p>
        <button className={cn('m-0 inline-flex min-h-9 cursor-pointer items-center rounded-lg border-0 px-3.5 text-[0.8125rem] font-bold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white', metalButton.Prata)} onClick={() => locks.onLocked?.('grid')} type="button">Fazer upgrade para o Prata</button>
      </div>}
      {lockNote && !tasting && <p className="m-0 border-b border-border bg-muted px-4 py-2 text-xs leading-snug text-muted-foreground" role="status">{lockNote}</p>}
      {flatItems.length === 0 ? (
        <div className="m-4 grid justify-items-start gap-3 rounded-md border border-dashed border-input p-4 text-sm leading-relaxed text-muted-foreground">
          <p className="m-0">Este treinamento ainda não tem vídeos. Escolha os vídeos do dia na biblioteca.</p>
          <Button disabled={gridBusy} onClick={() => actions.onAddVideo('')} size="sm">Adicionar vídeo</Button>
        </div>
      ) : (
        <div className="grid gap-2 p-3">
          {groups.map((group, groupIndex) => {
            const groupVideos = group.items.flatMap((item) => (item.kind === 'video' && !isExtra(item.video) ? [item.video] : []));
            const groupMs = groupVideos.reduce((sum, video) => sum + video.durationMilliseconds, 0);
            const groupGames = gamesIn(group.items);
            const groupKey = group.id || String(groupIndex);
            const isCollapsed = collapsed.has(groupKey);
            // a game is placed by the videos that come before it: a new one goes after the last video of the título
            const lastVideo = [...group.items].reverse().find((item) => item.kind === 'video');
            const endSlot = lastVideo?.kind === 'video' ? lastVideo.videoIndex + 1 : null;
            // as on the board of days: a título takes so many games between its videos
            const full = group.items.filter((item) => item.kind === 'activity').length >= maxGameRows;
            return (
              <section aria-label={group.title} className="grid gap-0.5" key={groupKey}>
                <div className="group/title flex items-center gap-1 rounded-md bg-accent py-1.5 pl-1 pr-2">
                  <button
                    aria-expanded={!isCollapsed}
                    aria-label={isCollapsed ? `Mostrar vídeos de ${group.title}` : `Recolher vídeos de ${group.title}`}
                    className="relative m-0 grid size-6 min-h-0 shrink-0 cursor-pointer place-items-center rounded-sm border-0 bg-transparent p-0 text-primary hover:bg-card"
                    onClick={() => toggleGroup(groupKey)}
                    title={isCollapsed ? 'Mostrar vídeos' : 'Recolher'}
                    type="button"
                  >
                    <span
                      aria-hidden="true"
                      className={cn(
                        'text-[0.6875rem] font-bold tabular-nums transition-opacity',
                        'group-hover/title:opacity-0 group-focus-within/title:opacity-0 max-[860px]:opacity-0',
                        isCollapsed && 'opacity-0',
                      )}
                    >
                      {groupIndex + 1}
                    </span>
                    <ChevronRight
                      aria-hidden="true"
                      className={cn(
                        'absolute inset-0 m-auto size-4 opacity-0 transition-[opacity,rotate] duration-150',
                        'group-hover/title:opacity-100 group-focus-within/title:opacity-100 max-[860px]:opacity-100',
                        isCollapsed ? 'opacity-100' : 'rotate-90',
                      )}
                    />
                  </button>
                  <div className="min-w-0 flex-1">
                    <InlineText className="font-semibold" disabled={gridBusy || !group.id} label={`Nome do título ${groupIndex + 1}`}
                      onCommit={(value) => actions.onRenameLesson(group.id, value)} value={group.title} />
                    <span className="block px-1.5 text-xs tabular-nums text-muted-foreground">
                      {pluralize(groupVideos.length, 'vídeo', 'vídeos')} · {formatDuration(groupMs)}{groupGames > 0 && ` · ${pluralize(groupGames, 'jogo', 'jogos')}`}
                    </span>
                  </div>
                  {group.id && <span className="flex shrink-0 gap-0.5 opacity-0 transition-opacity group-hover/title:opacity-100 group-focus-within/title:opacity-100 max-[860px]:opacity-100">
                    <MiniButton disabled={gridBusy || groupIndex === 0} label={`Mover ${group.title} para cima`} onClick={() => actions.onMoveLesson(group.id, -1)}>↑</MiniButton>
                    <MiniButton disabled={gridBusy || groupIndex === groups.length - 1} label={`Mover ${group.title} para baixo`} onClick={() => actions.onMoveLesson(group.id, 1)}>↓</MiniButton>
                    <MiniButton danger disabled={gridBusy || groups.length === 1} label={`Remover o título ${group.title}`} onClick={() => actions.onRemoveLesson(group.id)}>×</MiniButton>
                  </span>}
                </div>
                {!isCollapsed && (
                  <div className="ml-4 grid gap-0.5 border-l border-border pl-2">
                    <ol aria-label={`Vídeos de ${group.title}`} className="m-0 mt-1 grid list-none gap-0.5 p-0">
                      {group.items.map((item) => {
                        const selected = item.key === selectedKey;
                        const flatIndex = item.kind === 'video' ? flatVideoIds.indexOf(item.video.id) : flatItems.indexOf(item);
                        return (
                          <Fragment key={item.key}>
                          {/* the whole row takes the item to the preview; its name, arrows and cross keep their own click */}
                          <li
                            className={cn(
                              'group/item relative grid min-h-8 cursor-pointer grid-cols-[1.25rem_minmax(0,1fr)_auto] items-center gap-x-1 rounded-sm px-1 transition-colors',
                              selected ? 'bg-accent' : 'hover:bg-background',
                            )}
                            onClick={() => actions.onSelect(item.key)}
                          >
                            <span aria-hidden="true" className={cn('grid place-items-center text-xs tabular-nums', item.kind === 'activity' ? 'text-[#b07d00]' : 'text-muted-foreground')}>
                              {item.kind === 'video' ? item.videoIndex + 1 : <Gamepad2 className="size-3.5" />}
                            </span>
                            {item.kind === 'video' ? <>
                              <div className={cn('min-w-0', isExtra(item.video) && 'flex items-center gap-1.5')} onFocus={() => actions.onSelect(item.key)} role="presentation">
                                <InlineText
                                  className={selected ? 'font-medium' : undefined}
                                  disabled={gridBusy}
                                  label={`Título do vídeo ${item.videoIndex + 1}`}
                                  onCommit={(value) => actions.onRenameVideo(item.video.id, value)}
                                  value={item.title}
                                />
                                {isExtra(item.video) && <ExtraBadge />}
                              </div>
                              <span
                                className={cn(
                                  'col-start-3 row-start-1 inline-flex items-center justify-self-end gap-1.5 whitespace-nowrap text-xs tabular-nums text-muted-foreground max-[860px]:hidden',
                                  selected && 'invisible',
                                )}
                              >
                                {durationLabel(item.video)}
                              </span>
                              <span className={cn(rowActions, selected && 'flex')}>
                                <MiniButton disabled={gridBusy || flatIndex === 0} label={`Mover ${item.title} para cima`} onClick={() => actions.onMoveVideo(item.video.id, -1)}>↑</MiniButton>
                                <MiniButton disabled={gridBusy || flatIndex === flatVideoIds.length - 1} label={`Mover ${item.title} para baixo`} onClick={() => actions.onMoveVideo(item.video.id, 1)}>↓</MiniButton>
                                <MiniButton danger disabled={gridBusy} label={`Remover ${item.title} do treinamento`} onClick={() => actions.onRemoveVideo(item.video.id)}>×</MiniButton>
                              </span>
                            </> : <>
                              <button
                                aria-pressed={selected}
                                className={cn('m-0 min-h-0 cursor-pointer truncate border-0 bg-transparent px-1.5 py-1.5 text-left text-sm leading-snug text-foreground', selected && 'font-medium')}
                                onClick={() => actions.onSelect(item.key)}
                                title={`${gameTypeLabel(item.module)} · ${item.title}`}
                                type="button"
                              >
                                {item.title}
                              </button>
                              {/* a game moves like a video: past a video it changes place, past another game it changes turn */}
                              <span className={cn(rowActions, selected && 'flex')}>
                                <MiniButton disabled={actBusy || flatIndex === 0} label={`Mover ${item.title} para cima`} onClick={() => actions.onMoveActivity(placementOf(item), -1)}>↑</MiniButton>
                                <MiniButton disabled={actBusy || flatIndex === flatItems.length - 1} label={`Mover ${item.title} para baixo`} onClick={() => actions.onMoveActivity(placementOf(item), 1)}>↓</MiniButton>
                                <MiniButton danger disabled={actBusy} label={`Tirar ${item.title} do treinamento`} onClick={() => actions.onRemoveActivity(placementOf(item))}>×</MiniButton>
                              </span>
                            </>}
                          </li>
                          {/* the games that stop this video, under it, each at its moment: taking the video to the preview is where they are changed */}
                          {item.kind === 'video' && item.checkpoints.map((checkpoint) => (
                            <li key={checkpoint.id}>
                              <button
                                aria-label={`Jogo no meio de ${item.title}, aos ${momentOf(checkpoint.timeMilliseconds)}: ${checkpoint.module.title}`}
                                className="m-0 flex min-h-6 w-full cursor-pointer items-center gap-1.5 rounded-sm border-0 bg-transparent py-0.5 pl-6 pr-1 text-left text-xs text-muted-foreground transition-colors hover:text-foreground"
                                onClick={() => actions.onSelect(item.key)}
                                title={`No meio do vídeo, aos ${momentOf(checkpoint.timeMilliseconds)}: ${checkpoint.module.title}`}
                                type="button"
                              >
                                <CornerDownRight aria-hidden="true" className="size-3.5 shrink-0 opacity-50" />
                                <span className="shrink-0 rounded-full bg-warning-soft px-1.5 font-mono text-[0.6875rem] font-semibold tabular-nums text-warning">{momentOf(checkpoint.timeMilliseconds)}</span>
                                <span className="min-w-0 truncate">{checkpoint.module.title}</span>
                              </button>
                            </li>
                          ))}
                          </Fragment>
                        );
                      })}
                    </ol>
                    <div className="flex flex-wrap items-center gap-x-4 pl-1">
                      <button className={addLink} disabled={gridBusy} onClick={() => actions.onAddVideo(group.id)} type="button">
                        <CirclePlus aria-hidden="true" className="size-4" /> Novo vídeo
                      </button>
                      {endSlot !== null && (
                        <button className={addLink} disabled={locks.activities && locks.onLockedGames ? busy : actBusy || full} onClick={() => (locks.activities && locks.onLockedGames ? locks.onLockedGames() : actions.onAddActivity(endSlot))}
                          title={locks.activities ? 'Disponível no plano Diamante' : full ? `Já são ${maxGameRows} jogos aqui, o máximo` : 'O jogo entra no fim; as setas levam para onde você quiser'} type="button">
                          <Gamepad2 aria-hidden="true" className="size-4" /> Novo jogo {locks.activities && locks.onLockedGames && <PlanTag compact plan="Diamante" />}
                        </button>
                      )}
                    </div>
                  </div>
                )}
              </section>
            );
          })}
          <Button className="justify-self-start" disabled={gridBusy} onClick={actions.onAddLesson} size="sm" variant="outline">
            <CirclePlus /> Novo título
          </Button>
        </div>
      )}

      {!week && <footer className="mt-auto flex border-t border-border px-4 py-3">
        <Button disabled={busy} onClick={actions.onDuplicate} size="sm" variant="outline">Duplicar treinamento</Button>
      </footer>}
    </section>
  );
}

const momentOf = (milliseconds: number) => {
  const total = Math.floor(milliseconds / 1000);
  return `${String(Math.floor(total / 60)).padStart(2, '0')}:${String(total % 60).padStart(2, '0')}`;
};

function MiniButton({ label, danger = false, disabled, onClick, children }: {
  label: string;
  danger?: boolean;
  disabled: boolean;
  onClick: () => void;
  children: string;
}) {
  return (
    <button
      aria-label={label}
      className={cn(
        'm-0 grid size-6 min-h-0 cursor-pointer place-items-center rounded-sm border-0 bg-transparent p-0 text-sm text-muted-foreground',
        'hover:bg-card disabled:cursor-default disabled:opacity-35',
        danger ? 'hover:text-destructive' : 'hover:text-primary',
      )}
      disabled={disabled}
      // the row under it selects on a click: this one only does its own thing
      onClick={(event) => { event.stopPropagation(); onClick(); }}
      type="button"
    >
      {children}
    </button>
  );
}

function CourseThumb({ coverUrl, title }: { coverUrl: string | null; title: string }) {
  if (coverUrl) return <img alt="" className="size-11 shrink-0 rounded-sm object-cover" src={coverUrl} />;
  const initials = title.trim().split(/\s+/).slice(0, 2).map((word) => word[0]?.toUpperCase() ?? '').join('');
  return (
    <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-sm bg-[linear-gradient(140deg,var(--brand-primary),var(--learner-forest,#12332c))] text-sm font-bold text-white">
      {initials || 'S'}
    </span>
  );
}
