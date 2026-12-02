import { useEffect, useMemo, useRef, useState } from 'react';
import {
  setCourseCategory,
  setCourseReadySipat,
  setPlatformCourseModules,
  setPlatformCourseStructure,
  setVideoCheckpoints,
  isExternal,
  type CourseLessonDraft,
  type CourseModulePlacement,
  updatePlatformCourse,
  type GameModule,
  type PlatformCourse,
  type PlatformCourseStatus,
  type PlatformLibraryVideo,
} from '../api';
import { Dialog } from '@/components/ui/dialog';
import GamePickerDialog, { type GameTarget } from './GamePickerDialog';
import AddVideoDialog from './AddVideoDialog';
import CourseConfigureStep, { type CourseSettingsValues } from './CourseConfigureStep';
import CourseEditorFrame, { type CourseEditorStep } from './CourseEditorFrame';
import CourseOutlinePanel, { type EditorLocks, type OutlineActions } from './CourseOutlinePanel';
import { CourseCoverEditor } from './CourseMediaForms';
import CoursePreviewCanvas, { type PreviewSize } from './CoursePreviewCanvas';
import CourseItemBar, { type ItemBarActions } from './CourseItemBar';
import CoursePublishStep from './CoursePublishStep';
import { getCourseDescription, getErrorMessage } from './courseFormat';
import { buildTrack, groupTrackByLesson, lessonAt, moveActivity, placementsAfterMove, removeActivity } from './courseTrack';
import { maxGameRows } from '@/sipatBuilder/model';
import {
  addLesson, addVideoToLesson, moveLesson, moveVideoInStructure,
  removeLesson, removeVideo, renameLesson, retitleVideo, toDrafts,
} from './courseStructure';

function settingsFrom(course: PlatformCourse): CourseSettingsValues {
  return {
    title: course.title,
    description: getCourseDescription(course.description),
    gamificationEnabled: course.gamificationEnabled,
    gameType: course.gameType,
    categoryId: course.categoryId ?? null,
    readySipat: course.isReadySipat ?? false,
  };
}

const sameSettings = (a: CourseSettingsValues, b: CourseSettingsValues) =>
  a.title === b.title && a.description === b.description
  && a.gamificationEnabled === b.gamificationEnabled && a.gameType === b.gameType && a.categoryId === b.categoryId && a.readySipat === b.readySipat;

export default function CourseEditor({
  course,
  error,
  library,
  modules,
  onBack,
  onChanged,
  onDuplicate,
  onError,
  week,
  locks,
}: {
  course: PlatformCourse;
  error: string;
  library: PlatformLibraryVideo[];
  modules: GameModule[];
  /** Leaves the editor; `saved` when it was by the button that saves. */
  onBack: (saved: boolean) => void | Promise<void>;
  /** Something was saved; `delivers` is false for what the participants get without a delivery (the name). */
  onChanged: (message: string, delivers?: boolean) => Promise<void>;
  onDuplicate: () => void;
  onError: (message: string) => void;
  /** The training is the week of a SIPAT (its Títulos are the days): the editor only edits, saves and goes back. */
  week?: { sipatTitle: string; companyName: string };
  /** What the company's plan does not let it change (a company's own training); absent for the operation. */
  locks?: EditorLocks;
}) {
  const [values, setValues] = useState(() => settingsFrom(course));
  const [savedValues, setSavedValues] = useState(() => settingsFrom(course));
  const [status, setStatus] = useState<PlatformCourseStatus>(course.status);
  const [step, setStep] = useState<CourseEditorStep>('edit');
  const [isSaving, setIsSaving] = useState(false);
  const [isMediaBusy, setIsMediaBusy] = useState(false);
  const [activeDialog, setActiveDialog] = useState<'video' | null>(null);
  const [addTarget, setAddTarget] = useState<string | null>(null);
  const [gameTarget, setGameTarget] = useState<GameTarget | null>(null);
  const preview = useRef<HTMLElement>(null);
  const [previewSize, setPreviewSize] = useState<PreviewSize>('desktop');
  const [coverOpen, setCoverOpen] = useState(false);
  const [selectedKey, setSelectedKey] = useState<string | null>(
    () => (course.videos[0] ? `video-${course.videos[0].id}` : null),
  );
  const heading = useRef<HTMLHeadingElement>(null);

  const busy = isSaving || isMediaBusy;
  const dirty = !sameSettings(values, savedValues);
  const track = useMemo(() => buildTrack(course, modules), [course, modules]);
  const groups = useMemo(() => groupTrackByLesson(course, track), [course, track]);
  const foundIndex = track.findIndex((item) => item.key === selectedKey);
  // what was selected is gone (taken out of the training): the selection stays at that place of the order
  const lastIndex = useRef(0);
  const selectedIndex = foundIndex >= 0 ? foundIndex : Math.min(lastIndex.current, Math.max(0, track.length - 1));
  useEffect(() => { lastIndex.current = selectedIndex; }, [selectedIndex]);
  const selectedItem = track[selectedIndex];
  const linkedIds = course.videos.map((video) => video.id);
  const availableVideos = library.filter((item) => item.video.status === 'Ready' && !linkedIds.includes(item.video.id));

  useEffect(() => { heading.current?.focus(); }, []);

  async function saveCourse(nextStatus: PlatformCourseStatus = status): Promise<boolean> {
    onError('');
    if (!values.title.trim()) {
      onError('Informe o nome do treinamento antes de salvar.');
      return false;
    }
    setIsSaving(true);
    try {
      const saved = await updatePlatformCourse(course.id, {
        title: values.title.trim(),
        description: values.description.trim() || null,
        status: nextStatus,
        gamificationEnabled: values.gamificationEnabled,
        gameType: values.gameType,
      });
      if ((saved.categoryId ?? null) !== values.categoryId) await setCourseCategory(course.id, values.categoryId);
      if (!course.tenantId && (saved.isReadySipat ?? false) !== values.readySipat) await setCourseReadySipat(course.id, values.readySipat);
      const next = settingsFrom({ ...saved, categoryId: values.categoryId, isReadySipat: values.readySipat });
      setValues(next);
      setSavedValues(next);
      setStatus(saved.status);
      await onChanged('As alterações do treinamento foram salvas.');
      return true;
    } catch (saveError) {
      onError(getErrorMessage(saveError));
      return false;
    } finally {
      setIsSaving(false);
    }
  }

  // a new name on its way to the server; answers whether it got there
  const naming = useRef<Promise<boolean> | null>(null);
  /** The name of a company's training is saved by itself, as soon as it is typed. */
  function rename(title: string): Promise<void> {
    const before = naming.current;
    const renaming = (async () => {
      await before;
      const { description, status: stage, gamificationEnabled, gameType } = course;
      const saved = await updatePlatformCourse(course.id, { title, description, status: stage, gamificationEnabled, gameType });
      const named = (current: CourseSettingsValues) => ({ ...current, title: saved.title });
      setValues(named);
      setSavedValues(named);
      // saved: a page that could not be read again says so by itself
      await onChanged('Nome do treinamento trocado.', false).catch(() => undefined);
    })();
    const queued: Promise<boolean> = renaming.then(() => true, () => false).finally(() => { if (naming.current === queued) naming.current = null; });
    naming.current = queued;
    return renaming;
  }

  /** A published training is delivered on the way out: the editor waits for it, and for a name just typed (refused, it is in its field). */
  async function leave(saved: boolean) {
    setIsSaving(true);
    try {
      if (naming.current && !(await naming.current)) return;
      await onBack(saved);
    } finally { setIsSaving(false); }
  }

  /** On a plan that holds it, what was tried is not kept: it offers the upgrade instead. Says whether it did. */
  function held(what: 'details' | 'grid' | 'activities'): boolean {
    if (!locks?.[what] || !locks.onLocked) return false;
    setActiveDialog(null);
    setGameTarget(null);
    locks.onLocked(what === 'activities' ? 'games' : what === 'details' ? 'cover' : 'grid');
    return true;
  }

  async function changeStructure(drafts: CourseLessonDraft[], message: string) {
    if (held('grid')) return;
    onError('');
    setIsMediaBusy(true);
    try {
      await setPlatformCourseStructure(course.id, drafts);
      await onChanged(message);
      setActiveDialog(null);
    } catch (changeError) {
      onError(getErrorMessage(changeError));
    } finally {
      setIsMediaBusy(false);
    }
  }

  const drafts = () => toDrafts(course);
  // what a título is called where it is said to the person: a day, in the week of a company's training
  const place = week ? 'dia' : 'título';

  const outlineActions: OutlineActions = {
    onSelect: setSelectedKey,
    onTitle: (title) => setValues((current) => ({ ...current, title })),
    onAddLesson: () => void changeStructure(addLesson(drafts()), 'O título foi criado.'),
    onAddVideo: (lessonId) => {
      setAddTarget(lessonId);
      openDialog('video');
    },
    onRenameLesson: (lessonId, title) => void changeStructure(renameLesson(drafts(), lessonId, title), 'O nome do título foi atualizado.'),
    onMoveLesson: (lessonId, offset) => void changeStructure(moveLesson(drafts(), lessonId, offset), 'A ordem dos títulos foi atualizada.'),
    onRemoveLesson: (lessonId) => {
      const lesson = groups.find((group) => group.id === lessonId);
      const videos = lesson?.items.filter((item) => item.kind === 'video').length ?? 0;
      if (held('grid')) return;
      if (videos > 0 && !window.confirm(`Remover o título "${lesson?.title}" e tirar ${videos} vídeo(s) do treinamento? Eles continuam na biblioteca.`)) return;
      void changeStructure(removeLesson(drafts(), lessonId), 'O título foi removido; os vídeos continuam na biblioteca.');
    },
    onRenameVideo: (videoId, title) => void changeStructure(retitleVideo(drafts(), videoId, title), 'O título do vídeo foi atualizado neste treinamento.'),
    // what is moved stays in hand: selected, with its arrows showing for the next step
    onMoveVideo: (videoId, offset) => {
      setSelectedKey(`video-${videoId}`);
      void changeStructure(moveVideoInStructure(drafts(), videoId, offset), 'A ordem dos vídeos foi atualizada.');
    },
    onRemoveVideo: (videoId) => {
      if (held('grid')) return;
      const video = course.videos.find((item) => item.id === videoId);
      const games = video?.checkpoints.length ?? 0;
      // the last video of a título takes the games that come after it too: without videos there is no place for them
      const titulo = groups.find((group) => group.items.some((item) => item.kind === 'video' && item.video.id === videoId));
      const alone = titulo?.items.filter((item) => item.kind === 'video').length === 1;
      if (alone && titulo.items.some((item) => item.kind === 'activity')) {
        if (!window.confirm(`Tirar “${video?.title}” do treinamento? “${titulo.title}” fica sem vídeos, e os jogos que estão nele saem junto.`)) return;
        void changeStructure(removeVideo(drafts(), videoId), 'O vídeo foi removido do treinamento; continua na biblioteca.');
        return;
      }
      // the games in the middle of a video leave the training with it: that is asked first
      if (games > 0 && !window.confirm(`Tirar “${video?.title}” do treinamento? ${games === 1 ? 'O jogo que está no meio dele sai junto.' : `Os ${games} jogos que estão no meio dele saem junto.`}`)) return;
      void changeStructure(removeVideo(drafts(), videoId), 'O vídeo foi removido do treinamento; continua na biblioteca.');
    },
    onMoveActivity: (placementIndex, delta) => {
      const placements = moveActivity(course, placementIndex, delta);
      const after = placementsAfterMove(course, placementIndex, delta);
      const from = course.modules[placementIndex];
      if (!placements || !after || !from) return;
      const at = after(placementIndex);
      // as on the board of days: a game sits on a título once, and a título takes so many games
      const target = lessonAt(course, placements[at].afterVideoCount);
      if (target && target.id !== lessonAt(course, from.afterVideoCount)?.id) {
        const there = placements.filter((item, index) => index !== at && lessonAt(course, item.afterVideoCount)?.id === target.id);
        if (there.some((item) => item.moduleId === from.moduleId)) {
          onError(`Este jogo já está em “${target.title}”. Um jogo entra uma vez só em cada ${place}.`);
          return;
        }
        if (there.length >= maxGameRows) {
          onError(`“${target.title}” já tem ${maxGameRows} jogos, o máximo de um ${place}.`);
          return;
        }
      }
      void saveActivities(placements, 'O jogo mudou de lugar.', () => setSelectedKey(`activity-${at}-${from.moduleId}`));
    },
    onRemoveActivity: (placementIndex) => void saveActivities(removeActivity(course, placementIndex), 'O jogo saiu do treinamento; continua na lista de jogos.',
      // the games after it come one place up in the training's list; the selection goes with the one it was on
      () => setSelectedKey((current) => {
        const match = /^activity-(\d+)-(.+)$/.exec(current ?? '');
        return match && Number(match[1]) > placementIndex ? `activity-${Number(match[1]) - 1}-${match[2]}` : current;
      })),
    onAddActivity: (afterVideoCount) => {
      onError('');
      const titulo = groups.find((group) => group.items.some((item) => item.kind === 'video' && item.videoIndex === afterVideoCount - 1));
      setGameTarget({
        kind: 'after', position: afterVideoCount,
        label: `O jogo entra no fim de “${titulo?.title ?? 'o treinamento'}”. Depois, as setas da lista levam para onde você quiser.`,
        taken: titulo?.items.flatMap((item) => (item.kind === 'activity' ? [item.module.id] : [])) ?? [],
        takenNote: `Já está neste ${place}`,
      });
    },
    onDuplicate: () => {
      if (!dirty || window.confirm('Há alterações não salvas. Deseja duplicar a versão salva?')) onDuplicate();
    },
  };

  const itemBarActions: ItemBarActions = {
    onAddCheckpoint: (videoId) => {
      const video = course.videos.find((item) => item.id === videoId);
      if (!video || isExternal(video)) return;
      onError('');
      // starts at the moment the preview is paused at, or in the middle of a video that was not played yet
      const playing = preview.current?.querySelector('video')?.currentTime ?? 0;
      setGameTarget({
        kind: 'during', videoId, videoTitle: video.title, durationSeconds: video.durationMilliseconds / 1000, startSeconds: playing || video.durationMilliseconds / 2000,
        taken: video.checkpoints.map((checkpoint) => checkpoint.moduleId),
      });
    },
    onRemoveCheckpoint: (videoId, index) => {
      const video = course.videos.find((item) => item.id === videoId);
      if (video) void saveCheckpoints(videoId, video.checkpoints.filter((_, itemIndex) => itemIndex !== index), 'O jogo saiu do vídeo; continua na lista de jogos.');
    },
    onRestoreTitle: (videoId) => void changeStructure(retitleVideo(drafts(), videoId, null), 'O vídeo voltou ao título da biblioteca.'),
  };

  /**
   * The training's activities, saved as given (moved or one taken out). A game is known in the list by its place among
   * the training's games, which such a change moves: `reselect` puts the selection back on the right one.
   */
  async function saveActivities(placements: CourseModulePlacement[], message: string, reselect: () => void) {
    if (held('activities')) return;
    onError('');
    setIsMediaBusy(true);
    try {
      await setPlatformCourseModules(course.id, placements);
      await onChanged(message);
      reselect();
    } catch (activityError) {
      onError(getErrorMessage(activityError));
    } finally {
      setIsMediaBusy(false);
    }
  }

  /** The games that stop a video, saved as given. */
  async function saveCheckpoints(videoId: string, items: { timeMilliseconds: number; moduleId: string }[], message: string) {
    if (held('activities')) return;
    onError('');
    setIsMediaBusy(true);
    try {
      await setVideoCheckpoints(course.id, videoId, items);
      await onChanged(message);
    } catch (checkpointError) {
      onError(getErrorMessage(checkpointError));
    } finally {
      setIsMediaBusy(false);
    }
  }

  async function addActivity(moduleId: string, timeMilliseconds?: number) {
    if (!gameTarget) return;
    onError('');
    setIsMediaBusy(true);
    try {
      if (gameTarget.kind === 'during') {
        const video = course.videos.find((item) => item.id === gameTarget.videoId);
        const items = [...(video?.checkpoints ?? []), { timeMilliseconds: timeMilliseconds ?? 1000, moduleId }].sort((a, b) => a.timeMilliseconds - b.timeMilliseconds);
        await setVideoCheckpoints(course.id, gameTarget.videoId, items);
        await onChanged('O jogo foi colocado no meio do vídeo.');
      } else {
        await setPlatformCourseModules(course.id, [...course.modules, { moduleId, afterVideoCount: gameTarget.position }]);
        await onChanged('O jogo entrou no treinamento. Use as setas da lista para mudar o lugar.');
        // the new game shows on the preview, selected in the list with its arrows at hand
        setSelectedKey(`activity-${course.modules.length}-${moduleId}`);
      }
      setGameTarget(null);
    } catch (activityError) {
      onError(getErrorMessage(activityError));
    } finally {
      setIsMediaBusy(false);
    }
  }

  function linkVideo(videoId: string) {
    const current = drafts();
    const base = current.length > 0 ? current : addLesson([]);
    const target = base.some((lesson) => lesson.id === addTarget) ? addTarget : base[base.length - 1].id;
    void changeStructure(addVideoToLesson(base, target, videoId), 'O vídeo foi vinculado ao treinamento.');
  }

  function openDialog(dialog: 'video') {
    onError('');
    setActiveDialog(dialog);
  }

  return (
    <CourseEditorFrame busy={busy} dirty={dirty} onBack={() => void leave(false)} onStep={setStep} step={step} week={week}
      // the structure (títulos, videos, activities) saves as it changes; the week button saves the rest and goes back
      onSave={() => void (week ? (dirty ? saveCourse() : Promise.resolve(true)).then((ok) => { if (ok) void leave(true); }) : saveCourse())}>
      {error && !activeDialog && !gameTarget && (
        <p className="fixed left-1/2 top-[4.75rem] z-[25] m-0 max-w-[min(36rem,calc(100%-2rem))] -translate-x-1/2 rounded-md bg-destructive-soft px-4 py-2.5 text-sm font-medium text-destructive shadow-overlay" role="alert">{error}</p>
      )}

      {step === 'edit' && (
        <div className="grid min-h-0 grid-cols-[minmax(17rem,23rem)_minmax(0,1fr)] motion-safe:*:animate-arrive *:nth-2:[animation-delay:70ms] max-[1180px]:min-h-auto max-[1180px]:grid-cols-[minmax(15rem,18rem)_minmax(0,1fr)] max-[860px]:grid-cols-1">
          <CourseOutlinePanel
            actions={outlineActions}
            busy={busy}
            course={course}
            groups={groups}
            headingRef={heading}
            selectedKey={selectedItem?.key ?? null}
            status={status}
            onRename={week && !locks?.details ? rename : undefined}
            title={week ? week.sipatTitle : values.title}
            week={!!week}
            locks={locks}
            onCover={week ? () => { if (!held('details')) setCoverOpen(true); } : undefined}
          />
          <CoursePreviewCanvas
            containerRef={preview}
            itemBar={<CourseItemBar actions={itemBarActions} busy={busy} item={selectedItem} locks={locks} />}
            onSelectIndex={(index) => setSelectedKey(track[index]?.key ?? null)}
            onSize={setPreviewSize}
            selectedIndex={selectedIndex}
            size={previewSize}
            track={track}
          />
        </div>
      )}

      {step === 'configure' && (
        <CourseConfigureStep
          busy={busy}
          course={course}
          headingRef={heading}
          isSaving={isSaving}
          onBusyChange={setIsMediaBusy}
          onChange={(patch) => setValues((current) => ({ ...current, ...patch }))}
          onChanged={onChanged}
          onError={onError}
          onSubmit={() => void saveCourse()}
          status={status}
          values={values}
        />
      )}

      {step === 'publish' && (
        <CoursePublishStep
          busy={busy}
          dirty={dirty}
          isSaving={isSaving}
          course={course}
          description={values.description}
          gamificationEnabled={values.gamificationEnabled}
          headingRef={heading}
          onPublish={() => void saveCourse('Published')}
          onReviewSettings={() => setStep('configure')}
          onUnpublish={() => {
            if (window.confirm('Voltar este treinamento para rascunho? Ele deixará de aparecer no catálogo.')) void saveCourse('Draft');
          }}
          status={status}
          title={values.title}
        />
      )}

      {coverOpen && (
        <Dialog description="A foto aparece no card do treinamento." onClose={() => setCoverOpen(false)} title="Capa do treinamento">
          <CourseCoverEditor course={course} onBusyChange={setIsMediaBusy} onChanged={onChanged} onError={onError} />
        </Dialog>
      )}

      {gameTarget && (
        <GamePickerDialog
          busy={isMediaBusy}
          error={error}
          modules={modules}
          onClose={() => setGameTarget(null)}
          onPick={(moduleId, time) => void addActivity(moduleId, time)}
          target={gameTarget}
        />
      )}

      {activeDialog === 'video' && (
        <AddVideoDialog
          availableVideos={availableVideos}
          busy={isMediaBusy}
          courseId={course.id}
          libraryOnly={!!locks}
          error={error}
          onBusyChange={setIsMediaBusy}
          onClose={() => setActiveDialog(null)}
          onError={onError}
          onLink={linkVideo}
          onQueued={() => setActiveDialog(null)}
        />
      )}

    </CourseEditorFrame>
  );
}
