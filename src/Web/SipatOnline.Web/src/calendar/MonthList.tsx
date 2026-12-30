import { useCallback } from 'react';
import { getSipatCalendar, type CalendarChoice } from '@/api';
import { ErrorNote } from '@/components/ui/note';
import { finder } from '@/lib/search';
import { useKeptAnswers } from '@/lib/useKeptAnswers';
import { whileBehind } from '@/ui/motion';
import { entriesOf, type Entry } from './calendarModel';
import { CalendarList } from './CalendarList';

/**
 * The trainings of a month in a list: read only when the list is asked for, since the calendar itself needs only numbers.
 * With a company alone on the calendar the list is of that company, which is shown also when it is a demonstration and
 * those are not: it was chosen by name. From a month to another the list of before stays until the one of the new month comes.
 */
export function MonthList({ month, choice, search, company }: {
  month: string; choice: CalendarChoice; search: string;
  /** The company alone on the calendar. */
  company: string | null;
}) {
  const { answer, behind, down, load } = useKeptAnswers(month, useCallback(() => getSipatCalendar(1, month), [month]));
  const found = finder(search);
  const wanted = (entry: Entry) => (!company || entry.company.id === company) && found([entry.company.name, entry.training.title]);
  return (
    <>
      <ErrorNote retry={load}>{down}</ErrorNote>
      {answer && <div aria-busy={behind} className={whileBehind(behind)}><CalendarList entries={entriesOf(answer, company ? { ...choice, demos: true } : choice).filter(wanted)} key={`${month} ${search}`} today={answer.today} /></div>}
    </>
  );
}
