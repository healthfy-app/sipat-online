import { describe, expect, it } from 'vitest';
import type { GameModule } from '@/api';
import { planToCsv } from './csv';
import { addDays, dayDuration, formatClock, formatSpan, fromProgramDay, newDay, shortDate, toProgramDay, videoCode, type Catalog } from './model';

const video = (id: string, title: string, minutes: number) => ({ id, title, durationMs: minutes * 60000, code: videoCode(title) });
const game = (id: string, title: string): GameModule => ({ id, title, gameType: 'Quiz', questions: [], createdAt: '', usageCount: 0 });

const catalog: Catalog = {
  videos: new Map([
    video('v1', 'A1V4-Ergonomia e doenças psicossociais', 3),
    video('v2', 'A5V1-Ferramentas de atenção e concentração', 2),
    video('v3', 'A1V7-A dinâmica do trabalho sentado', 4),
  ].map(item => [item.id, item])),
  subjects: [],
  games: new Map([game('g1', 'Caça palavras'), game('g2', 'Quiz de EPI')].map(item => [item.id, item])),
};

describe('plan to csv', () => {
  it('writes titles, dates, subjects, videos and games, one day per row', () => {
    const day = newDay(0, '2026-11-09');
    day.title = 'Dia 1 · Boa postura; mais saúde';
    day.subject = 'Ergonomia';
    day.videos[0] = 'v1'; day.videos[1] = 'v3';
    day.games[0] = 'g1';
    const csv = planToCsv([day], catalog);
    expect(csv.startsWith('\ufeffDia;Data;Título do dia;Assunto;Vídeo 1')).toBe(true);
    const row = csv.split('\r\n')[1];
    expect(row.startsWith('1;2026-11-09;"Dia 1 · Boa postura; mais saúde";Ergonomia;A1V4-Ergonomia e doenças psicossociais;A1V7-A dinâmica do trabalho sentado;')).toBe(true);
    expect(row).toContain(';Caça palavras');
  });
});

describe('model helpers', () => {
  it('adds up the time of the day and formats it like the sheet', () => {
    const day = newDay(0);
    day.videos[0] = 'v1'; day.videos[1] = 'v2';
    expect(dayDuration(day, catalog)).toBe(5 * 60000);
    expect(formatClock(5 * 60000)).toBe('0:05:00');
    expect(formatClock(1 * 3600000 + 27 * 60000 + 57000)).toBe('1:27:57');
    expect(formatSpan(22 * 60000)).toBe('22 min');
    expect(formatSpan(88 * 60000)).toBe('1 h 28 min');
  });
  it('moves dates across month ends and shows the weekday', () => {
    expect(addDays('2026-11-29', 2)).toBe('2026-12-01');
    expect(shortDate('2026-11-09')).toMatch(/09\/11/);
    expect(shortDate('')).toBe('');
  });
  it('keeps the id of a saved day and drops empty slots when saving', () => {
    const slots = fromProgramDay({ id: 'd1', title: 'Dia 1', date: null, subject: null, videoIds: ['v1'], gameIds: [] });
    expect(slots.videos).toHaveLength(5);
    expect(toProgramDay(slots)).toMatchObject({ id: 'd1', title: 'Dia 1', date: null, subject: null, videoIds: ['v1'], gameIds: [] });
  });
});
