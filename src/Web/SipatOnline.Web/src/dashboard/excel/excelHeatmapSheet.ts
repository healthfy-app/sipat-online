import type { Workbook } from 'exceljs';
import type { CompanyExcelReportInput } from './companyExcelReport';
import { emptyRow, headerRow, printSetup } from './excelRows';
import { font, hairlineBottom, hex, INK, mix, MUTED, PAPER, thin } from './excelStyle';
import { byTrainingAndDay, columnLetter, hasSeveralTrainings } from './excelValues';
import { statusColors } from '@/dashboard/statusColors';

export function addHeatmapSheet(workbook: Workbook, input: CompanyExcelReportInput, brand: string) {
  const sheet = workbook.addWorksheet('Mapa de progresso', {
    views: [{ state: 'frozen', ySplit: 3, xSplit: 1, showGridLines: false }],
  });
  const tracks = [...input.overview.trackProgress].sort(byTrainingAndDay);
  const several = hasSeveralTrainings(input.overview);
  sheet.getColumn(1).width = 32;
  tracks.forEach((_, index) => { sheet.getColumn(index + 2).width = 13; });

  const lastColumn = Math.max(2, tracks.length + 1);
  sheet.mergeCells(1, 1, 1, lastColumn);
  const caption = sheet.getCell(1, 1);
  caption.value = 'Progresso de cada pessoa em cada dia — quanto mais escuro, mais avançado. Vazio = dia não entregue.';
  caption.font = font({ size: 10, italic: true, color: MUTED });
  caption.alignment = { vertical: 'middle' };
  sheet.getRow(1).height = 22;

  headerRow(sheet, 3, ['Colaborador', ...tracks.map((track) => (several && track.trainingTitle && !track.trackTitle.startsWith(track.trainingTitle) ? `${track.trainingTitle} · ${track.trackTitle}` : track.trackTitle))], brand, 1);
  sheet.getRow(3).height = 48;
  for (let column = 2; column <= tracks.length + 1; column++) {
    sheet.getRow(3).getCell(column).alignment = { horizontal: 'center', vertical: 'middle', wrapText: true };
  }

  const byKey = new Map(input.participation.map((track) => [`${track.participantId}|${track.trackId}`, track]));
  const people = [...input.rows]
    .filter((row) => row.assignedTrackCount > 0)
    .sort((a, b) => a.displayName.localeCompare(b.displayName, 'pt-BR'));
  people.forEach((person, index) => {
    const rowNumber = index + 4;
    const row = sheet.getRow(rowNumber);
    row.getCell(1).value = person.displayName;
    row.getCell(1).font = font({ color: INK });
    row.getCell(1).alignment = { vertical: 'middle', indent: 1 };
    row.getCell(1).border = hairlineBottom();
    tracks.forEach((track, trackIndex) => {
      const cell = row.getCell(trackIndex + 2);
      const progress = byKey.get(`${person.id}|${track.trackId}`);
      cell.value = progress ? Math.min(100, Math.max(0, progress.progressPercentage)) / 100 : null;
      cell.numFmt = '0%';
      cell.font = font({ size: 10, color: INK });
      cell.alignment = { horizontal: 'center', vertical: 'middle' };
      cell.border = { top: thin(PAPER, 'thin'), bottom: thin(PAPER, 'thin'), left: thin(PAPER, 'thin'), right: thin(PAPER, 'thin') };
    });
    row.height = 20;
  });

  if (people.length === 0 || tracks.length === 0) {
    emptyRow(sheet, 4, 'Nenhum dia entregue ainda.', 1, lastColumn);
  } else {
    const lastRow = people.length + 3;
    const range = `B4:${columnLetter(tracks.length + 1)}${lastRow}`;
    sheet.addConditionalFormatting({
      ref: range,
      rules: [{
        type: 'colorScale',
        priority: 1,
        cfvo: [{ type: 'num', value: 0 }, { type: 'num', value: 0.5 }, { type: 'num', value: 1 }],
        color: [{ argb: 'FFF1F4F2' }, { argb: `FF${mix(hex(statusColors.completed), 'FFFFFF', 0.55)}` }, { argb: `FF${hex(statusColors.completed)}` }],
      }],
    });
    // Texto branco onde o fundo é escuro (100%).
    sheet.addConditionalFormatting({
      ref: range,
      rules: [{
        type: 'cellIs', operator: 'greaterThan', formulae: ['0.79'], priority: 2,
        style: { font: { color: { argb: 'FFFFFFFF' }, bold: true } },
      }],
    });
  }
  printSetup(sheet, input.companyName, 'landscape', '$3:$3');
}
