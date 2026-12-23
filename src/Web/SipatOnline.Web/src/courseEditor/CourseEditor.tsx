import { useEffect, useRef, useState } from 'react';
import type { GameModule, PlatformCourse, PlatformLibraryVideo } from '../api';
import { Dialog } from '@/components/ui/dialog';
import GamePickerDialog from './GamePickerDialog';
import AddVideoDialog from './AddVideoDialog';
import CourseConfigureStep from './CourseConfigureStep';
import CourseEditorFrame, { type CourseEditorStep } from './CourseEditorFrame';
import CourseOutlinePanel from './CourseOutlinePanel';
import type { EditorLocks } from './outlineContract';
import { CourseCoverEditor } from './CourseMediaForms';
import CoursePreviewCanvas, { type PreviewSize } from './CoursePreviewCanvas';
import CourseItemBar from './CourseItemBar';
import CoursePublishStep from './CoursePublishStep';
import { itemBarActionsOf } from './itemBarActions';
import { outlineActionsOf } from './outlineActions';
import { useCourseChanges } from './useCourseChanges';
import { useCourseSettings } from './useCourseSettings';
import { useTrackSelection } from './useTrackSelection';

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
  const [step, setStep] = useState<CourseEditorStep>('edit');
  const preview = useRef<HTMLElement>(null);
  const [previewSize, setPreviewSize] = useState<PreviewSize>('desktop');
  const [coverOpen, setCoverOpen] = useState(false);
  const heading = useRef<HTMLHeadingElement>(null);

  const { values, setValues, status, isSaving, dirty, saveCourse, rename, leave } = useCourseSettings({ course, onBack, onChanged, onError });
  const { track, groups, selectedIndex, selectedItem, setSelectedKey } = useTrackSelection(course, modules);
  const changes = useCourseChanges({ course, locks, onChanged, onError, onSelect: setSelectedKey });
  const { isMediaBusy, setIsMediaBusy, activeDialog, setActiveDialog, gameTarget, setGameTarget, held, addActivity, linkVideo } = changes;
  const busy = isSaving || isMediaBusy;
  const linkedIds = course.videos.map((video) => video.id);
  const availableVideos = library.filter((item) => item.video.status === 'Ready' && !linkedIds.includes(item.video.id));

  useEffect(() => { heading.current?.focus(); }, []);

  const outlineActions = outlineActionsOf({ course, groups, week: !!week, dirty, changes, setSelectedKey, setValues, onDuplicate, onError });
  const itemBarActions = itemBarActionsOf({ course, preview, changes, onError });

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
