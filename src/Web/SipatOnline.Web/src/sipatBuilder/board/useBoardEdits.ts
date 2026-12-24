import type { PlatformCourse } from '@/api';
import { courseLessons as titlesOf } from '@/courseEditor/courseTrack';
import { shiftDays } from '@/sipatBuilder/builderDays';
import { addDays, dayFromTitle, isValidDate, maxDays, newDay, type Catalog, type DaySlots } from '@/sipatBuilder/model';
import type { BuilderState } from '@/sipatBuilder/useBuilderState';

/** The changes made to the days by hand: they wait to be saved. */
export function useBoardEdits(state: BuilderState, { tasting, catalog, trainings, firstDate }: {
  /** In a demonstration nothing waits to be saved. */
  tasting: boolean; catalog: Catalog | null; trainings: PlatformCourse[]; firstDate: string;
}) {
  const { days, setDays, setDirty, setNotice, setError, setStage, startDate, dayCount, limit, setLimit, removed, setRemoved, setOpensByDay } = state;

  /** Something changed here and waits to be saved. */
  const touch = () => { if (!tasting) setDirty(true); };
  const edit = (next: DaySlots[]) => { setDays(next); touch(); setNotice(''); };

  /** A day of each Título of a training, with the videos of it the catalog has. */
  const daysFrom = (source: PlatformCourse, known: Catalog, base: string) => titlesOf(source).slice(0, maxDays)
    .map((title, index) => dayFromTitle(index, base ? addDays(base, index) : '', title.title, title.videoIds.filter(id => known.videos.has(id))));

  /** Out of the first step: the board, with the days of the training chosen or empty ones. */
  function start(trainingId: string) {
    if (!isValidDate(startDate)) { setError('Escolha a data de início do treinamento.'); return; }
    setError('');
    const source = trainings.find(item => item.id === trainingId);
    if (source && catalog) {
      setDays(daysFrom(source, catalog, startDate));
      setStage('grid'); setDirty(true);
      return;
    }
    setDays(Array.from({ length: dayCount }, (_, index) => newDay(index, addDays(startDate, index))));
    setStage('grid'); setDirty(true);
  }

  /** Starts from a template of the operation: each of its Títulos becomes a day, with its videos; the dates follow the start chosen, or stay open. */
  function fromTemplate(source: PlatformCourse) {
    if (!catalog) return;
    setDays(daysFrom(source, catalog, isValidDate(startDate) ? startDate : firstDate));
    setOpensByDay(source.opensByDay === true);
    setStage('grid'); touch();
    setNotice(`Dias copiados de "${source.title}". Confira as datas e os vídeos antes de salvar.`);
  }

  /** A new start carries every day with it (and the limit as far ahead as it was). */
  function moveStart(next: string) {
    if (!isValidDate(next)) return;
    const moved = shiftDays(days, firstDate, next);
    edit(moved.days);
    if (firstDate && isValidDate(limit)) setLimit(addDays(limit, moved.shift));
  }

  function removeDay(index: number) {
    setRemoved({ day: days[index], index });
    edit(days.filter((_, position) => position !== index));
  }

  function undoRemove() {
    if (!removed) return;
    const next = [...days];
    next.splice(Math.min(removed.index, next.length), 0, removed.day);
    edit(next);
    setRemoved(null);
  }

  return { touch, edit, start, fromTemplate, moveStart, removeDay, undoRemove };
}
