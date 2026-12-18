/** "2027-01-15" as "15/01/2027". The server says days as text, so no time zone can move them. */
export const dayLabel = (day: string): string => day.slice(0, 10).split('-').reverse().join('/');

/** Today in Brasília (UTC-3, where the company's day turns over), as yyyy-MM-dd. */
export const brasiliaToday = (now: Date = new Date()): string => new Date(now.getTime() - 3 * 3_600_000).toISOString().slice(0, 10);

const dayNumber = (day: string): number => { const [year, month, date] = day.slice(0, 10).split('-').map(Number); return Date.UTC(year, month - 1, date) / 86_400_000; };

/** Whole days from today to a day: 0 on that day, negative after it. */
export const daysUntil = (day: string, now: Date = new Date()): number => dayNumber(day) - dayNumber(brasiliaToday(now));

/** The days before the end in which the panel already says it is coming. */
export const warningDays = 7;
