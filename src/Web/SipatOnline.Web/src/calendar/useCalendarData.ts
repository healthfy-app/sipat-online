import { useCallback } from 'react';
import { getCalendarCompany, getCalendarYear, type CalendarChoice } from '@/api';
import { brasiliaToday } from '@/access/dates';
import { useKeptAnswers } from '@/lib/useKeptAnswers';
import { useLoaded } from '@/lib/useLoaded';
import { barsOf } from './calendarModel';

/**
 * What the calendar reads to draw itself: the year of the month in numbers and, with a company alone on it, that company.
 * A year that was already seen is there at once when the months go back to it, and changing what is shown (drafts,
 * demonstrations) keeps the numbers of before on the screen until the new ones come.
 */
export function useCalendarData(month: string, companyId: string | null, choice: CalendarChoice) {
  const year = month.slice(0, 4);
  const { answer: lastYear, behind, down, load } = useKeptAnswers(`${year} ${choice.drafts} ${choice.demos}`, useCallback(() => getCalendarYear(Number(year), choice), [year, choice]));
  // the numbers of another year say nothing of the days of this one
  const numbers = lastYear?.year === Number(year) ? lastYear : null;
  const { answer: company, down: companyDown, load: loadCompany } = useLoaded(useCallback(async () => (companyId ? getCalendarCompany(companyId) : null), [companyId]));
  return {
    /** The last year that came, which may be another one: its numbers stay at the top of the page until the ones of this year come. */
    lastYear,
    /** The year of the month in numbers; null until it comes. */
    numbers,
    /** The numbers on the screen are of before a change, and the new ones are on their way. */
    behind,
    down, load,
    /** The company alone on the calendar; null while it has not come, and when there is none. */
    company, companyDown, loadCompany,
    today: lastYear?.today ?? brasiliaToday(),
    /** The twelve bars of the year: of every company or, with one alone, of that one. Null while they have not come. */
    bars: (companyId ? company && barsOf(company.trainings, year) : numbers?.months) ?? null,
  };
}
