import type { Workbook, Worksheet } from 'exceljs';
import { hasStarted } from '@/dashboard/participantProgress';
import { periodLabel, runtime } from '@/trainings/trainingFormat';
import type { CompanyExcelReportInput } from './companyExcelReport';
import { headerRow, printSetup, sectionTitle, totalRow, writeRow } from './excelRows';
import { font, MUTED, PAPER, solid } from './excelStyle';
import { excelDay, MS_PER_DAY } from './excelValues';
import type { ScheduleDay, TrainingSchedule } from './schedule';

const DAY_FORMAT = '[$-416]ddd, dd/mm/yyyy';
const LAST_COLUMN = 10;

/** "Programação": the days of each training, with date and content, and how many people did each one. The evidence that it was held. */
export function addScheduleSheet(workbook: Workbook, input: CompanyExcelReportInput, brand: string) {
  const schedule = (input.schedule ?? []).filter(training => training.days.length > 0);
  if (schedule.length === 0) return;
  const sheet = workbook.addWorksheet('Programação', { views: [{ showGridLines: false }] });
  sheet.columns = [{ width: 3 }, { width: 8 }, { width: 18 }, { width: 60 }, { width: 10 }, { width: 10 }, { width: 12 }, { width: 12 }, { width: 12 }, { width: 12 }];

  let row = 2;
  for (const training of schedule) {
    row = addTitle(sheet, row, training, input, brand);
    row = addDays(sheet, row, training, input, brand);
    row = addContent(sheet, row + 2, training, brand) + 3;
  }
  printSetup(sheet, input.companyName, 'portrait');
}

const videosOf = (day: ScheduleDay) => day.items.filter(item => item.kind === 'video');
const lengthOf = (day: ScheduleDay) => videosOf(day).reduce((total, video) => total + (video.durationMilliseconds ?? 0), 0);
const dateOf = (day: ScheduleDay) => (day.date ? excelDay(day.date) : '—');
/** A title that only numbers the day ("SIPAT - Dia 1") says nothing the "Dia" column does not: then the subject, or nothing. */
const themeOf = (day: ScheduleDay) => (new RegExp(`^(.*\\bdia\\s*0*${day.position})?$`, 'i').test(day.title.trim()) ? day.subject || '—' : day.title);
/** How many lines a title takes in the content column. */
const linesOf = (title: string) => Math.max(1, Math.ceil(title.length / 62));

/** From the first day to the last, as they were held; a training with no dated day keeps its own period. */
function periodOf(training: TrainingSchedule) {
  const dates = training.days.flatMap(day => (day.date ? [day.date] : [])).sort();
  if (dates.length > 0) return periodLabel(dates[0], new Date(Date.parse(dates[dates.length - 1]) + MS_PER_DAY).toISOString());
  return training.startsAt ? periodLabel(training.startsAt, training.endsAt || training.startsAt) : '';
}

function addTitle(sheet: Worksheet, row: number, training: TrainingSchedule, input: CompanyExcelReportInput, brand: string) {
  const videos = training.days.reduce((total, day) => total + videosOf(day).length, 0);
  const games = training.days.reduce((total, day) => total + day.items.length, 0) - videos;
  const length = training.days.reduce((total, day) => total + lengthOf(day), 0);
  const period = periodOf(training);
  const lines = [
    { text: `Programação · ${training.title}`, size: 18, bold: true, height: 36 },
    { text: [
      input.companyName, period && `Período: ${period}`,
      `${training.days.length} ${training.days.length === 1 ? 'dia' : 'dias'}`, `${videos} ${videos === 1 ? 'vídeo' : 'vídeos'}`,
      games > 0 && `${games} ${games === 1 ? 'jogo' : 'jogos'}`, length > 0 && runtime(length),
    ].filter(Boolean).join('  ·  '), size: 11, bold: false, height: 24 },
  ];
  lines.forEach((line, index) => {
    sheet.mergeCells(row + index, 2, row + index, LAST_COLUMN);
    const cell = sheet.getCell(row + index, 2);
    cell.value = line.text;
    cell.font = font({ size: line.size, bold: line.bold, color: PAPER });
    cell.alignment = { vertical: 'middle', indent: 1 };
    cell.fill = solid(brand);
    sheet.getRow(row + index).height = line.height;
  });
  return row + 3;
}

/** One line a day: when it was, what it had and how many people did it. */
function addDays(sheet: Worksheet, from: number, training: TrainingSchedule, input: CompanyExcelReportInput, brand: string) {
  let row = sectionTitle(sheet, from, 'Dias realizados', 'A data de cada dia e quantas pessoas participaram');
  // with no theme on any day the column would be a row of dashes: the date takes its place
  const themed = training.days.some(day => themeOf(day) !== '—');
  const untheme = (at: number) => { if (!themed) sheet.mergeCells(at, 3, at, 4); };
  headerRow(sheet, row, ['Dia', 'Data', themed ? 'Tema do dia' : '', 'Vídeos', 'Jogos', 'Duração', 'Receberam', 'Iniciaram', 'Concluíram'], brand, 2);
  untheme(row);
  const totals = { videos: 0, games: 0, length: 0 };
  for (const day of training.days) {
    row++;
    const tracks = input.participation.filter(track => track.sipatEventId === training.trainingId && track.dayPosition === day.position);
    const videos = videosOf(day).length;
    writeRow(sheet, row, [
      day.position, dateOf(day), themed ? themeOf(day) : '', videos, day.items.length - videos, lengthOf(day) / MS_PER_DAY,
      new Set(tracks.map(track => track.participantId)).size,
      new Set(tracks.filter(track => track.isCompleted || hasStarted(track)).map(track => track.participantId)).size,
      new Set(tracks.filter(track => track.isCompleted).map(track => track.participantId)).size,
    ], 2, row % 2 === 0);
    untheme(row);
    formatDay(sheet, row);
    sheet.getRow(row).getCell(7).numFmt = '[h]:mm:ss';
    for (const column of [5, 6, 8, 9, 10]) sheet.getRow(row).getCell(column).numFmt = '#,##0';
    totals.videos += videos;
    totals.games += day.items.length - videos;
    totals.length += lengthOf(day);
  }
  totalRow(sheet, ++row, ['Total', '', '', totals.videos, totals.games, totals.length / MS_PER_DAY], 2, ['', '', '', '#,##0', '#,##0', '[h]:mm:ss']);
  return row;
}

/** Every video and game of every day, in the order people got them. */
function addContent(sheet: Worksheet, from: number, training: TrainingSchedule, brand: string) {
  let row = sectionTitle(sheet, from, 'Conteúdo de cada dia', 'Vídeos e jogos, na ordem em que foram entregues');
  headerRow(sheet, row, ['Dia', 'Data', 'Conteúdo', 'Tipo', 'Ordem', 'Duração'], brand, 2);
  for (const day of training.days) {
    if (day.items.length === 0) {
      row++;
      writeRow(sheet, row, [day.position, dateOf(day), 'Dia sem conteúdo', '—', '—', '—'], 2, day.position % 2 === 0);
      formatDay(sheet, row);
      sheet.getRow(row).getCell(4).font = font({ size: 10, italic: true, color: MUTED });
    }
    day.items.forEach((item, index) => {
      row++;
      writeRow(sheet, row, [
        day.position, dateOf(day), item.title, item.kind === 'video' ? 'Vídeo' : 'Jogo', index + 1,
        item.durationMilliseconds ? item.durationMilliseconds / MS_PER_DAY : '—',
      ], 2, day.position % 2 === 0);
      formatDay(sheet, row);
      sheet.getRow(row).getCell(7).numFmt = '[h]:mm:ss';
      sheet.getRow(row).getCell(7).alignment = { horizontal: 'right', vertical: 'middle', indent: 1 };
      sheet.getRow(row).getCell(4).alignment = { horizontal: 'left', vertical: 'middle', indent: 1, wrapText: true };
      sheet.getRow(row).height = Math.max(20, 14 * linesOf(item.title) + 6);
    });
  }
  return row;
}

function formatDay(sheet: Worksheet, row: number) {
  const [day, date] = [sheet.getRow(row).getCell(2), sheet.getRow(row).getCell(3)];
  day.alignment = { horizontal: 'center', vertical: 'middle' };
  date.numFmt = DAY_FORMAT;
  date.alignment = { horizontal: 'left', vertical: 'middle', indent: 1 };
}
