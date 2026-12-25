import { updatePlatformCourse, updateSipatEvent } from '@/api';
import type { BuilderState } from '@/sipatBuilder/useBuilderState';

/**
 * The name typed in the title is saved by itself, at once and for everyone, whatever the training's status; one not
 * created yet takes it along when it is.
 */
export function useRename(state: BuilderState, { tasting, template, templateId, touch }: {
  tasting: boolean; template: boolean; templateId: string; touch: () => void;
}) {
  const { sipat, templateCourse, setName, setTemplateCourse, setSipat, setNotice, saving, naming, sipatRef } = state;
  return function rename(title: string): Promise<void> | undefined {
    if (tasting || (template ? !templateCourse : !sipat)) { setName(title); touch(); return undefined; }
    // one at a time, and after the save on its way: each one sends the training as the other left it
    const before = [saving.current, naming.current];
    const renaming = Promise.allSettled(before).then(async () => {
      if (template && templateCourse) {
        const { description, status, gamificationEnabled, gameType } = templateCourse;
        setTemplateCourse(await updatePlatformCourse(templateId, { title, description, status, gamificationEnabled, gameType }));
      } else if (sipatRef.current) {
        const { id, description, startsAt, endsAt } = sipatRef.current;
        const saved = await updateSipatEvent(id, { title, description, startsAt, endsAt });
        // a save waiting for this one reads the ref before the page is drawn again
        if (sipatRef.current) sipatRef.current = { ...sipatRef.current, title: saved.title };
        setSipat(known => known && { ...known, title: saved.title });
      }
      setName(title);
      setNotice('Nome do treinamento trocado.');
    });
    const queued: Promise<boolean> = renaming.then(() => true, () => false).finally(() => { if (naming.current === queued) naming.current = null; });
    naming.current = queued;
    return renaming;
  };
}
