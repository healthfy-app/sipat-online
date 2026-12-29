import { useCallback } from 'react';
import { getSipatCalendar, type CalendarChoice } from '@/api';
import { ErrorNote } from '@/components/ui/note';
import { finder } from '@/lib/search';
import { useLoaded } from '@/lib/useLoaded';
import { entriesOf } from './calendarModel';
import { CalendarList } from './CalendarList';

/** The trainings of a month in a list: read only when the list is asked for, since the calendar itself needs only numbers. */
export function MonthList({ month, choice, search }: { month: string; choice: CalendarChoice; search: string }) {
  const { answer, down, load } = useLoaded(useCallback(() => getSipatCalendar(1, month), [month]));
  const found = finder(search);
  return (
    <>
      <ErrorNote retry={load}>{down}</ErrorNote>
      {answer && <CalendarList entries={entriesOf(answer, choice).filter(entry => found([entry.company.name, entry.training.title]))} key={`${month} ${search}`} today={answer.today} />}
    </>
  );
}
