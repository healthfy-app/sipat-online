import { isValidDate, type DaySlots } from './model';

/**
 * What still blocks saving, per day (by position) and for the name, in short phrases shown on the day itself.
 * `opensByDay`: each day opens to the participants on its own date, so none can be without one.
 */
export function findIssues(name: string, days: DaySlots[], opensByDay = false): { name: string | null; days: Record<number, string[]> } {
  const byDay: Record<number, string[]> = {};
  days.forEach((day, index) => {
    const list: string[] = [];
    if (!day.title.trim()) list.push('Falta o slogan do dia.');
    if (!day.videos.some(Boolean)) list.push('Falta um assunto com vídeos.');
    if (day.date && !isValidDate(day.date)) list.push('A data é inválida.');
    if (opensByDay && !day.date) list.push('Falta a data em que o dia abre.');
    if (list.length > 0) byDay[index] = list;
  });
  return { name: name.trim() ? null : 'Dê um nome ao treinamento.', days: byDay };
}
