import { useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { findCalendarCompanies, getCalendarCompany, type CalendarChoice } from '@/api';
import { brasiliaToday } from '@/access/dates';
import { cn } from '@/lib/utils';
import { ErrorNote } from '@/components/ui/note';
import { Page, PageContent } from '@/components/ui/page';
import { useDebounced } from '@/lib/useDebounced';
import { CalendarHero } from './CalendarHero';
import { CalendarToolbar, type ToolbarActions } from './CalendarToolbar';
import { dayBeside, dayToShow } from './calendarModel';
import { askOf, paramsOf, type Ask } from './calendarView';
import { CompanyPanel } from './CompanyPanel';
import { DayPanel } from './DayPanel';
import { MonthGrid } from './MonthGrid';
import { MonthList } from './MonthList';
import { monthOf } from './months';
import { SearchPanel } from './SearchPanel';
import { SidePanel } from './SidePanel';
import { useCalendarData } from './useCalendarData';
import { YearStrip } from './YearStrip';

/**
 * The operation's calendar of trainings, made to be read the same with five companies and with a thousand: the year in
 * twelve bars, the month in days that say how many companies are in training, and beside it who they are on the day
 * chosen. A company found by its name, or chosen from a day, stays alone on the calendar until it is left.
 *
 * What is shown is in the address, so a view can be linked to and survives a reload. The calendar reads only numbers, a
 * year at a time: the names come with the day, the company or the list that is opened.
 *
 * On a computer the month and its panel fit the window, whatever its height: the page does not scroll, the names of a
 * full day do, inside the panel. On a phone the panel is under the month, and choosing a day takes the page to it.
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
  const alone = ask.company !== null;
  const { lastYear, numbers, behind, down, load, company, companyDown, loadCompany, today, bars } = useCalendarData(month, ask.company, choice);

  // what was clicked to choose a company, or to leave it, went away with its panel: the title of the new one takes the focus
  const focused = useRef(ask.company);
  useEffect(() => {
    if (focused.current === ask.company) return;
    focused.current = ask.company;
    if (document.activeElement === document.body) side.current?.querySelector<HTMLElement>('h2')?.focus({ preventScroll: true });
  }, [ask.company]);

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
  /** Enter chooses the first company the search finds, also when it is pressed before the companies are on the screen. */
  const chooseFirst = async () => {
    const [first] = await findCalendarCompanies(typed.trim()).then(found => found.companies, () => []);
    if (first) await findCompany(first.id);
  };
  const actions: ToolbarActions = {
    onMonth: goToMonth,
    onSearch: setTyped,
    // in the list there is nobody to choose: the search only filters it
    onEnter: () => { if (!ask.list) void chooseFirst(); },
    onLeave: () => go({ company: null }),
    onList: list => go({ list }),
    onDrafts: drafts => setChoice(was => ({ ...was, drafts })),
    onDemos: demos => setChoice(was => ({ ...was, demos })),
  };

  const chosen = dayBeside(month, ask.day, today, numbers);

  const panel = () => {
    if (search) return <SearchPanel onCompany={id => void findCompany(id)} search={search} />;
    if (alone) return <CompanyPanel detail={company} down={companyDown} onDay={day => goToMonth(monthOf(day))} onLeave={actions.onLeave} onRetry={loadCompany} />;
    if (chosen) return <DayPanel choice={choice} day={chosen} onCompany={id => go({ company: id, day: null, month })} onDay={openDay} today={today} year={numbers} />;
    return <SidePanel note="Escolha um dia para ver as empresas." title="Dia" />;
  };

  return (
    <PageContent>
      <Page className="short:gap-3">
        <CalendarHero behind={behind} year={lastYear}>
          <CalendarToolbar actions={actions} alone={alone} chosen={company?.company ?? null} demos={lastYear?.hasDemos ? choice.demos : null} drafts={choice.drafts} isCurrent={month === current} list={ask.list} month={month} search={typed} />
        </CalendarHero>
        <ErrorNote retry={load}>{down}</ErrorNote>
        <YearStrip alone={alone} counts={bars} month={month} onMonth={goToMonth} year={month.slice(0, 4)} />
        {ask.list
          ? <MonthList choice={choice} company={ask.company} month={month} search={search} />
          : <div className="@container">
            <div className="grid items-start gap-4 @min-[860px]:grid-cols-[minmax(0,1fr)_22rem] @min-[860px]:items-stretch">
              <MonthGrid behind={behind && numbers !== null} chosen={alone ? null : chosen} company={alone ? company : null} month={month} onOpen={openDay} onSeek={day => goToMonth(monthOf(day))} today={today} year={alone ? null : numbers} />
              <div className={cn('relative min-w-0 scroll-mt-20', search && '@max-[860px]:order-first')} ref={side}>
                <div className="@min-[860px]:absolute @min-[860px]:inset-0 @min-[860px]:flex @min-[860px]:flex-col">{panel()}</div>
              </div>
            </div>
          </div>}
      </Page>
    </PageContent>
  );
}
