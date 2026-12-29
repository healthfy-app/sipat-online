import { useCallback, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { getCalendarCompany, getCalendarYear, type CalendarChoice } from '@/api';
import { brasiliaToday } from '@/access/dates';
import { cn } from '@/lib/utils';
import { ErrorNote } from '@/components/ui/note';
import { Page, PageContent } from '@/components/ui/page';
import { useDebounced } from '@/lib/useDebounced';
import { useLoaded } from '@/lib/useLoaded';
import { CalendarHero } from './CalendarHero';
import { CalendarToolbar, type ToolbarActions } from './CalendarToolbar';
import { barsOf, dayBeside, dayToShow } from './calendarModel';
import { askOf, paramsOf, type Ask } from './calendarView';
import { CompanyPanel } from './CompanyPanel';
import { DayPanel } from './DayPanel';
import { MonthGrid } from './MonthGrid';
import { MonthList } from './MonthList';
import { monthOf } from './months';
import { SearchPanel } from './SearchPanel';
import { SidePanel } from './SidePanel';
import { YearStrip } from './YearStrip';

/**
 * The operation's calendar of trainings, made to be read the same with five companies and with a thousand: the year in
 * twelve bars, the month in days that say how many companies are in training, and beside it who they are on the day
 * chosen. A company found by its name, or chosen from a day, stays alone on the calendar until it is left.
 *
 * What is shown is in the address, so a view can be linked to and survives a reload. The calendar reads only numbers, a
 * year at a time: the names come with the day, the company or the list that is opened.
 */
export default function SipatCalendarPage() {
  const [params, setParams] = useSearchParams();
  const ask = useMemo(() => askOf(params), [params]);
  const [choice, setChoice] = useState<CalendarChoice>({ drafts: true, demos: false });
  const [typed, setTyped] = useState('');
  const search = useDebounced(typed.trim());

  const side = useRef<HTMLDivElement>(null);

  const current = monthOf(brasiliaToday());
  const month = ask.month ?? current;
  const year = month.slice(0, 4);
  const { answer: numbers, down, load } = useLoaded(useCallback(() => getCalendarYear(Number(year), choice), [year, choice]));
  const { answer: company, down: companyDown, load: loadCompany } = useLoaded(useCallback(async () => (ask.company ? getCalendarCompany(ask.company) : null), [ask.company]));
  const today = numbers?.today ?? brasiliaToday();

  /** The current month is the plain address: asking for it by name is the same as asking for nothing. */
  const go = (next: Partial<Ask>) => {
    const wanted = { ...ask, ...next };
    setParams(paramsOf({ ...wanted, month: wanted.month === current ? null : wanted.month }), { replace: true });
  };
  const goToMonth = (wanted: string | null) => go({ month: wanted, day: null });
  const openDay = (day: string) => {
    setTyped('');
    go({ month: monthOf(day), day, company: null });
    // on a phone what the day has is under the calendar: the page goes to it, at once, as drawing the day stops a smooth way there
    window.requestAnimationFrame(() => {
      const under = side.current;
      if (under && under.getBoundingClientRect().top > window.innerHeight - 160) under.scrollIntoView({ behavior: 'instant', block: 'start' });
    });
  };
  /** A company found by its name may have nothing in the month on the screen: the calendar goes to where it has. */
  const findCompany = async (id: string) => {
    setTyped('');
    const day = await getCalendarCompany(id).then(found => dayToShow(found.trainings, today), () => null);
    go({ company: id, day: null, ...(day ? { month: monthOf(day) } : {}) });
  };
  const actions: ToolbarActions = {
    onMonth: goToMonth,
    onSearch: setTyped,
    onList: list => go({ list }),
    onDrafts: drafts => setChoice(was => ({ ...was, drafts })),
    onDemos: demos => setChoice(was => ({ ...was, demos })),
  };

  const chosen = dayBeside(month, ask.day, today, numbers);
  const bars = ask.company ? company && barsOf(company.trainings, year) : numbers?.months;

  const panel = () => {
    if (search) return <SearchPanel onCompany={id => void findCompany(id)} search={search} />;
    if (ask.company) return <CompanyPanel detail={company} down={companyDown} onDay={day => goToMonth(monthOf(day))} onLeave={() => go({ company: null })} onRetry={loadCompany} />;
    if (chosen) return <DayPanel choice={choice} day={chosen} onCompany={id => go({ company: id, day: null, month })} onDay={openDay} year={numbers} />;
    return <SidePanel note="Escolha um dia para ver as empresas." title="Dia" />;
  };

  return (
    <PageContent>
      <Page>
        <CalendarHero year={numbers}>
          <CalendarToolbar actions={actions} demos={numbers?.hasDemos ? choice.demos : null} drafts={choice.drafts} isCurrent={month === current} list={ask.list} month={month} search={typed} />
        </CalendarHero>
        <ErrorNote retry={load}>{down}</ErrorNote>
        <YearStrip alone={ask.company !== null} counts={bars ?? null} month={month} onMonth={goToMonth} year={year} />
        {ask.list
          ? <MonthList choice={choice} month={month} search={search} />
          : <div className="@container">
            <div className="grid items-start gap-4 @min-[860px]:grid-cols-[minmax(0,1fr)_22rem]">
              <MonthGrid chosen={ask.company ? null : chosen} company={ask.company ? company : null} month={month} onOpen={openDay} onSeek={day => goToMonth(monthOf(day))} today={today} year={ask.company ? null : numbers} />
              <div className={cn('min-w-0 scroll-mt-20', search && '@max-[860px]:order-first')} ref={side}>{panel()}</div>
            </div>
          </div>}
      </Page>
    </PageContent>
  );
}
