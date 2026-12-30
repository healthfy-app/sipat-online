import type { CalendarCompany, CalendarPeriod, CalendarPeriods, CalendarTraining, CalendarYear, SipatCalendar } from '@/api';

/*
 * The operation's calendar as the server says it, for the tests: only what a test is about is written in it.
 */

/** A company with no logo and no last open day, called by its id, unless told. */
export const calendarCompany = (id: string, over: Partial<CalendarCompany> = {}): CalendarCompany => ({
  id, name: id, logoReference: null, isDemo: false, openUntil: null, ...over,
});

/** A published training from a day to another, with no day dated, held on its first day and called by its id, unless told. */
export const calendarTraining = (id: string, companyId: string, firstDay: string, lastDay: string, over: Partial<CalendarTraining> = {}): CalendarTraining => ({
  id, companyId, title: id, isOut: true, firstDay, lastDay, days: [], heldOn: [firstDay], companyOpenUntil: null, ...over,
});

/** The answer for December 2026 to February 2027, read on 28/12/2026. */
export const sipatCalendar = (companies: CalendarCompany[], trainings: CalendarTraining[]): SipatCalendar => ({
  today: '2026-12-28', from: '2026-12-01', to: '2027-02-28', companies, trainings,
});

/** A company as a line of a month: out, with one training, on the calendar from its first day of training to `last`, unless told. */
export const calendarPeriod = (company: CalendarCompany, held: string[], last: string, over: Partial<CalendarPeriod> = {}): CalendarPeriod => ({
  company, trainings: 1, isOut: true, held, stretches: [{ first: held[0], last }], ...over,
});

/** The first page of the lines of a month, read on 28/12/2026, with every company of the month in it, unless told. */
export const calendarPeriods = (month: string, companies: CalendarPeriod[], over: Partial<CalendarPeriods> = {}): CalendarPeriods => ({
  today: '2026-12-28', from: `${month}-01`, to: `${month}-28`, total: companies.length, offset: 0, limit: 100, companies, ...over,
});

/** A year in numbers, read on 28/12/2026: how many companies are in training on each day told. */
export const calendarYear = (days: Record<string, number>, over: Partial<CalendarYear> = {}): CalendarYear => ({
  today: '2026-12-28', year: 2026, companies: 2, trainings: 2, hasDemos: false,
  months: Array.from({ length: 12 }, (_, month) => Math.max(0, ...Object.entries(days).filter(([day]) => Number(day.slice(5, 7)) === month + 1).map(([, companies]) => companies))),
  days: Object.entries(days).map(([date, companies]) => ({ date, companies })), ...over,
});
