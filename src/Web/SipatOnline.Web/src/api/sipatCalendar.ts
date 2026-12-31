import { requestJson } from './http';

// ---------- Calendário de treinamentos da operação ----------

/** A day of a training that has a date, and the title it was given. */
export interface CalendarTrainingDay { date: string; title: string }

/**
 * A training on the operation's calendar. Its days are yyyy-MM-dd: from `firstDay` to `lastDay` people can take it, and
 * `days` are the ones marked with a date. `heldOn` are the days it is held on: the dated ones or, with none, its first.
 * `companyOpenUntil` comes only on the training that carries the company's last open day, in the months and in the
 * company alone; on the others it is null, and so it is on every training of a day.
 */
export interface CalendarTraining {
  id: string; companyId: string; title: string;
  /** Published; a draft otherwise. */
  isOut: boolean;
  firstDay: string; lastDay: string; days: CalendarTrainingDay[]; heldOn: string[]; companyOpenUntil: string | null;
}

/** A company on the calendar; `openUntil` is its last open day, when it has a term. */
export interface CalendarCompany {
  id: string; name: string; logoReference: string | null; isDemo: boolean; openUntil: string | null;
}

/** The calendar from the first day of a month to the last day of another. `today` is Brasília's (yyyy-MM-dd). */
export interface SipatCalendar { today: string; from: string; to: string; companies: CalendarCompany[]; trainings: CalendarTraining[] }

/** `month` is yyyy-MM, the first one; without it the calendar starts in the current month. */
export function getSipatCalendar(months: number, month?: string | null): Promise<SipatCalendar> {
  const from = month ? `&from=${month}-01` : '';
  return requestJson<SipatCalendar>(`/api/platform/sipat-calendar?months=${months}${from}`);
}

/** What is wanted on the calendar beside what is out: drafts, and the companies of demonstration. */
export interface CalendarChoice { drafts: boolean; demos: boolean }

/**
 * A year in numbers: the companies in training in each of its twelve months, and on each day that has some. `companies`
 * and `trainings` are everything on the calendar in the year: also who has no day of training in it and is still open.
 */
export interface CalendarYear {
  today: string; year: number; companies: number; trainings: number; hasDemos: boolean;
  months: number[]; days: { date: string; companies: number }[];
}

/** Who is in training on a day. `onlyOpen` are the other companies, with a training open and none held on it. */
export interface CalendarDayDetail { day: string; companies: CalendarCompany[]; trainings: CalendarTraining[]; onlyOpen: CalendarCompany[] }

/** One company with every training it has, of any year: without its drafts when the calendar does not show them. */
export interface CalendarCompanyDetail { company: CalendarCompany; trainings: CalendarTraining[] }

/** The first companies a search found, and how many it found in all. */
export interface FoundCalendarCompanies { companies: CalendarCompany[]; total: number }

/** From a day to another, both of them in it (yyyy-MM-dd). */
export interface CalendarStretch { first: string; last: string }

/**
 * A company as a line of a month. `held` are the days of the month it has training on. `stretches` are the times it is on
 * the calendar for, whole: one may have started before the month, or end after it, at the last day a training can be taken
 * or at the day the company closes. `isOut` is false while everything it has there is a draft.
 */
export interface CalendarPeriod { company: CalendarCompany; trainings: number; isOut: boolean; held: string[]; stretches: CalendarStretch[] }

/** A month by company: a page of its lines, who has training in it first, and how many companies it has in all. */
export interface CalendarPeriods { today: string; from: string; to: string; total: number; offset: number; limit: number; companies: CalendarPeriod[] }

const calendarAt = '/api/platform/sipat-calendar';
const choiceOf = ({ drafts, demos }: CalendarChoice) => `drafts=${drafts}&demos=${demos}`;

export const getCalendarYear = (year: number, choice: CalendarChoice) => requestJson<CalendarYear>(`${calendarAt}/years/${year}?${choiceOf(choice)}`);
export const getCalendarDay = (day: string, choice: CalendarChoice) => requestJson<CalendarDayDetail>(`${calendarAt}/days/${day}?${choiceOf(choice)}`);
export const getCalendarCompany = (id: string, choice: CalendarChoice) => requestJson<CalendarCompanyDetail>(`${calendarAt}/companies/${encodeURIComponent(id)}?${choiceOf(choice)}`);
export const findCalendarCompanies = (search: string, choice: CalendarChoice) =>
  requestJson<FoundCalendarCompanies>(`${calendarAt}/companies?search=${encodeURIComponent(search)}&${choiceOf(choice)}`);

/** `month` is yyyy-MM. The lines come a page at a time: `offset` is where the page starts, and `limit` how many it has, 100 at most. */
export function getCalendarPeriods(month: string, choice: CalendarChoice, page: { offset: number; limit: number; search?: string }): Promise<CalendarPeriods> {
  const search = page.search ? `&search=${encodeURIComponent(page.search)}` : '';
  return requestJson<CalendarPeriods>(`${calendarAt}/months/${month}-01/companies?${choiceOf(choice)}&offset=${page.offset}&limit=${page.limit}${search}`);
}
