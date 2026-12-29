import { requestJson } from './http';

// ---------- Calendário de treinamentos da operação ----------

/** A day of a training that has a date, and the title it was given. */
export interface CalendarTrainingDay { date: string; title: string }

/**
 * A training on the operation's calendar. Its days are yyyy-MM-dd: from `firstDay` to `lastDay` people can take it, and
 * `days` are the ones marked with a date. `heldOn` are the days it is held on: the dated ones or, with none, its first.
 * `companyOpenUntil` comes only on the training that carries the company's last
 * open day; on the others it is null.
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

/** A year in numbers: the companies in training in each of its twelve months, and on each day that has some. */
export interface CalendarYear {
  today: string; year: number; companies: number; trainings: number; hasDemos: boolean;
  months: number[]; days: { date: string; companies: number }[];
}

/** Who is in training on a day. `onlyOpen` counts the other companies, with a training open and none held on it. */
export interface CalendarDayDetail { day: string; companies: CalendarCompany[]; trainings: CalendarTraining[]; onlyOpen: number }

/** One company with every training it has, of any year. */
export interface CalendarCompanyDetail { company: CalendarCompany; trainings: CalendarTraining[] }

/** The first companies a search found, and how many it found in all. */
export interface FoundCalendarCompanies { companies: CalendarCompany[]; total: number }

const calendarAt = '/api/platform/sipat-calendar';
const choiceOf = ({ drafts, demos }: CalendarChoice) => `drafts=${drafts}&demos=${demos}`;

export const getCalendarYear = (year: number, choice: CalendarChoice) => requestJson<CalendarYear>(`${calendarAt}/years/${year}?${choiceOf(choice)}`);
export const getCalendarDay = (day: string, choice: CalendarChoice) => requestJson<CalendarDayDetail>(`${calendarAt}/days/${day}?${choiceOf(choice)}`);
export const getCalendarCompany = (id: string) => requestJson<CalendarCompanyDetail>(`${calendarAt}/companies/${encodeURIComponent(id)}`);
export const findCalendarCompanies = (search: string) => requestJson<FoundCalendarCompanies>(`${calendarAt}/companies?search=${encodeURIComponent(search)}`);
