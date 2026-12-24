import { useEffect, useRef } from 'react';
import { filled } from './board/boardCells';
import { boardWord } from './board/boardModel';
import { addDays, maxVideoRows, newDay, withDayWord, type DaySlots, type Subject } from './model';

/** What the board itself changes on the days: a day more or less, an assunto or a video dropped, the games moved. */
export function useGridDays({ days, themes, canCustomizeGrid, undated, onChange, onRemoveDay }: {
  days: DaySlots[]; themes: Subject[]; canCustomizeGrid: boolean; undated: boolean; onChange: (days: DaySlots[]) => void; onRemoveDay?: (index: number) => void;
}) {
  const scroller = useRef<HTMLDivElement>(null);
  // set by "+ Dia" only: a day put back with undo returns to its own place and must not pull the grid to the end
  const addedAtEnd = useRef(false);

  // a day just added scrolls into view
  useEffect(() => {
    if (!addedAtEnd.current) return;
    addedAtEnd.current = false;
    scroller.current?.scrollTo?.({ left: scroller.current.scrollWidth, behavior: 'smooth' });
  }, [days.length]);

  // every change keeps the untyped names in step with the word: a date set turns "Módulo 2" into "Dia 2"
  const change = (next: DaySlots[]) => onChange(withDayWord(next, boardWord(next, undated)));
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
  const patchGames = (index: number, patch: Pick<DaySlots, 'games' | 'places'> | null) => { if (patch) patchDay(index, patch); };

  return { scroller, patchDay, addDay, removeDay, applyTheme, addVideo, patchGames };
}
