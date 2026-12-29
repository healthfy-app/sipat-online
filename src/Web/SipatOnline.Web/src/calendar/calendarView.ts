import type { Limits } from './calendarModel';
import { isMonth } from './months';

/** How many months the calendar shows at a time. */
export const spans = [1, 3, 6, 12] as const;
export type Span = (typeof spans)[number];
const usualSpan: Span = 3;

/**
 * What the address asks for, so that a view can be linked to: the first month (none is the current one), how many
 * months, and the list in the place of the calendar.
 */
export interface Ask { month: string | null; span: Span; list: boolean }

export function askOf(params: URLSearchParams): Ask {
  const month = params.get('mes');
  const months = Number(params.get('meses'));
  return { month: isMonth(month) ? month : null, span: spans.find(span => span === months) ?? usualSpan, list: params.get('ver') === 'lista' };
}

/** The address of an ask: what is usual is left out, so the plain address is the calendar of the months that are coming. */
export function paramsOf(ask: Ask): Record<string, string> {
  return {
    ...(ask.month ? { mes: ask.month } : {}),
    ...(ask.span === usualSpan ? {} : { meses: String(ask.span) }),
    ...(ask.list ? { ver: 'lista' } : {}),
  };
}

/** How much room a day has: one month has the names written on the lines, many months have only the lines. */
export type Density = 'roomy' | 'cozy' | 'compact';

export const densityOf = (span: Span): Density => (span === 1 ? 'roomy' : span === 3 ? 'cozy' : 'compact');

/** The lines a day has in each density: enough to keep a quiet month in shape, and no more than fit under the number. */
export const limitsOf: Record<Density, Limits> = {
  roomy: { least: 3, most: 6 },
  cozy: { least: 3, most: 5 },
  compact: { least: 2, most: 4 },
};
