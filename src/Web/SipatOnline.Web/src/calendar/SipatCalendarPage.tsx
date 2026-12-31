import { useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { findCalendarCompanies, getCalendarCompany, getCalendarPeriods, type CalendarChoice } from '@/api';
import { brasiliaToday } from '@/access/dates';
import { ErrorNote } from '@/components/ui/note';
import { Page, PageContent } from '@/components/ui/page';
import { usePageSize } from '@/components/ui/pagination';
import { latestOnly } from '@/lib/latestOnly';
import { useDebounced } from '@/lib/useDebounced';
import { useResetOn } from '@/lib/useResetOn';
import { CalendarHero } from './CalendarHero';
import { CalendarToolbar, type ToolbarActions } from './CalendarToolbar';
import { dayToShow } from './calendarModel';
import { askOf, paramsOf, type Ask } from './calendarView';
import { CompaniesTimeline } from './CompaniesTimeline';
import { CompanyTimeline } from './CompanyTimeline';
import { MonthBoard } from './MonthBoard';
import { MonthList } from './MonthList';
import { monthOf } from './months';
import { linesOver } from './periodModel';
import { useCalendarData, type Handed } from './useCalendarData';
import { useMonthLines } from './useMonthLines';
import { YearStrip } from './YearStrip';

/**
 * The operation's calendar of trainings, made to be read the same with five companies and with a thousand. Over it, the
 * year in twelve bars. Under them, the month in one of three ways: in weeks, which is how the calendar opens, whose days
 * say how many companies are in training or, while the companies are few, with the line of each one over the weeks, and
 * with who they are beside it; the timeline, with a line for each company from the day it comes to the calendar to the day
 * it leaves it; and the list of trainings. A company found by its name, or chosen from a line or a day, stays alone on the
 * calendar until it is left, or until another name is written: the search looks among every company again.
 *
 * What is shown is in the address, so a view can be linked to and survives a reload. The calendar reads numbers a year at
 * a time, and names only for what is on the screen: a page of the lines, a day, a company, the list.
 *
 * On a computer the month with its panel fits the window, whatever its height, and the page does not scroll. The timeline
 * is as long as its lines: the page scrolls, with the days of the month kept at the top. On a phone everything is one
 * under the other.
 */
export default function SipatCalendarPage() {
  const [params, setParams] = useSearchParams();
  const ask = useMemo(() => askOf(params), [params]);
  const [choice, setChoice] = useState<CalendarChoice>({ drafts: true, demos: false });
  const [typed, setTyped] = useState('');
  const search = useDebounced(typed.trim());
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const [handed, setHanded] = useState<Handed | null>(null);
  const [seeking, setSeeking] = useState(false);
  const [seeks] = useState(latestOnly);
  useEffect(() => seeks.forget, [seeks]);

  const stage = useRef<HTMLDivElement>(null);
  // what is asked now, for what is answered later: a company that comes after the month was changed stays in that month
  const asked = useRef(ask);
  useEffect(() => { asked.current = ask; }, [ask]);

  const current = monthOf(brasiliaToday());
  const month = ask.month ?? current;
  const alone = ask.company !== null;
  const { lastYear, numbers, behind, down, load, company, companyDown, loadCompany, today, bars } = useCalendarData(month, ask.company, choice, handed);
  useResetOn([month, choice, search, size], () => setPage(0));

  // the lines of the companies: the timeline is made of them, and the month has them over its weeks while they are few
  const inTraining = numbers ? numbers.months[Number(month.slice(5, 7)) - 1] : null;
  const onTimeline = ask.view === 'timeline';
  const lines = useMonthLines({ month, choice, view: ask.view, alone, inTraining, typed, search }, { page, size, setPage });

  // what was clicked to choose a company, or to leave it, went away with what it was in: the title of what came takes the focus
  const focused = useRef(ask.company);
  useEffect(() => {
    if (focused.current === ask.company) return;
    focused.current = ask.company;
    if (document.activeElement === document.body) stage.current?.querySelector<HTMLElement>('h2')?.focus({ preventScroll: true });
  }, [ask.company]);

  /** The current month is the plain address: asking for it by name is the same as asking for nothing. */
  const go = (next: Partial<Ask>) => {
    const to = { ...asked.current, ...next };
    asked.current = to;
    setParams(paramsOf({ ...to, month: to.month === current ? null : to.month }), { replace: true });
  };
  const goToMonth = (to: string | null) => go({ month: to, day: null });
  const openDay = (day: string) => {
    setTyped('');
    go({ month: monthOf(day), day, company: null, view: 'month' });
  };
  /**
   * A company takes the calendar once what it has is in hand: until then the screen stays as it is, so nothing is emptied
   * on the way, and the company is read only once. One found by its name may have nothing in the month on the screen: the
   * calendar goes to where it has.
   */
  const chooseCompany = async (id: string, byName = false) => {
    const stillWanted = seeks.ask();
    setSeeking(true);
    const detail = await getCalendarCompany(id, choice).catch(() => null);
    if (!stillWanted()) return;
    setSeeking(false);
    setTyped('');
    if (detail) setHanded({ detail, choice });
    const day = byName && detail ? dayToShow(detail.trainings, today) : null;
    go({ company: id, day: null, ...(day ? { month: monthOf(day) } : {}) });
  };
  /**
   * Enter chooses the first company the search finds, also when it is pressed before the companies are on the screen. On
   * the timeline that is the first of the lines the name leaves in the month, which is the one seen, and the calendar
   * stays in the month; with no line of that name in it, it is the first there is in the whole calendar.
   *
   * Looking takes time, and the last thing asked for is the one that counts: a company chosen while the name was looked
   * for is not taken away by what the name finds, and a company that was on its way when Enter came no longer comes.
   */
  const chooseFirst = async () => {
    const name = typed.trim();
    const stillWanted = seeks.ask();
    setSeeking(false);
    if (onTimeline) {
      const seen = lines.searched === name && !lines.behind ? lines.periods?.companies : null;
      const [line] = seen ?? await getCalendarPeriods(month, choice, { offset: 0, limit: 1, search: name }).then(found => found.companies, () => []);
      if (!stillWanted()) return;
      if (line) return chooseCompany(line.company.id);
    }
    const [first] = await findCalendarCompanies(name, choice).then(found => found.companies, () => []);
    if (first && stillWanted()) await chooseCompany(first.id, true);
  };
  const leave = () => go({ company: null });
  const actions: ToolbarActions = {
    onMonth: goToMonth,
    onSearch: setTyped,
    // in the list there is nobody to choose: the search only filters it
    onEnter: () => { if (ask.view !== 'list') void chooseFirst(); },
    onLeave: leave,
    onView: view => go({ view }),
    onDrafts: drafts => setChoice(was => ({ ...was, drafts })),
    onDemos: demos => setChoice(was => ({ ...was, demos })),
  };

  const view = () => {
    if (ask.view === 'month') {
      return (
        <MonthBoard alone={alone ? { detail: company, down: companyDown, onRetry: loadCompany, onLeave: leave } : null} behind={(behind && numbers !== null) || seeking} choice={choice} day={ask.day}
          lines={linesOver(month, inTraining, { periods: lines.periods, searched: lines.searched, failed: lines.down !== '' })} month={month} onCompany={(id, byName) => void chooseCompany(id, byName)}
          onMonth={goToMonth} onOpen={openDay} search={search} today={today} year={numbers} />
      );
    }
    if (alone && !lines.listed) return <CompanyTimeline behind={seeking || lines.searching} detail={company} down={companyDown} month={month} onLeave={leave} onMonth={goToMonth} onRetry={loadCompany} today={today} />;
    return (
      <CompaniesTimeline behind={lines.behind || seeking} down={lines.down} month={month} onCompany={id => void chooseCompany(id)} onDay={openDay} onMonth={goToMonth} onRetry={lines.load}
        paging={{ page, size, onPage: setPage, onSize: setSize }} periods={lines.periods} search={search} today={today} year={lastYear} />
    );
  };

  return (
    <PageContent>
      <Page className="short:gap-3">
        <CalendarHero behind={behind} choice={choice} onCompany={id => void chooseCompany(id, true)} year={lastYear}>
          <CalendarToolbar actions={actions} alone={alone} chosen={company?.company ?? null} demos={lastYear?.hasDemos ? choice.demos : null} drafts={choice.drafts} isCurrent={month === current} month={month} search={typed} view={ask.view} />
        </CalendarHero>
        <ErrorNote retry={load}>{down}</ErrorNote>
        <YearStrip alone={alone} counts={bars} month={month} onMonth={goToMonth} year={month.slice(0, 4)} />
        {ask.view === 'list'
          ? <MonthList choice={choice} company={ask.company} month={month} search={search} />
          : <div className="@container" ref={stage}>{view()}</div>}
      </Page>
    </PageContent>
  );
}
