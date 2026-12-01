/*
 * When the days open, in a training whose days open each on its own date: at midnight of the date in Brasília, wherever
 * the person is. The server decides what is open; here it is only said, and asked again once the date comes.
 */

const brasiliaBehindUtc = 3 * 3_600_000;

/** The date it is now in Brasília ("2026-12-07"). */
export const todayInBrasilia = (now: Date = new Date()): string => new Date(now.getTime() - brasiliaBehindUtc).toISOString().slice(0, 10);

const tomorrowInBrasilia = (now: Date) => todayInBrasilia(new Date(now.getTime() + 24 * 3_600_000));

/** "2026-12-10" -> "10/12". */
export const dayAndMonth = (date: string): string => `${date.slice(8, 10)}/${date.slice(5, 7)}`;

const weekday = new Intl.DateTimeFormat('pt-BR', { weekday: 'short', timeZone: 'UTC' });

/** When a day still to come opens: "amanhã", "qui, 10/12" ("hoje" once its date comes). */
export function opensWhen(date: string, now: Date = new Date()): string {
  if (date <= todayInBrasilia(now)) return 'hoje';
  if (date === tomorrowInBrasilia(now)) return 'amanhã';
  return `${weekday.format(new Date(`${date}T00:00:00Z`)).replace('.', '')}, ${dayAndMonth(date)}`;
}
