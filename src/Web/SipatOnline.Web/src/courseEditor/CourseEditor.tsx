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
import CourseGamesSection from '../CourseGamesSection';
import GamePickerDialog, { type GameTarget } from './GamePickerDialog';
import AddVideoDialog from './AddVideoDialog';
import CourseConfigureStep, { type CourseSettingsValues } from './CourseConfigureStep';
import CourseEditorFrame, { type CourseEditorStep } from './CourseEditorFrame';
import CourseOutlinePanel, { type EditorLocks, type OutlineActions } from './CourseOutlinePanel';
import { CourseCoverEditor } from './CourseMediaForms';
import CoursePreviewCanvas, { type PreviewSize } from './CoursePreviewCanvas';
import CoursePropertiesPanel from './CoursePropertiesPanel';
import CoursePublishStep from './CoursePublishStep';
import { getCourseDescription, getErrorMessage } from './courseFormat';
import { buildTrack, groupTrackByLesson, moveActivity, removeActivity } from './courseTrack';
import {
  addLesson, addVideoToLesson, describeLesson, moveLesson, moveVideoInStructure,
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
  onBack: () => void;
  onChanged: (message: string) => Promise<void>;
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
  const [activeDialog, setActiveDialog] = useState<'video' | 'games' | null>(null);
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
  const selectedLessonIndex = groups.findIndex((group) => selectedKey === `lesson-${group.id}`);
  const selectedLesson = selectedLessonIndex >= 0 ? groups[selectedLessonIndex] : undefined;
  const foundIndex = selectedLesson
    ? track.findIndex((item) => selectedLesson.items.includes(item))
    : track.findIndex((item) => item.key === selectedKey);
  const selectedIndex = foundIndex >= 0 ? foundIndex : 0;
  const selectedItem = selectedLesson ? undefined : track[selectedIndex];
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

  async function changeStructure(drafts: CourseLessonDraft[], message: string) {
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
      if (videos > 0 && !window.confirm(`Remover o título "${lesson?.title}" e tirar ${videos} vídeo(s) do treinamento? Eles continuam na biblioteca.`)) return;
      void changeStructure(removeLesson(drafts(), lessonId), 'O título foi removido; os vídeos continuam na biblioteca.');
    },
    onRenameVideo: (videoId, title) => void changeStructure(retitleVideo(drafts(), videoId, title), 'O título do vídeo foi atualizado neste treinamento.'),
    onMoveVideo: (videoId, offset) => void changeStructure(moveVideoInStructure(drafts(), videoId, offset), 'A ordem dos vídeos foi atualizada.'),
    onRemoveVideo: (videoId) => void changeStructure(removeVideo(drafts(), videoId), 'O vídeo foi removido do treinamento; continua na biblioteca.'),
    onManageActivities: () => openDialog('games'),
    onMoveActivity: (placementIndex, delta) => {
      const placements = moveActivity(course, placementIndex, delta);
      if (placements) void saveActivities(placements, 'A atividade mudou de lugar.');
    },
    onRemoveActivity: (placementIndex) => void saveActivities(removeActivity(course, placementIndex), 'A atividade saiu do treinamento; o jogo continua na lista de jogos.'),
    onAddActivity: (afterVideoCount) => {
      onError('');
      const before = course.videos[afterVideoCount - 1]?.title;
      setGameTarget({
        kind: 'after', position: afterVideoCount,
        label: afterVideoCount === 0 ? 'Antes do primeiro vídeo.' : `Logo depois de “${before ?? `vídeo ${afterVideoCount}`}”. A pessoa joga e segue; nada bloqueia o treinamento.`,
      });
    },
    onAddCheckpoint: (videoId) => {
      const video = course.videos.find((item) => item.id === videoId);
      if (!video || isExternal(video)) return;
      onError('');
      // starts at the moment the preview is showing, when it is this video that is in it
      const playing = selectedItem?.kind === 'video' && selectedItem.video.id === videoId ? preview.current?.querySelector('video')?.currentTime ?? 0 : 0;
      setGameTarget({ kind: 'during', videoId, videoTitle: video.title, durationSeconds: video.durationMilliseconds / 1000, startSeconds: playing || video.durationMilliseconds / 2000 });
    },
    onRemoveCheckpoint: (videoId, index) => {
      const video = course.videos.find((item) => item.id === videoId);
      if (video) void saveCheckpoints(videoId, video.checkpoints.filter((_, itemIndex) => itemIndex !== index), 'O jogo saiu do vídeo; continua na lista de jogos.');
    },
    onDuplicate: () => {
      if (!dirty || window.confirm('Há alterações não salvas. Deseja duplicar a versão salva?')) onDuplicate();
    },
  };

  /** The training's activities, saved as given (moved or one taken out). */
  async function saveActivities(placements: CourseModulePlacement[], message: string) {
    onError('');
    setIsMediaBusy(true);
    try {
      await setPlatformCourseModules(course.id, placements);
      await onChanged(message);
    } catch (activityError) {
      onError(getErrorMessage(activityError));
    } finally {
      setIsMediaBusy(false);
    }
  }

  /** The games that stop a video, saved as given. */
  async function saveCheckpoints(videoId: string, items: { timeMilliseconds: number; moduleId: string }[], message: string) {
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
        await onChanged('A atividade foi adicionada ao treinamento.');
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

  function openDialog(dialog: 'video' | 'games') {
    onError('');
    setActiveDialog(dialog);
  }

  return (
    <CourseEditorFrame busy={busy} dirty={dirty} onBack={onBack} onStep={setStep} step={step} week={week}
      // the structure (títulos, videos, activities) saves as it changes; the week button saves the rest and goes back
      onSave={() => void (week ? (dirty ? saveCourse() : Promise.resolve(true)).then((ok) => { if (ok) onBack(); }) : saveCourse())}>
      {error && !activeDialog && !gameTarget && (
        <p className="fixed left-1/2 top-[4.75rem] z-[25] m-0 max-w-[min(36rem,calc(100%-2rem))] -translate-x-1/2 rounded-md bg-destructive-soft px-4 py-2.5 text-sm font-medium text-destructive shadow-overlay" role="alert">{error}</p>
      )}

      {step === 'edit' && (
        <div className="grid min-h-0 grid-cols-[minmax(16rem,20rem)_minmax(0,1fr)_minmax(16rem,20rem)] motion-safe:*:animate-arrive *:nth-2:[animation-delay:70ms] *:nth-3:[animation-delay:140ms] max-[1180px]:min-h-auto max-[1180px]:grid-cols-[minmax(15rem,18rem)_minmax(0,1fr)] max-[860px]:grid-cols-1">
          <CourseOutlinePanel
            actions={outlineActions}
            busy={busy}
            course={course}
            groups={groups}
            headingRef={heading}
            selectedKey={selectedLesson ? `lesson-${selectedLesson.id}` : selectedItem?.key ?? null}
            status={status}
            title={week ? week.sipatTitle : values.title}
            week={!!week}
            locks={locks}
            onCover={week ? () => setCoverOpen(true) : undefined}
          />
          <CoursePreviewCanvas
            containerRef={preview}
            onSelectIndex={(index) => setSelectedKey(track[index]?.key ?? null)}
            onSize={setPreviewSize}
            selectedIndex={selectedIndex}
            size={previewSize}
            track={track}
          />
          <CoursePropertiesPanel
            actions={{
              onAddVideo: outlineActions.onAddVideo,
              onDescribeLesson: (lessonId, description) => void changeStructure(describeLesson(drafts(), lessonId, description), 'A descrição do título foi atualizada.'),
              onAddActivity: outlineActions.onAddActivity,
              onAddCheckpoint: outlineActions.onAddCheckpoint,
              onRemoveCheckpoint: outlineActions.onRemoveCheckpoint,
              onManageActivities: () => openDialog('games'),
              onRemoveVideo: outlineActions.onRemoveVideo,
              onRenameLesson: outlineActions.onRenameLesson,
              onRenameVideo: (videoId, title) => void changeStructure(retitleVideo(drafts(), videoId, title), 'O título do vídeo foi atualizado neste treinamento.'),
            }}
            busy={busy}
            locks={locks}
            item={selectedItem}
            lesson={selectedLesson}
            lessonIndex={selectedLessonIndex}
            position={selectedIndex}
            total={track.length}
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

      {activeDialog === 'games' && (
        <Dialog onClose={() => setActiveDialog(null)} size="lg" title="Atividades e perguntas">
          {error && <p className="m-0 mb-4 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
          <CourseGamesSection course={course} modules={modules} onChanged={onChanged} onError={onError} />
        </Dialog>
      )}
    </CourseEditorFrame>
  );
}
