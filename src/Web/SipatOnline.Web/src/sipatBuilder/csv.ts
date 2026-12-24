import { defaultGameRows, defaultVideoRows, type Catalog, type DaySlots } from './model';
import { asText } from '@/lib/csv';

const quote = (value: string) => {
  const text = asText(value);
  return /[;"\n\r]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
};

/** The plan as a CSV the sheet users can open in Excel: one row per day, `;` separated (Brazilian Excel). */
export function planToCsv(days: DaySlots[], catalog: Catalog): string {
  const videoColumns = Math.max(defaultVideoRows, ...days.map(day => day.videos.length));
  const gameColumns = Math.max(defaultGameRows, ...days.map(day => day.games.length));
  const header = ['Dia', 'Data', 'Título do dia', 'Assunto',
    ...Array.from({ length: videoColumns }, (_, index) => `Vídeo ${index + 1}`),
    ...Array.from({ length: gameColumns }, (_, index) => `Jogo ${index + 1}`)];
  const lines = days.map((day, index) => [
    String(index + 1), day.date, day.title, day.subject,
    ...Array.from({ length: videoColumns }, (_, slot) => (day.videos[slot] ? catalog.videos.get(day.videos[slot]!)?.title ?? '' : '')),
    ...Array.from({ length: gameColumns }, (_, slot) => (day.games[slot] ? catalog.games.get(day.games[slot]!)?.title ?? '' : '')),
  ]);
  return '﻿' + [header, ...lines].map(cells => cells.map(quote).join(';')).join('\r\n') + '\r\n';
}
