import type { Workbook } from 'exceljs';
import { statusShortLabels } from '@/dashboard/companyDashboardData';
import type { CompanyExcelReportInput } from './companyExcelReport';
import { dataBar, emptyRow, headerRow, printSetup, statusPill, totalRow, writeRow } from './excelRows';
import { excelDate, MS_PER_DAY } from './excelValues';

export function addParticipantsSheet(workbook: Workbook, input: CompanyExcelReportInput, brand: string) {
  const sheet = workbook.addWorksheet('Colaboradores', {
    views: [{ state: 'frozen', ySplit: 1, xSplit: 1, showGridLines: false }],
  });
  const columns = [
    { header: 'Nome', width: 32 },
    { header: 'Login', width: 18 },
    { header: 'Conta', width: 10 },
    { header: 'Situação', width: 16 },
    { header: 'Dias entregues', width: 10 },
    { header: 'Dias concluídos', width: 11 },
    { header: 'Vídeos', width: 9 },
    { header: 'Vídeos concluídos', width: 11 },
    { header: 'Progresso', width: 14 },
    { header: 'Tempo assistido', width: 12 },
    { header: 'Último acesso', width: 18 },
  ];
  // unit and sector come last, so the columns a company already reads stay where they are
  if (input.placement) columns.push({ header: 'Unidade', width: 24 }, { header: 'Setor', width: 24 });
  sheet.columns = columns.map(({ width }) => ({ width }));
  headerRow(sheet, 1, columns.map(({ header }) => header), brand, 1);

  const rows = [...input.rows].sort((a, b) => a.displayName.localeCompare(b.displayName, 'pt-BR'));
  rows.forEach((participant, index) => {
    const rowNumber = index + 2;
    writeRow(sheet, rowNumber, [
      participant.displayName,
      participant.loginIdentifier,
      participant.isActive ? 'Ativo' : 'Inativo',
      statusShortLabels[participant.status],
      participant.assignedTrackCount,
      participant.completedTrackCount,
      participant.lessonCount,
      participant.completedLessonCount,
      participant.progressPercentage / 100,
      participant.watchedMilliseconds / MS_PER_DAY,
      participant.lastAccessedAt ? excelDate(new Date(participant.lastAccessedAt)) : null,
      ...(input.placement ? [input.placement.get(participant.id)?.unit ?? '—', input.placement.get(participant.id)?.sector ?? '—'] : []),
    ], 1, index % 2 === 1);
    const excelRow = sheet.getRow(rowNumber);
    statusPill(excelRow.getCell(4), participant.status);
    for (const column of [5, 6, 7, 8]) excelRow.getCell(column).numFmt = '#,##0';
    excelRow.getCell(9).numFmt = '0%';
    excelRow.getCell(10).numFmt = '[h]:mm';
    excelRow.getCell(11).numFmt = 'dd/mm/yyyy hh:mm';
    if (!participant.lastAccessedAt) {
      excelRow.getCell(11).value = '—';
      excelRow.getCell(11).alignment = { horizontal: 'center', vertical: 'middle' };
    }
  });

  const last = rows.length + 1;
  if (rows.length === 0) {
    emptyRow(sheet, 2, 'Nenhum participante cadastrado.', 1, columns.length);
  } else {
    dataBar(sheet, `I2:I${last}`, 1);
    sheet.autoFilter = { from: { row: 1, column: 1 }, to: { row: last, column: columns.length } };
    totalRow(sheet, last + 1, [
      `${rows.length} participantes`, '', '', '',
      { formula: `SUM(E2:E${last})` }, { formula: `SUM(F2:F${last})` },
      { formula: `SUM(G2:G${last})` }, { formula: `SUM(H2:H${last})` },
      { formula: `IF(G${last + 1}=0,0,H${last + 1}/G${last + 1})` },
      { formula: `SUM(J2:J${last})` }, '',
    ], 1, ['', '', '', '', '#,##0', '#,##0', '#,##0', '#,##0', '0%', '[h]:mm', '']);
  }
  printSetup(sheet, input.companyName, 'landscape', '$1:$1');
}
