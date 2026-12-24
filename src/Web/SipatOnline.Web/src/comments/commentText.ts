import { brasiliaToday, daysUntil } from '@/access/dates';
import { brasiliaTime, brasiliaZone } from '@/lib/format';
import { limits } from '@/lib/limits';

/** The longest comment the server keeps (CommentLimits.MaximumLength). */
export const MAXIMUM = limits.comment;

// days and hours are said in Brasília, where the companies are, whatever the zone of the browser
const day = new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'long', timeZone: brasiliaZone });
const dayOfYear = new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'long', year: 'numeric', timeZone: brasiliaZone });

/** When a comment was written, as people say it: "há 5 min", "ontem às 13:15", "11 de junho, 13:15". */
export function commentTime(iso: string, now: Date = new Date()): string {
  const at = new Date(iso);
  const minutes = Math.floor((now.getTime() - at.getTime()) / 60_000);
  if (minutes < 1) return 'agora';
  if (minutes < 60) return `há ${minutes} min`;
  const date = brasiliaToday(at);
  const days = -daysUntil(date, now);
  if (days === 0) return `hoje às ${brasiliaTime(at)}`;
  if (days === 1) return `ontem às ${brasiliaTime(at)}`;
  return `${(date.slice(0, 4) === brasiliaToday(now).slice(0, 4) ? day : dayOfYear).format(at)}, ${brasiliaTime(at)}`;
}

