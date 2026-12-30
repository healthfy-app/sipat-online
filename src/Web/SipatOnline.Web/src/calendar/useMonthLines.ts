import type { CalendarChoice, CalendarPeriods } from '@/api';
import type { View } from './calendarView';
import { mostLines } from './periodModel';
import { useCalendarPeriods } from './useCalendarPeriods';

/** The last page a list of so many lines has, from 0. */
const lastPageOf = (periods: CalendarPeriods, size: number): number => Math.max(0, Math.ceil(periods.total / size) - 1);

/**
 * The lines of the companies of the month on the screen, asked for when something draws them: the timeline is made of
 * them, a page at a time, and the month has them over its weeks while the companies in training are few.
 *
 * With a company alone on the calendar nothing draws them, until a name is written on the timeline: the search looks
 * among every company of the month again (`searching`). The company stays on the screen until what the name finds has
 * come, or failed to (`listed`), so nothing is emptied on the way.
 *
 * A page past the end of the lines, which got fewer since it was asked for, gives its place to the last one there is.
 */
export function useMonthLines({ month, choice, view, alone, inTraining, typed, search }: {
  month: string; choice: CalendarChoice; view: View;
  /** A company is alone on the calendar. */
  alone: boolean;
  /** How many companies are in training in the month; null until the year says. */
  inTraining: number | null;
  /** What is written in the search, and what of it is asked for: the same, once the writing pauses. */
  typed: string; search: string;
}, { page, size, setPage }: { page: number; size: number; setPage: (page: number) => void }) {
  const onTimeline = view === 'timeline';
  const searching = alone && onTimeline && typed.trim() !== '' && search !== '';
  const few = view === 'month' && inTraining !== null && inTraining <= mostLines;
  const lines = useCalendarPeriods({ month, choice, search: onTimeline ? search : '', offset: onTimeline ? page * size : 0, limit: size }, alone ? searching : onTimeline || few);

  const read = onTimeline && !lines.behind ? lines.periods : null;
  if (read && page > lastPageOf(read, size)) setPage(lastPageOf(read, size));

  return { ...lines, searching, listed: searching && (lines.periods !== null || lines.down !== '') };
}
