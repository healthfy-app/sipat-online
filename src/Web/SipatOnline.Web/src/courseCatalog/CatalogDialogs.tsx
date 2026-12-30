import { useState } from 'react';
import type { CourseCategory, PlatformCourse, VideoSubject } from '@/api';
import { Dialog } from '@/components/ui/dialog';
import type { CatalogDialog } from './catalogDialog';
import CreateCourseDialog from './CreateCourseDialog';
import GameModuleForm from './games/GameModuleForm';
import ManageCategoriesDialog from './ManageCategoriesDialog';
import type { useCourseCategories } from './useCourseCategories';

/** The dialog open over the library: a new training, the categories or a game. */
export default function CatalogDialogs({ dialog, categories, subjects, gameSubjects, onClose, onCreateCategory, onCreated, onCategoriesChanged, onGameSaved }: {
  dialog: CatalogDialog | null; categories: CourseCategory[]; subjects: VideoSubject[]; gameSubjects: ReadonlyMap<string, string[]>;
  onClose: () => void;
  onCreateCategory: ReturnType<typeof useCourseCategories>['create'];
  onCreated: (course: PlatformCourse) => Promise<void>;
  onCategoriesChanged: () => Promise<void>;
  onGameSaved: (message: string) => Promise<void>;
}) {
  const [dialogBusy, setDialogBusy] = useState(false);
  return (
    <>
      {dialog?.kind === 'create' && (
        <CreateCourseDialog categories={categories} onClose={onClose} onCreateCategory={onCreateCategory} onCreated={async (course) => {
          onClose();
          await onCreated(course);
        }} />
      )}

      {dialog?.kind === 'categories' && (
        <ManageCategoriesDialog categories={categories} onChanged={onCategoriesChanged} onClose={onClose} />
      )}

      {dialog?.kind === 'game' && (
        <Dialog busy={dialogBusy} onClose={onClose} size="lg" title={dialog.module ? 'Editar jogo' : 'Novo jogo'}>
          <GameModuleForm
            initialType={dialog.type}
            module={dialog.module}
            start={dialog.start}
            onBusyChange={setDialogBusy}
            onCancel={onClose}
            onSaved={async (message) => {
              onClose();
              await onGameSaved(message);
            }}
            subjectIds={gameSubjects.get((dialog.module ?? dialog.start)?.id ?? '') ?? []}
            subjects={subjects}
          />
        </Dialog>
      )}
    </>
  );
}
