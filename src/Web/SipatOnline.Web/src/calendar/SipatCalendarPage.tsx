import { useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { brasiliaToday } from '@/access/dates';
import { ErrorNote } from '@/components/ui/note';
import { Page, PageContent } from '@/components/ui/page';
import { TooltipProvider } from '@/components/ui/tooltip';
import { CalendarHero } from './CalendarHero';
import { CalendarKey, CalendarLegend } from './CalendarLegend';
import { CalendarList } from './CalendarList';
import { onDay, tailOf, tallyOf } from './calendarModel';
import { CalendarMonths } from './CalendarMonths';
import { CalendarToolbar, type ToolbarActions } from './CalendarToolbar';
import { askOf, densityOf, limitsOf, paramsOf, type Ask } from './calendarView';
import { DaySheet } from './DaySheet';
import type { OpenStretch } from './MonthCard';
import { addMonths, monthOf, monthsFrom } from './months';
import { useCalendarView } from './useCalendarView';
import { useLit } from './useLit';
import { useSipatCalendar } from './useSipatCalendar';

/**
 * The operation's calendar of trainings: every company's training painted on the days it has, month by month. Until when
 * each company is open is a ring on that day, and the days up to it are painted only for the company in focus, so the
 * calendar stays a drawing of what happens on each day. What is asked for (the first month, how many months, the list in
 * the place of the drawing) is in the address, so a view can be linked to and survives a reload.
 *
 * The months come from the address, not from the answer: the page moves at once, and the lines of the months that were
 * not on the screen are drawn as soon as their answer comes.
 */
export default function SipatCalendarPage() {
  const [params, setParams] = useSearchParams();
  const ask = useMemo(() => askOf(params), [params]);
  const { calendar, loading, down, load } = useSipatCalendar(ask.month, ask.span);
  const [drafts, setDrafts] = useState(true);
  const [demos, setDemos] = useState(false);
  const [only, setOnly] = useState<ReadonlySet<string>>(() => new Set());
  const [lit, light] = useLit();
  const [opened, setOpened] = useState<string | null>(null);

  const today = calendar?.today ?? brasiliaToday();
  const current = monthOf(today);
  const first = ask.month ?? current;
  const months = useMemo(() => monthsFrom(first, ask.span), [first, ask.span]);
  const density = densityOf(ask.span);
  const view = useCalendarView(calendar, months, limitsOf[density], { drafts, demos, only });

  // one company chosen alone is in focus without the pointer: its open days stay painted
  const focus = lit ?? (view.chosen.size === 1 ? [...view.chosen][0] : null);
  const stretch = useMemo((): OpenStretch | null => {
    const tail = view.entries.filter(entry => entry.company.id === focus).map(tailOf).find(Boolean);
    return tail && focus ? { ...tail, paint: view.paints.get(focus) } : null;
  }, [focus, view.entries, view.paints]);

  /** The current month is the plain address: asking for it by name is the same as asking for nothing. */
  const go = (next: Partial<Ask>) => {
    const wanted = { ...ask, ...next };
    setParams(paramsOf({ ...wanted, month: wanted.month === current ? null : wanted.month }), { replace: true });
  };
  /** A day outside the months shown: they move just enough to bring its month in. */
  const seek = (day: string) => go({ month: monthOf(day) < first ? monthOf(day) : addMonths(monthOf(day), 1 - ask.span) });
  const actions: ToolbarActions = {
    onMonth: month => go({ month }),
    onSpan: span => go({ month: first, span }),
    onList: list => go({ list }),
    onDrafts: setDrafts,
    onDemos: setDemos,
  };
  const onOpened = opened ? onDay(view.entries, opened) : null;

  return (
    <PageContent>
      <Page>
        <CalendarHero isToday={months.includes(current)} tally={calendar ? tallyOf(view.entries, today) : null}>
          <CalendarToolbar actions={actions} demos={view.hasDemos ? demos : null} drafts={drafts} isCurrent={first === current} list={ask.list} month={first} span={ask.span} />
        </CalendarHero>
        <ErrorNote retry={load}>{down}</ErrorNote>
        <CalendarLegend companies={view.companies} loaded={calendar !== null} onLight={light} onOnly={setOnly} only={view.chosen} paints={view.paints} />
        {ask.list
          ? calendar && <CalendarList entries={view.entries} paints={view.paints} today={today} />
          : <TooltipProvider delayDuration={250} skipDelayDuration={300}>
            <CalendarMonths busy={loading} density={density} layout={view.layout} lit={focus} onLight={light} onOpen={setOpened} onSeek={seek}
              paints={view.paints} span={ask.span} stretch={stretch} today={today} />
          </TooltipProvider>}
        {!ask.list && <CalendarKey />}
      </Page>
      {opened && onOpened && onOpened.own.length + onOpened.stillOpen.length > 0 && <DaySheet day={opened} on={onOpened} onClose={() => setOpened(null)} paints={view.paints} />}
    </PageContent>
  );
}
