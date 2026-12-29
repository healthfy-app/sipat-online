import { useMemo, type CSSProperties } from 'react';
import type { SipatCalendar } from '@/api';
import { companiesOf, entriesOf, layoutOf, type Limits } from './calendarModel';
import { paintOf, paintStyle } from './companyPaint';
import { monthEnd, monthStart } from './months';

/** What the person chose to see: drafts, demonstrations, and only some companies (none chosen is every one). */
export interface Shown { drafts: boolean; demos: boolean; only: ReadonlySet<string> }

/**
 * What the page draws of an answer, for the months on the screen. The answer may be of other months while a new one is on
 * its way: only what touches the months shown counts, so the numbers and the key always speak of what is drawn.
 */
export function useCalendarView(calendar: SipatCalendar | null, months: string[], limits: Limits, shown: Shown) {
  const { drafts, demos, only } = shown;

  /** The colours are of the companies of the answer, whatever is filtered: a company never changes colour. */
  const paints = useMemo((): ReadonlyMap<string, CSSProperties> => new Map((calendar?.companies ?? []).map(company => [company.id, paintStyle(paintOf(company))])), [calendar]);

  const inMonths = useMemo(() => {
    if (!calendar) return [];
    const from = monthStart(months[0]);
    const to = monthEnd(months[months.length - 1]);
    return entriesOf(calendar, { drafts, demos }).filter(entry => entry.training.firstDay <= to && entry.until >= from);
  }, [calendar, months, drafts, demos]);

  const companies = useMemo(() => companiesOf(inMonths), [inMonths]);
  // a company chosen in other months and absent from these is not a choice here: every one is shown again
  const chosen = useMemo((): ReadonlySet<string> => new Set(companies.filter(company => only.has(company.id)).map(company => company.id)), [companies, only]);
  const entries = useMemo(() => (chosen.size > 0 ? inMonths.filter(entry => chosen.has(entry.company.id)) : inMonths), [inMonths, chosen]);
  const layout = useMemo(() => layoutOf(months, entries, limits), [months, entries, limits]);

  return { paints, companies, chosen, entries, layout, hasDemos: calendar?.companies.some(company => company.isDemo) ?? false };
}
