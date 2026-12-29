import { requestJson } from './http';

// ---------- Calendário de treinamentos da operação ----------

/** A day of a training that has a date, and the title it was given. */
export interface CalendarTrainingDay { date: string; title: string }

/**
 * A training on the operation's calendar. Its days are yyyy-MM-dd: from `firstDay` to `lastDay` people can take it, and
 * `days` are the ones marked with a date. `companyOpenUntil` comes only on the training that carries the company's last
 * open day; on the others it is null.
 */
export interface CalendarTraining {
  id: string; companyId: string; title: string;
  /** Published; a draft otherwise. */
  isOut: boolean;
  firstDay: string; lastDay: string; days: CalendarTrainingDay[]; companyOpenUntil: string | null;
}

/** A company on the calendar. `arrival` is how many companies came before it: the same whatever months are asked. */
export interface CalendarCompany {
  id: string; name: string; color: string; logoReference: string | null; isDemo: boolean; openUntil: string | null; arrival: number;
}

/** The calendar from the first day of a month to the last day of another. `today` is Brasília's (yyyy-MM-dd). */
export interface SipatCalendar { today: string; from: string; to: string; companies: CalendarCompany[]; trainings: CalendarTraining[] }

/** `month` is yyyy-MM, the first one; without it the calendar starts in the current month. */
export function getSipatCalendar(months: number, month?: string | null): Promise<SipatCalendar> {
  const from = month ? `&from=${month}-01` : '';
  return requestJson<SipatCalendar>(`/api/platform/sipat-calendar?months=${months}${from}`);
}
