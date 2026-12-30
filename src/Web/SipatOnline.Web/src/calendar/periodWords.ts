import { dayLabel } from '@/access/dates';
import { shortDay } from './calendarWords';
import { heldIn, untilOf, type Period } from './periodModel';

/**
 * A line of the timeline in words, for the pointer that stops over it: its days of training in the month, until when it
 * is on the calendar, and whatever else there is to say of it.
 */
export function saidOf(period: Period, month: string, more: (string | false)[] = []): string {
  const held = heldIn(period, month);
  const until = untilOf(period, month);
  const days = held && (held.first === held.last ? `Treinamento em ${shortDay(held.first)}` : `Treinamento de ${shortDay(held.first)} a ${shortDay(held.last)}`);
  return [days ?? 'Sem dia de treinamento neste mês', until && `no calendário até ${dayLabel(until.day)}`, ...more].filter(Boolean).join(', ');
}
