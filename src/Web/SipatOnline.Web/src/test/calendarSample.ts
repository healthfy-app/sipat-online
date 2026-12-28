import type { CalendarCompany, CalendarTraining, SipatCalendar } from '@/api';

/*
 * The operation's calendar as the server says it, for the tests: only what a test is about is written in it.
 */

/** A company that chose no colour and has no last open day, called by its id, unless told. */
export const calendarCompany = (id: string, over: Partial<CalendarCompany> = {}): CalendarCompany => ({
  id, name: id, color: '#1F2937', logoReference: null, isDemo: false, openUntil: null, arrival: 0, ...over,
});

/** A published training from a day to another, with no day dated and called by its id, unless told. */
export const calendarTraining = (id: string, companyId: string, firstDay: string, lastDay: string, over: Partial<CalendarTraining> = {}): CalendarTraining => ({
  id, companyId, title: id, isOut: true, firstDay, lastDay, days: [], companyOpenUntil: null, ...over,
});

/** The answer for December 2026 to February 2027, read on 28/12/2026. */
export const sipatCalendar = (companies: CalendarCompany[], trainings: CalendarTraining[]): SipatCalendar => ({
  today: '2026-12-28', from: '2026-12-01', to: '2027-02-28', companies, trainings,
});
