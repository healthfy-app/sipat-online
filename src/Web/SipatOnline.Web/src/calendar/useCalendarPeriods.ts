import { useCallback } from 'react';
import { getCalendarPeriods, type CalendarChoice, type CalendarPeriods } from '@/api';
import { useKeptAnswers } from '@/lib/useKeptAnswers';

/** What was read of the lines of a month, and the search they were asked with; with none wanted, nothing. */
export interface ReadPeriods { periods: CalendarPeriods | null; search: string }
const nothing: ReadPeriods = { periods: null, search: '' };

/**
 * The lines of a month, one for each company, a page of them at a time. The timeline and the month ask for the same page
 * when nothing is searched for, so going from one to the other asks the server nothing. A page that was already seen is
 * there at once, and from a month to another the lines of before stay until the new ones come.
 *
 * `wanted`: something on the screen draws them. Otherwise nothing is asked.
 */
export function useCalendarPeriods({ month, choice, search, offset, limit }: {
  month: string; choice: CalendarChoice; search: string; offset: number; limit: number;
}, wanted: boolean) {
  const { answer, behind, down, load } = useKeptAnswers(
    wanted ? `${month} ${choice.drafts} ${choice.demos} ${offset} ${limit} ${search}` : 'nothing',
    useCallback(
      async (): Promise<ReadPeriods> => (wanted ? { periods: await getCalendarPeriods(month, choice, { offset, limit, search }), search } : nothing),
      [wanted, month, choice, search, offset, limit]));
  return {
    /** The page on the screen, which may be of before a change (`behind`); null while none has come. */
    periods: answer?.periods ?? null,
    /** What the page on the screen was searched with. */
    searched: answer?.search ?? '',
    behind, down, load,
  };
}
