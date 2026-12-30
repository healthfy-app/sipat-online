import { useCallback } from 'react';
import { getCalendarCompany, getCalendarYear, type CalendarChoice, type CalendarCompanyDetail } from '@/api';
import { brasiliaToday } from '@/access/dates';
import { useKeptAnswers } from '@/lib/useKeptAnswers';
import { barsOf } from './calendarModel';

/** A company as it was read, and what the calendar showed when it was. */
export interface Handed { detail: CalendarCompanyDetail; choice: CalendarChoice }

/** What was read of the company alone on the calendar; with none alone, nothing. */
interface Alone { detail: CalendarCompanyDetail | null }
const nobody: Alone = { detail: null };

/**
 * What the calendar reads to draw itself: the year of the month in numbers and, with a company alone on it, that company.
 * A year that was already seen is there at once when the months go back to it, and changing what is shown (drafts,
 * demonstrations) keeps what was on the screen until the new comes.
 *
 * `handed` is the company as choosing it already read it: it is on the screen in the very render that leaves it alone,
 * so nothing is emptied on the way, and it is not asked for a second time.
 */
export function useCalendarData(month: string, companyId: string | null, choice: CalendarChoice, handed: Handed | null) {
  const year = month.slice(0, 4);
  const { answer: lastYear, behind, down, load } = useKeptAnswers(`${year} ${choice.drafts} ${choice.demos}`, useCallback(() => getCalendarYear(Number(year), choice), [year, choice]));
  // the numbers of another year say nothing of the days of this one
  const numbers = lastYear?.year === Number(year) ? lastYear : null;

  const inHand = handed && handed.choice === choice && handed.detail.company.id === companyId ? handed.detail : null;
  const alone = useKeptAnswers(companyId ? `${companyId} ${choice.drafts} ${choice.demos}` : 'nobody', useCallback(
    async (): Promise<Alone> => (companyId ? { detail: inHand ?? await getCalendarCompany(companyId, choice) } : nobody),
    [companyId, choice, inHand]));
  const read = alone.answer?.detail ?? null;
  // a reading that failed says why, in the place of what was read before it
  const failed = alone.down !== '' && alone.behind;
  // what was read of this company, which may be of before a change in what is shown, or what choosing it brought
  const company = !companyId || failed ? null : read?.company.id === companyId ? read : inHand;
  return {
    /** The last year that came, which may be another one: its numbers stay at the top of the page until the ones of this year come. */
    lastYear,
    /** The year of the month in numbers; null until it comes. */
    numbers,
    /** The numbers on the screen are of before a change, and the new ones are on their way. */
    behind,
    down, load,
    /** The company alone on the calendar; null while it has not come, and when there is none. */
    company, companyDown: alone.down, loadCompany: alone.load,
    today: lastYear?.today ?? brasiliaToday(),
    /** The twelve bars of the year: of every company or, with one alone, of that one. Null while they have not come. */
    bars: (companyId ? company && barsOf(company.trainings, year) : numbers?.months) ?? null,
  };
}
