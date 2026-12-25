import { useRef, useState } from 'react';
import { setCourseCategory, setCourseReadySipat, updatePlatformCourse, type PlatformCourse, type PlatformCourseStatus, keepEditorScope } from '../api';
import type { CourseSettingsValues } from './CourseConfigureStep';
import { sameSettings, settingsFrom } from './courseSettings';
import { getErrorMessage } from '@/lib/errorMessage';

/** The course's own data (name, description, category, status) as typed and as saved, and leaving the editor with it. */
export function useCourseSettings({ course, onBack, onChanged, onError }: {
  course: PlatformCourse;
  onBack: (saved: boolean) => void | Promise<void>;
  onChanged: (message: string, delivers?: boolean) => Promise<void>;
  onError: (message: string) => void;
}) {
  const [values, setValues] = useState(() => settingsFrom(course));
  const [savedValues, setSavedValues] = useState(() => settingsFrom(course));
  const [status, setStatus] = useState<PlatformCourseStatus>(course.status);
  const [isSaving, setIsSaving] = useState(false);
  const dirty = !sameSettings(values, savedValues);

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
    const whereAsked = keepEditorScope();
    const renaming = (async () => {
      await before;
      const { description, status: stage, gamificationEnabled, gameType } = course;
      const saved = await whereAsked(() => updatePlatformCourse(course.id, { title, description, status: stage, gamificationEnabled, gameType }));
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

  return { values, setValues, status, isSaving, dirty, saveCourse, rename, leave };
}
