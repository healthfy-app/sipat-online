/** The two times of the year the brand dresses up for. The names are the ones the address uses to ask for them. */
export type Season = 'natal' | 'ano-novo';

/** Brasília is three hours behind Greenwich the whole year: it has had no daylight saving since 2019. */
const brasilia = -3 * 60 * 60 * 1000;

/** The clock of Brasília, read with the UTC methods whatever the visitor's own time zone is. */
const inBrasilia = (moment: Date) => new Date(moment.getTime() + brasilia);

/**
 * What is on at this moment: Christmas from 1 December until the year turns, New Year from then until the end of
 * 2 January, and nothing for the rest of the year. Nobody puts it on or takes it off.
 */
export function seasonAt(moment: Date): Season | null {
  const here = inBrasilia(moment);
  const month = here.getUTCMonth() + 1;
  if (month === 12) return 'natal';
  return month === 1 && here.getUTCDate() <= 2 ? 'ano-novo' : null;
}

/** When that answer changes next: a page left open changes with it, on the very second. */
export function nextChange(moment: Date): Date {
  const here = inBrasilia(moment), year = here.getUTCFullYear();
  const newYearIsOver = Date.UTC(year, 0, 3), christmasStarts = Date.UTC(year, 11, 1), yearTurns = Date.UTC(year + 1, 0, 1);
  const next = [newYearIsOver, christmasStarts].find(turn => turn > here.getTime()) ?? yearTurns;
  return new Date(next - brasilia);
}

/** The year that is wished: the one that has just begun or, for who looks at New Year before its day, the one to come. */
export function yearWished(moment: Date): number {
  const here = inBrasilia(moment);
  return here.getUTCFullYear() + (here.getUTCMonth() >= 6 ? 1 : 0);
}

/**
 * The season the address asks for, to look at one before its day: `?tema=natal`, `?tema=ano-novo`, and `?tema=nenhum`
 * for the page of the rest of the year. Undefined when it asks for none of them.
 */
export function seasonAsked(search: string): Season | null | undefined {
  const asked = new URLSearchParams(search).get('tema');
  if (asked === 'natal' || asked === 'ano-novo') return asked;
  return asked === 'nenhum' ? null : undefined;
}
