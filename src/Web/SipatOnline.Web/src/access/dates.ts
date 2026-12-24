/** "2027-01-15" as "15/01/2027". The server says days as text, so no time zone can move them. */
export const dayLabel = (day: string): string => day.slice(0, 10).split('-').reverse().join('/');

/** Today in Brasília (UTC-3, where the company's day turns over), or the day there of the instant given, as yyyy-MM-dd. */
export const brasiliaToday = (now: Date = new Date()): string => new Date(now.getTime() - 3 * 3_600_000).toISOString().slice(0, 10);

/** The day in Brasília of an instant the server said. */
export const brasiliaDateOf = (moment: string): string => brasiliaToday(new Date(moment));

/** The instant a day ends in Brasília, as the server keeps a validity: "até 30/12" includes the whole 30th. */
export const brasiliaEndOfDay = (day: string): string => new Date(`${day}T23:59:59-03:00`).toISOString();

const dayNumber = (day: string): number => { const [year, month, date] = day.slice(0, 10).split('-').map(Number); return Date.UTC(year, month - 1, date) / 86_400_000; };

/** Whole days from today to a day: 0 on that day, negative after it. */
export const daysUntil = (day: string, now: Date = new Date()): number => dayNumber(day) - dayNumber(brasiliaToday(now));

/** The last day (yyyy-MM-dd) of a training that ends at `endsAt`: the day in Brasília of the instant just before it ends. */
export const lastDayOf = (endsAt: string): string => brasiliaToday(new Date(Date.parse(endsAt) - 1));

/** Whether a training that ends at `endsAt` is over: its last day ended at the Brasília midnight after it, as the server says. */
export const trainingEnded = (endsAt: string, now: Date = new Date()): boolean => daysUntil(lastDayOf(endsAt), now) < 0;

/** Whether a training that starts at `startsAt` has begun: at the Brasília midnight that starts its first day, not 3 hours before. */
export const trainingStarted = (startsAt: string, now: Date = new Date()): boolean => daysUntil(startsAt.slice(0, 10), now) <= 0;

/** The days before the end in which the panel already says it is coming. */
export const warningDays = 7;

/** A day (yyyy-MM-dd) some days later, counted on the calendar, so no time zone moves it. */
export const addDays = (day: string, days: number): string => new Date((dayNumber(day) + days) * 86_400_000).toISOString().slice(0, 10);

/** The days left of a term in words: "vence hoje", "vence em 4 dias"; nothing while it is far or gone. */
const dueText = (day: string, now: Date = new Date()): string | null => {
  const left = daysUntil(day, now);
  if (left < 0 || left > warningDays) return null;
  return left === 0 ? 'vence hoje' : `vence em ${left} ${left === 1 ? 'dia' : 'dias'}`;
};

/** Where a company's last day stands, for the operation's list: "15/01/2027 · vence em 4 dias", "Encerrada em 11/12/2026" or "Sem prazo". */
export const termText = (day: string | null | undefined, now: Date = new Date()): string => {
  if (!day) return 'Sem prazo';
  if (daysUntil(day, now) < 0) return `Encerrada em ${dayLabel(day)}`;
  const due = dueText(day, now);
  return due ? `${dayLabel(day)} · ${due}` : dayLabel(day);
};
