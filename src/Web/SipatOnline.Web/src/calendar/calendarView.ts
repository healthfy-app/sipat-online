import { isMonth, monthOf } from './months';

/**
 * What the address asks for, so that a view can be linked to and survives a reload: the month (none is the current one),
 * the day opened beside it, the company alone on the calendar, and the list in the place of the calendar.
 */
export interface Ask { month: string | null; day: string | null; company: string | null; list: boolean }

const isDay = (text: string | null): text is string =>
  text !== null && /^\d{4}-\d{2}-\d{2}$/.test(text) && isMonth(monthOf(text)) && new Date(`${text}T00:00:00Z`).toJSON()?.slice(0, 10) === text;

export function askOf(params: URLSearchParams): Ask {
  const month = params.get('mes');
  const day = params.get('dia');
  return { month: isMonth(month) ? month : null, day: isDay(day) ? day : null, company: params.get('empresa') || null, list: params.get('ver') === 'lista' };
}

/** The address of an ask: what is usual is left out, so the plain address is the calendar of the current month. */
export const paramsOf = (ask: Ask): Record<string, string> => ({
  ...(ask.month ? { mes: ask.month } : {}),
  ...(ask.day ? { dia: ask.day } : {}),
  ...(ask.company ? { empresa: ask.company } : {}),
  ...(ask.list ? { ver: 'lista' } : {}),
});
