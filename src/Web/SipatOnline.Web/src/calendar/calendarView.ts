import { isMonth, monthOf } from './months';

/**
 * The ways to see a month. The timeline has a line for each company, with the whole time it is on the calendar; the month
 * is the days in weeks, with who is in training on the day chosen; the list is the trainings, one per line.
 */
export type View = 'timeline' | 'month' | 'list';

/**
 * What the address asks for, so that a view can be linked to and survives a reload: the month (none is the current one),
 * the day opened beside it, the company alone on the calendar, and the way to see it. An address that says a day and no
 * month is of the month of that day: the current month is left out of the address, and a link to a day of it would
 * open another month once the month turned.
 */
export interface Ask { month: string | null; day: string | null; company: string | null; view: View }

const isDay = (text: string | null): text is string =>
  text !== null && /^\d{4}-\d{2}-\d{2}$/.test(text) && isMonth(monthOf(text)) && new Date(`${text}T00:00:00Z`).toJSON()?.slice(0, 10) === text;

/** How the address names each view; the timeline is the plain address. */
const named = new Map<string, View>([['mes', 'month'], ['lista', 'list']]);
const nameOf = (view: View): string | undefined => [...named].find(([, own]) => own === view)?.[0];

export function askOf(params: URLSearchParams): Ask {
  const month = params.get('mes');
  const asked = params.get('dia');
  const day = isDay(asked) ? asked : null;
  // a day is opened beside the month: an address that asks for one and says no view, as the ones of before did, means the month
  const view = named.get(params.get('ver') ?? '') ?? (day ? 'month' : 'timeline');
  return { month: isMonth(month) ? month : day ? monthOf(day) : null, day, company: params.get('empresa') || null, view };
}

/**
 * The address of an ask: what is usual is left out, so the plain address is the timeline of the current month. The timeline
 * opens no day, and its address says none: a day there would mean the month.
 */
export function paramsOf(ask: Ask): Record<string, string> {
  const view = nameOf(ask.view);
  return {
    ...(ask.month ? { mes: ask.month } : {}),
    ...(ask.day && ask.view !== 'timeline' ? { dia: ask.day } : {}),
    ...(ask.company ? { empresa: ask.company } : {}),
    ...(view ? { ver: view } : {}),
  };
}
