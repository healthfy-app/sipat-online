// Rows, bars and page setup shared by the tabs of the Excel report.
import type { Cell, Worksheet } from 'exceljs';
import type { ParticipantProgressStatus } from '@/dashboard/participantProgress';
import { font, hairlineBottom, hex, INK, mix, MUTED, PAPER, solid, thin, ZEBRA } from './excelStyle';
import { statusColors } from '@/dashboard/statusColors';

type CellValue = Cell['value'];

export function sectionTitle(sheet: Worksheet, row: number, title: string, note: string): number {
  const titleCell = sheet.getCell(row, 2);
  titleCell.value = title;
  titleCell.font = font({ size: 14, bold: true, color: INK });
  const noteCell = sheet.getCell(row + 1, 2);
  noteCell.value = note;
  noteCell.font = font({ size: 9, color: MUTED });
  sheet.getRow(row).height = 22;
  return row + 2;
}

export function headerRow(sheet: Worksheet, row: number, labels: readonly string[], brand: string, startColumn: number) {
  const excelRow = sheet.getRow(row);
  excelRow.height = Math.max(excelRow.height ?? 0, 30);
  labels.forEach((label, index) => {
    const cell = excelRow.getCell(startColumn + index);
    cell.value = label;
    cell.font = font({ size: 10, bold: true, color: PAPER });
    cell.fill = solid(brand);
    cell.alignment = { vertical: 'middle', horizontal: index === 0 ? 'left' : 'center', wrapText: true, indent: index === 0 ? 1 : 0 };
    cell.border = { right: thin(mix(brand, 'FFFFFF', 0.25), 'thin') };
  });
}

export function writeRow(sheet: Worksheet, row: number, values: readonly CellValue[], startColumn: number, zebra: boolean) {
  const excelRow = sheet.getRow(row);
  excelRow.height = 20;
  values.forEach((value, index) => {
    const cell = excelRow.getCell(startColumn + index);
    cell.value = value;
    cell.font = font({ size: 10, color: index === 0 ? INK : '2F3B35' });
    cell.alignment = { vertical: 'middle', horizontal: index === 0 || typeof value === 'string' ? 'left' : 'right', indent: 1 };
    cell.border = hairlineBottom();
    if (zebra) cell.fill = solid(ZEBRA);
  });
}

export function totalRow(sheet: Worksheet, row: number, values: readonly CellValue[], startColumn: number, formats: readonly string[]) {
  const excelRow = sheet.getRow(row);
  excelRow.height = 22;
  values.forEach((value, index) => {
    const cell = excelRow.getCell(startColumn + index);
    cell.value = value;
    if (formats[index]) cell.numFmt = formats[index];
    cell.font = font({ size: 10, bold: true, color: INK });
    cell.alignment = { vertical: 'middle', horizontal: index === 0 ? 'left' : 'right', indent: 1 };
    cell.border = { top: thin(INK, 'thin'), bottom: thin(INK, 'double') };
  });
}

export function emptyRow(sheet: Worksheet, row: number, message: string, fromColumn: number, toColumn: number) {
  sheet.mergeCells(row, fromColumn, row, toColumn);
  const cell = sheet.getCell(row, fromColumn);
  cell.value = message;
  cell.font = font({ size: 10, italic: true, color: MUTED });
  cell.alignment = { horizontal: 'center', vertical: 'middle' };
  sheet.getRow(row).height = 28;
}

export function statusPill(cell: Cell, status: ParticipantProgressStatus) {
  const color = hex(statusColors[status]);
  cell.fill = solid(mix(color, 'FFFFFF', 0.82));
  cell.font = font({ size: 10, bold: true, color: status === 'in-progress' ? '7A5600' : status === 'completed' ? color : '4A5650' });
  cell.alignment = { horizontal: 'center', vertical: 'middle' };
}

/** Barras na cor de "concluído" (a mesma do painel); percentuais em escala fixa 0–100%. */
export function dataBar(sheet: Worksheet, ref: string, max?: number) {
  sheet.addConditionalFormatting({
    ref,
    rules: [{
      type: 'dataBar',
      priority: 1,
      gradient: false,
      minLength: 0,
      maxLength: 100,
      showValue: true,
      border: false,
      cfvo: [{ type: 'num', value: 0 }, max === undefined ? { type: 'max' } : { type: 'num', value: max }],
      color: { argb: `FF${mix(hex(statusColors.completed), 'FFFFFF', 0.45)}` },
    } as never],
  });
}

export function printSetup(sheet: Worksheet, companyName: string, orientation: 'portrait' | 'landscape', printTitlesRow?: string) {
  sheet.pageSetup = {
    ...sheet.pageSetup,
    paperSize: 9,
    orientation,
    fitToPage: true,
    fitToWidth: 1,
    fitToHeight: 0,
    horizontalCentered: true,
    margins: { left: 0.4, right: 0.4, top: 0.6, bottom: 0.6, header: 0.3, footer: 0.3 },
    ...(printTitlesRow ? { printTitlesRow } : {}),
  };
  sheet.headerFooter = {
    oddFooter: `&L&8${companyName.replace(/&/g, '&&')} · SIPAT Online&R&8Página &P de &N`,
  };
}
