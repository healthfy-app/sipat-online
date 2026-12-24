import type { Workbook } from 'exceljs';
import type { ParticipantProgressStatus } from '@/dashboard/participantProgress';
import { statusShortLabels } from '@/dashboard/companyDashboardData';
import type { CompanyExcelReportInput } from './companyExcelReport';
import { dataBar, emptyRow, headerRow, printSetup, statusPill, writeRow } from './excelRows';
import { dateOrNull, hasSeveralTrainings, MS_PER_DAY } from './excelValues';
import { hasStarted } from '@/dashboard/participantProgress';

// one for the whole sheet: asked for at each comparison, it is half of the time a large company's rows take to sort
const inPortuguese = new Intl.Collator('pt-BR');

export function addDetailSheet(workbook: Workbook, input: CompanyExcelReportInput, brand: string) {
  const sheet = workbook.addWorksheet('Detalhe por dia', {
    views: [{ state: 'frozen', ySplit: 1, showGridLines: false }],
  });
  const several = hasSeveralTrainings(input.overview);
  const columns = [
    { header: 'Nome', width: 30 },
    { header: 'Login', width: 18 },
    { header: 'Dia', width: 40 },
    { header: 'Vídeos', width: 8 },
    { header: 'Vídeos concluídos', width: 11 },
    { header: 'Progresso', width: 13 },
    { header: 'Situação', width: 14 },
    { header: 'Tempo assistido', width: 12 },
    { header: 'Recebido em', width: 13 },
    { header: 'Concluído em', width: 17 },
    { header: 'Último acesso', width: 17 },
    // last, so the columns a company already reads stay where they are
    ...(several ? [{ header: 'Treinamento', width: 32 }] : []),
  ];
  sheet.columns = columns.map(({ width }) => ({ width }));
  headerRow(sheet, 1, columns.map(({ header }) => header), brand, 1);

  const records = [...input.participation].sort((a, b) =>
    inPortuguese.compare(a.displayName, b.displayName) || inPortuguese.compare(a.trackTitle, b.trackTitle));
  records.forEach((track, index) => {
    const rowNumber = index + 2;
    const status: ParticipantProgressStatus = track.isCompleted ? 'completed'
      : hasStarted(track) ? 'in-progress' : 'not-started';
    writeRow(sheet, rowNumber, [
      track.displayName,
      track.loginIdentifier,
      track.trackTitle,
      track.lessonCount,
      track.completedLessonCount,
      Math.min(100, Math.max(0, track.progressPercentage)) / 100,
      statusShortLabels[status],
      (track.watchedMilliseconds ?? 0) / MS_PER_DAY,
      dateOrNull(track.assignedAt),
      dateOrNull(track.completedAt),
      dateOrNull(track.lastAccessedAt),
      ...(several ? [track.sipatTitle ?? '—'] : []),
    ], 1, index % 2 === 1);
    const row = sheet.getRow(rowNumber);
    statusPill(row.getCell(7), status);
    row.getCell(4).numFmt = '#,##0';
    row.getCell(5).numFmt = '#,##0';
    row.getCell(6).numFmt = '0%';
    row.getCell(8).numFmt = '[h]:mm';
    row.getCell(9).numFmt = 'dd/mm/yyyy';
    row.getCell(10).numFmt = 'dd/mm/yyyy hh:mm';
    row.getCell(11).numFmt = 'dd/mm/yyyy hh:mm';
  });

  if (records.length === 0) {
    emptyRow(sheet, 2, 'Nenhum dia entregue ainda.', 1, columns.length);
  } else {
    const last = records.length + 1;
    dataBar(sheet, `F2:F${last}`, 1);
    sheet.autoFilter = { from: { row: 1, column: 1 }, to: { row: last, column: columns.length } };
  }
  printSetup(sheet, input.companyName, 'landscape', '$1:$1');
}
