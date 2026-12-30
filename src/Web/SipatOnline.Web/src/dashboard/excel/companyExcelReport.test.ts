import { describe, expect, it } from 'vitest';
import type { LearningParticipantProgress, ParticipantAccount } from '@/api';
import { summarizeCompanyProgress, summarizeParticipants } from '@/dashboard/participantProgress';
import { completionsByDate, toParticipantRows } from '@/dashboard/companyDashboardData';
import { buildCompanyExcelReport, excelReportFileName } from './companyExcelReport';
import { readableBrand } from './excelStyle';
import { scheduleDays } from './schedule';

const participants: ParticipantAccount[] = [
  { id: 'p1', displayName: 'Ana Costa', loginIdentifier: 'MAT-001', isActive: true },
  { id: 'p2', displayName: 'Bruno Lima', loginIdentifier: 'MAT-002', isActive: true },
  { id: 'p3', displayName: 'Carla Nunes', loginIdentifier: 'MAT-003', isActive: false },
];
const participation: LearningParticipantProgress[] = [
  {
    participantId: 'p1', displayName: 'Ana Costa', loginIdentifier: 'MAT-001', trackId: 't1', trackTitle: 'Ergonomia',
    assignedAt: '2026-11-16T09:00:00', lessonCount: 2, completedLessonCount: 2, progressPercentage: 100, isCompleted: true,
    watchedMilliseconds: 3_900_000, completedAt: '2026-11-17T10:00:00', lastAccessedAt: '2026-11-17T10:00:00',
  },
  {
    participantId: 'p2', displayName: 'Bruno Lima', loginIdentifier: 'MAT-002', trackId: 't1', trackTitle: 'Ergonomia',
    assignedAt: '2026-11-16T09:00:00', lessonCount: 2, completedLessonCount: 1, progressPercentage: 40, isCompleted: false,
    watchedMilliseconds: 600_000, lastAccessedAt: '2026-11-18T08:00:00',
  },
  {
    participantId: 'p1', displayName: 'Ana Costa', loginIdentifier: 'MAT-001', trackId: 't2', trackTitle: 'Comportamento seguro',
    assignedAt: '2026-11-16T09:00:00', lessonCount: 3, completedLessonCount: 3, progressPercentage: 100, isCompleted: true,
    completedAt: '2026-11-19T15:00:00',
  },
];

describe('company Excel report', () => {
  it('adds the unit and the sector of each person at the end of the collaborators sheet, when the company has them', async () => {
    const rows = toParticipantRows(summarizeParticipants(participants, participation));
    const base = { companyName: 'Acme', overview: summarizeCompanyProgress(participants, participation), rows, participation };
    const withPlaces = await buildCompanyExcelReport({ ...base, placement: new Map([['p1', { unit: 'Minas Gerais', sector: 'RH' }]]) });
    const people = withPlaces.getWorksheet('Colaboradores')!;
    expect([people.getRow(1).getCell(12).value, people.getRow(1).getCell(13).value]).toEqual(['Unidade', 'Setor']);
    expect([people.getRow(2).getCell(12).value, people.getRow(2).getCell(13).value]).toEqual(['Minas Gerais', 'RH']);
    // someone with no place says so, instead of an empty cell
    expect(people.getRow(3).getCell(12).value).toBe('—');

    const without = await buildCompanyExcelReport(base);
    expect(without.getWorksheet('Colaboradores')!.getRow(1).getCell(12).value).toBeNull();
  });

  it('builds summary, participants, heatmap and detail sheets with real numbers', async () => {
    const rows = toParticipantRows(summarizeParticipants(participants, participation));
    const workbook = await buildCompanyExcelReport({
      companyName: 'Acme & Filhos',
      overview: summarizeCompanyProgress(participants, participation),
      rows,
      participation,
      brandColor: '#d40000',
      generatedAt: new Date(2026, 10, 21, 9, 30),
    });

    expect(workbook.worksheets.map((sheet) => sheet.name))
      .toEqual(['Resumo', 'Colaboradores', 'Mapa de progresso', 'Detalhe por dia']);

    const people = workbook.getWorksheet('Colaboradores')!;
    expect(people.getRow(1).getCell(1).value).toBe('Nome');
    expect(people.getRow(2).getCell(1).value).toBe('Ana Costa');
    expect(people.getRow(2).getCell(9).value).toBe(1);
    expect(people.getRow(2).getCell(9).numFmt).toBe('0%');
    expect(people.getRow(4).getCell(3).value).toBe('Inativo');
    expect(people.autoFilter).toBeTruthy();

    const heatmap = workbook.getWorksheet('Mapa de progresso')!;
    expect(heatmap.getRow(3).values).toEqual([undefined, 'Colaborador', 'Comportamento seguro', 'Ergonomia']);
    expect(heatmap.getRow(5).getCell(2).value).toBeNull();
    expect(heatmap.getRow(5).getCell(3).value).toBe(0.4);

    expect(workbook.getWorksheet('Detalhe por dia')!.rowCount).toBe(4);

    const buffer = await workbook.xlsx.writeBuffer();
    expect(buffer.byteLength).toBeGreaterThan(5000);
  });

  it('falls back to the product green when white text would not read on the brand color', () => {
    expect(readableBrand('#d40000')).toBe('D40000');
    expect(readableBrand('#ffe066')).toBe('14694B');
    expect(readableBrand(undefined)).toBe('14694B');
  });

  it('names the file after the company and day', () => {
    expect(excelReportFileName('Indústria São José', new Date('2026-11-22T02:00:00Z'))).toBe('relatorio-treinamentos-industria-sao-jose-2026-11-21.xlsx');
    expect(excelReportFileName('Indústria São José', new Date('2026-11-22T02:00:00Z'), 'Treinamento contra incêndios'))
      .toBe('relatorio-treinamento-contra-incendios-industria-sao-jose-2026-11-21.xlsx');
  });

  it('fills calendar gaps between completions', () => {
    expect(completionsByDate(participation)).toEqual([
      { date: '2026-11-17', count: 1 },
      { date: '2026-11-18', count: 0 },
      { date: '2026-11-19', count: 1 },
    ]);
  });
});

describe('company Excel report of one training', () => {
  it('names the training in the title of the summary', async () => {
    const workbook = await buildCompanyExcelReport({
      companyName: 'Acme', overview: summarizeCompanyProgress(participants, participation),
      rows: toParticipantRows(summarizeParticipants(participants, participation)), participation, trainingTitle: 'SIPAT 2026',
    });
    expect(workbook.getWorksheet('Resumo')?.getCell('B2').value).toBe('Relatório · SIPAT 2026');
  });
});

describe('company Excel report with the schedule', () => {
  it('writes each day with its date, its content in order and who did it', async () => {
    const dated = participation.map(row => ({ ...row, sipatEventId: 's1', dayPosition: row.trackId === 't1' ? 1 : 2 }));
    const days = scheduleDays([
      { title: 'Ergonomia', date: '2026-11-16', subject: null, videoIds: ['v1', 'v2'], gameIds: ['g1'], gamePlaces: [{ gameId: 'g1', afterVideo: 1 }] },
      { title: 'Comportamento seguro', date: '2026-11-17', subject: null, videoIds: ['gone'], gameIds: [] },
    ], {
      videos: [{ video: { id: 'v1', title: 'Postura', durationMilliseconds: 120_000 } }, { video: { id: 'v2', title: 'Pausas', durationMilliseconds: 60_000 } }] as never,
      games: [{ id: 'g1', title: 'Quiz de ergonomia' }] as never,
    });
    expect(days[0].items.map(item => item.title)).toEqual(['Postura', 'Quiz de ergonomia', 'Pausas']);

    const workbook = await buildCompanyExcelReport({
      companyName: 'Acme', overview: summarizeCompanyProgress(participants, dated), rows: toParticipantRows(summarizeParticipants(participants, dated)),
      participation: dated, schedule: [{ trainingId: 's1', title: 'SIPAT 2026', startsAt: '2026-11-16T00:00:00Z', endsAt: '2026-11-21T00:00:00Z', days }],
    });
    expect(workbook.worksheets.map(sheet => sheet.name)).toEqual(['Resumo', 'Programação', 'Colaboradores', 'Mapa de progresso', 'Detalhe por dia']);
    const sheet = workbook.getWorksheet('Programação')!;
    expect(sheet.getCell('B2').value).toBe('Programação · SIPAT 2026');
    // day 1: 16/11, two videos and a game, three minutes; two people got it, both started, one finished
    expect((sheet.getRow(8).values as unknown[]).slice(2)).toEqual([1, new Date('2026-11-16T00:00:00Z'), 'Ergonomia', 2, 1, 180_000 / 86_400_000, 2, 2, 1]);
    expect(sheet.getRow(15).getCell(4).value).toBe('Postura');
    expect(sheet.getRow(18).getCell(4).value).toBe('Vídeo removido');
  });

  it('shows the days as held, a theme only when there is one, and the titles without the shelf code', async () => {
    const days = scheduleDays([
      { title: 'SIPAT Acme - Dia 1', date: '2026-12-14', subject: null, videoIds: ['v1'], gameIds: [] },
      { title: 'SIPAT Acme - Dia 2', date: '2026-12-18', subject: 'Saúde mental', videoIds: ['v2'], gameIds: [] },
    ], { videos: [{ video: { id: 'v1', title: 'A1V4 - Ergonomia', durationMilliseconds: 60_000 } }, { video: { id: 'v2', title: 'NR35 - Trabalho em altura', durationMilliseconds: 60_000 } }] as never, games: [] });
    const workbook = await buildCompanyExcelReport({
      companyName: 'Acme', overview: summarizeCompanyProgress(participants, participation), rows: toParticipantRows(summarizeParticipants(participants, participation)),
      participation, schedule: [{ trainingId: 's1', title: 'SIPAT 2026', startsAt: '2026-12-14T00:00:00Z', endsAt: '2027-01-01T00:00:00Z', days }],
    });
    const sheet = workbook.getWorksheet('Programação')!;
    expect(sheet.getCell('B3').value).toContain('Período: 14/12 a 18/12');
    expect([sheet.getCell('D8').value, sheet.getCell('D9').value]).toEqual(['—', 'Saúde mental']);
    expect([sheet.getCell('D15').value, sheet.getCell('D16').value]).toEqual(['Ergonomia', 'NR35 - Trabalho em altura']);
  });

  it('leaves the theme column out when no day has a theme', async () => {
    const days = scheduleDays([{ title: 'SIPAT Acme - Dia 1', date: '2026-12-14', subject: null, videoIds: [], gameIds: [] }], { videos: [], games: [] });
    const workbook = await buildCompanyExcelReport({
      companyName: 'Acme', overview: summarizeCompanyProgress(participants, participation), rows: toParticipantRows(summarizeParticipants(participants, participation)),
      participation, schedule: [{ trainingId: 's1', title: 'SIPAT 2026', startsAt: '2026-12-14T00:00:00Z', endsAt: '2026-12-15T00:00:00Z', days }],
    });
    const sheet = workbook.getWorksheet('Programação')!;
    expect((sheet.getRow(7).values as unknown[]).includes('Tema do dia')).toBe(false);
    expect([sheet.getCell('D7').master.address, sheet.getCell('D8').master.address]).toEqual(['C7', 'C8']);
    expect(sheet.getCell('C8').value).toEqual(new Date('2026-12-14T00:00:00Z'));
  });
});
