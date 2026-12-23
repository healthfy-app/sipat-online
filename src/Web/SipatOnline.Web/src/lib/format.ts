/**
 * Dates and money as the platform shows them. Two kinds of date reach the screens:
 * - an instant (when something happened: a certificate issued, an account created) is read in Brasília, where the
 *   companies are, whatever the browser's time zone (the operation's own Chrome runs on Europe's);
 * - a calendar day of a training (`startsAt`/`endsAt`) is kept as a UTC midnight, the end exclusive, and is read in UTC.
 */
export const brasiliaZone = 'America/Sao_Paulo';

const brasiliaDayFormat = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', timeZone: brasiliaZone });
const brasiliaMomentFormat = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', timeZone: brasiliaZone });
const brasiliaShortDayFormat = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', timeZone: brasiliaZone });
const brasiliaTimeFormat = new Intl.DateTimeFormat('pt-BR', { hour: '2-digit', minute: '2-digit', timeZone: brasiliaZone });
const brasiliaShortMomentFormat = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit', timeZone: brasiliaZone });
const calendarDayFormat = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', timeZone: 'UTC' });
const calendarShortFormat = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', timeZone: 'UTC' });

const brasiliaExactFormat = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', second: '2-digit', timeZone: brasiliaZone });
const brasiliaClockFormat = new Intl.DateTimeFormat('pt-BR', { hour: '2-digit', minute: '2-digit', second: '2-digit', timeZone: brasiliaZone });

const asDate = (value: string | Date) => (typeof value === 'string' ? new Date(value) : value);

/** 21/12/2026: the day in Brasília of an instant. */
export const brasiliaDay = (moment: string | Date) => brasiliaDayFormat.format(asDate(moment));

/** 21/12/2026, 22:15: the day and the hour in Brasília of an instant. */
export const brasiliaMoment = (moment: string | Date) => brasiliaMomentFormat.format(asDate(moment));

/** 21/12: the day in Brasília of an instant, where the year goes without saying. */
export const brasiliaShortDay = (moment: string | Date) => brasiliaShortDayFormat.format(asDate(moment));

/** 22:15: the hour in Brasília of an instant. */
export const brasiliaTime = (moment: string | Date) => brasiliaTimeFormat.format(asDate(moment));

/** 21/12, 22:15: day and hour in Brasília, without the year. */
export const brasiliaShortMoment = (moment: string | Date) => brasiliaShortMomentFormat.format(asDate(moment));

/** 21/12/2026, 22:15:09: the whole instant, for a record and for the hint over a date. */
export const brasiliaExact = (moment: string | Date) => brasiliaExactFormat.format(asDate(moment));

/** 22:15:09: the running clock of Brasília. */
export const brasiliaClock = (moment: Date) => brasiliaClockFormat.format(moment);

/** 21/12/2026 (or 21/12 when short): a training's calendar day, kept as a UTC midnight. */
export const calendarDay = (day: string | Date, short = false) => (short ? calendarShortFormat : calendarDayFormat).format(asDate(day));

/** The last day of a training whose end is the exclusive UTC midnight after it. */
export const lastCalendarDay = (endsAt: string | Date, short = false) => calendarDay(new Date(asDate(endsAt).getTime() - 1), short);

/** 12.500: a count as it is written here. */
export const whole = (value: number) => value.toLocaleString('pt-BR');

/** 1 pessoa, 12.500 pessoas. */
export const plural = (count: number, one: string, many: string) => `${whole(count)} ${count === 1 ? one : many}`;

/** R$ 1.250,00 */
export const money = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

/** R$ 1.250: reais without the cents, for the axes and the small places. */
export const roundMoney = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL', maximumFractionDigits: 0 });

const compactMoneyFormat = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL', notation: 'compact', maximumFractionDigits: 1 });

/** R$ 1,3 mi: big values in a narrow place. */
export const compactMoney = (value: number) => compactMoneyFormat.format(value);
