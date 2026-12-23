import { brasiliaToday, daysUntil } from '@/access/dates';

/** The longest comment the server keeps (CommentRules.MaximumLength). */
export const MAXIMUM = 1000;

// days and hours are said in Brasília, where the companies are, whatever the zone of the browser
const timeZone = 'America/Sao_Paulo';
const clock = new Intl.DateTimeFormat('pt-BR', { hour: '2-digit', minute: '2-digit', timeZone });
const day = new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'long', timeZone });
const dayOfYear = new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'long', year: 'numeric', timeZone });

/** When a comment was written, as people say it: "há 5 min", "ontem às 13:15", "11 de junho, 13:15". */
export function commentTime(iso: string, now: Date = new Date()): string {
  const at = new Date(iso);
  const minutes = Math.floor((now.getTime() - at.getTime()) / 60_000);
  if (minutes < 1) return 'agora';
  if (minutes < 60) return `há ${minutes} min`;
  const date = brasiliaToday(at);
  const days = -daysUntil(date, now);
  if (days === 0) return `hoje às ${clock.format(at)}`;
  if (days === 1) return `ontem às ${clock.format(at)}`;
  return `${(date.slice(0, 4) === brasiliaToday(now).slice(0, 4) ? day : dayOfYear).format(at)}, ${clock.format(at)}`;
}

export const sayError = (error: unknown): string => (error instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
  : error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');

export const countOf = (total: number, one: string, many: string): string => `${total.toLocaleString('pt-BR')} ${total === 1 ? one : many}`;
