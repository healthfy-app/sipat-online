import type { Workbook, Worksheet } from 'exceljs';
import { participantProgressStatuses } from '@/dashboard/participantProgress';
import { completionsByDate, statusLabels } from '@/dashboard/companyDashboardData';
import type { CompanyExcelReportInput } from './companyExcelReport';
import { dataBar, emptyRow, headerRow, printSetup, sectionTitle, totalRow, writeRow } from './excelRows';
import { font, hex, INK, MUTED, PAPER, solid, ZEBRA } from './excelStyle';
import { byTrainingAndDay, excelDay, hasSeveralTrainings } from './excelValues';
import { statusColors } from '@/dashboard/statusColors';

export function addSummarySheet(workbook: Workbook, input: CompanyExcelReportInput, brand: string, generatedAt: Date) {
  const sheet = workbook.addWorksheet('Resumo', {
    properties: { tabColor: { argb: `FF${brand}` } },
    views: [{ showGridLines: false }],
  });
  sheet.columns = [
    { width: 3 }, { width: 44 }, { width: 16 }, { width: 16 }, { width: 18 }, { width: 18 }, { width: 3 },
  ];

  addTitleBand(sheet, input, brand, generatedAt);
  addIndicatorCards(sheet, input, brand);
  let row = addStatusTable(sheet, 10, input, brand);
  row = addDayTable(sheet, row, input, brand);
  row = addPaceTable(sheet, row, input, brand);

  row += 2;
  sheet.mergeCells(row, 2, row, 6);
  const footnote = sheet.getCell(row, 2);
  footnote.value = `Veja também as abas ${input.schedule?.some(training => training.days.length > 0) ? 'Programação, ' : ''}Colaboradores, Mapa de progresso e Detalhe por dia.`;
  footnote.font = font({ size: 9, italic: true, color: MUTED });

  printSetup(sheet, input.companyName, 'portrait');
}

function addTitleBand(sheet: Worksheet, input: CompanyExcelReportInput, brand: string, generatedAt: Date) {
  // Faixa de título
  sheet.mergeCells('B2:F2');
  const title = sheet.getCell('B2');
  title.value = input.trainingTitle ? `Relatório · ${input.trainingTitle}` : 'Relatório de treinamentos';
  title.font = font({ size: 22, bold: true, color: PAPER });
  title.alignment = { vertical: 'middle', indent: 1 };
  sheet.getRow(2).height = 42;
  sheet.mergeCells('B3:F3');
  const subtitle = sheet.getCell('B3');
  subtitle.value = [input.companyName, input.audience && `Para quem: ${input.audience}`, `gerado em ${generatedAt.toLocaleString('pt-BR', { dateStyle: 'long', timeStyle: 'short', timeZone: 'America/Sao_Paulo' })}`].filter(Boolean).join('  ·  ');
  subtitle.font = font({ size: 11, color: PAPER });
  subtitle.alignment = { vertical: 'middle', indent: 1 };
  sheet.getRow(3).height = 24;
  for (const address of ['B2', 'B3']) sheet.getCell(address).fill = solid(brand);
  for (let column = 2; column <= 6; column++) {
    sheet.getRow(2).getCell(column).fill = solid(brand);
    sheet.getRow(3).getCell(column).fill = solid(brand);
  }
}

function addIndicatorCards(sheet: Worksheet, input: CompanyExcelReportInput, brand: string) {
  const { overview } = input;
  // Indicadores (cartões)
  const kpis: { label: string; value: number; format: string; note: string }[] = [
    { label: 'Recebem', value: overview.participantCount, format: '#,##0', note: input.outside ? `${input.outside} não recebem` : 'todos com acesso' },
    { label: 'Dias entregues', value: overview.assignedTrackCount, format: '#,##0', note: `${overview.trackProgress.length} dias distintos` },
    { label: 'Dias concluídos', value: overview.completedTrackCount, format: '#,##0', note: `de ${overview.assignedTrackCount} entregues` },
    { label: 'Vídeos concluídos', value: overview.completedLessonCount, format: '#,##0', note: `de ${overview.lessonCount}, somando todas as pessoas` },
    { label: 'Progresso geral', value: overview.overallProgressPercentage / 100, format: '0%', note: 'vídeos concluídos / entregues' },
  ];
  // B5:F7 — um cartão por coluna (B..F)
  kpis.forEach((kpi, index) => {
    const column = 2 + index;
    const label = sheet.getRow(5).getCell(column);
    const value = sheet.getRow(6).getCell(column);
    const note = sheet.getRow(7).getCell(column);
    label.value = kpi.label.toUpperCase();
    label.font = font({ size: 9, bold: true, color: MUTED });
    value.value = kpi.value;
    value.numFmt = kpi.format;
    value.font = font({ size: 24, bold: true, color: index === 4 ? brand : INK });
    note.value = kpi.note;
    note.font = font({ size: 9, color: MUTED });
    for (const cell of [label, value, note]) {
      cell.fill = solid(ZEBRA);
      cell.alignment = { horizontal: 'left', vertical: 'middle', indent: 1, wrapText: true };
    }
    label.border = { top: { style: 'medium', color: { argb: `FF${brand}` } } };
  });
  sheet.getRow(5).height = 22;
  sheet.getRow(6).height = 38;
  sheet.getRow(7).height = 30;
  // O cartão "Recebem" ocupa a coluna larga; mantém o número à esquerda.
}

/** Each table answers the last row it wrote. */
function addStatusTable(sheet: Worksheet, from: number, { overview }: CompanyExcelReportInput, brand: string) {
  // Situação dos participantes
  let row = from;
  row = sectionTitle(sheet, row, 'Situação dos participantes', 'Quantas pessoas estão em cada etapa');
  headerRow(sheet, row, ['Situação', 'Pessoas', 'Parcela'], brand, 2);
  const statusStart = row + 1;
  const total = Math.max(1, overview.participantCount);
  for (const status of participantProgressStatuses) {
    row++;
    const count = overview.participantDistribution.find((item) => item.status === status)?.count ?? 0;
    // only who receives it is counted: there is no line for who does not, nor for who lost the access
    if (count === 0 && (status === 'no-tracks' || status === 'inactive')) { row--; continue; }
    const values = [statusLabels[status], count, count / total];
    writeRow(sheet, row, values, 2, row % 2 === 0);
    const name = sheet.getRow(row).getCell(2);
    name.value = { richText: [
      { text: '●  ', font: font({ size: 12, color: hex(statusColors[status]) }) },
      { text: statusLabels[status], font: font({ color: INK }) },
    ] };
    sheet.getRow(row).getCell(3).numFmt = '#,##0';
    sheet.getRow(row).getCell(4).numFmt = '0%';
  }
  dataBar(sheet, `D${statusStart}:D${row}`, 1);
  totalRow(sheet, ++row, ['Total', overview.participantCount, overview.participantCount > 0 ? 1 : 0], 2, ['', '#,##0', '0%']);
  return row;
}

function addDayTable(sheet: Worksheet, from: number, { overview }: CompanyExcelReportInput, brand: string) {
  // Conclusão por dia
  const several = hasSeveralTrainings(overview);
  if (several) sheet.getColumn(7).width = 32;
  let row = from + 3;
  row = sectionTitle(sheet, row, 'Conclusão por dia', 'Na ordem dos dias de cada treinamento');
  headerRow(sheet, row, ['Dia', 'Receberam', 'Concluíram', 'Taxa de conclusão', 'Progresso médio', ...(several ? ['Treinamento'] : [])], brand, 2);
  const trackStart = row + 1;
  const tracks = [...overview.trackProgress].sort(byTrainingAndDay);
  for (const track of tracks) {
    row++;
    writeRow(sheet, row, [
      track.trackTitle,
      track.participantCount,
      track.completedParticipantCount,
      track.participantCount === 0 ? 0 : track.completedParticipantCount / track.participantCount,
      track.averageProgressPercentage / 100,
      ...(several ? [track.trainingTitle ?? '—'] : []),
    ], 2, row % 2 === 0);
    sheet.getRow(row).getCell(3).numFmt = '#,##0';
    sheet.getRow(row).getCell(4).numFmt = '#,##0';
    sheet.getRow(row).getCell(5).numFmt = '0%';
    sheet.getRow(row).getCell(6).numFmt = '0%';
  }
  if (tracks.length === 0) {
    row++;
    emptyRow(sheet, row, 'Nenhum dia entregue ainda.', 2, 6);
  } else {
    dataBar(sheet, `E${trackStart}:E${row}`, 1);
    dataBar(sheet, `F${trackStart}:F${row}`, 1);
  }
  return row;
}

function addPaceTable(sheet: Worksheet, from: number, input: CompanyExcelReportInput, brand: string) {
  // Ritmo de conclusão
  let row = from + 3;
  row = sectionTitle(sheet, row, 'Pessoas que concluíram um dia, por data', 'Ritmo de conclusão durante a semana');
  headerRow(sheet, row, ['Data', 'Pessoas'], brand, 2);
  const timeline = completionsByDate(input.participation);
  const timelineStart = row + 1;
  for (const point of timeline) {
    row++;
    writeRow(sheet, row, [excelDay(point.date), point.people.size], 2, row % 2 === 0);
    sheet.getRow(row).getCell(2).numFmt = '[$-416]ddd, dd/mm/yyyy';
    sheet.getRow(row).getCell(2).alignment = { horizontal: 'left', vertical: 'middle', indent: 1 };
    sheet.getRow(row).getCell(3).numFmt = '#,##0';
  }
  if (timeline.length === 0) {
    row++;
    emptyRow(sheet, row, 'Ninguém concluiu um dia ainda.', 2, 3);
  } else {
    dataBar(sheet, `C${timelineStart}:C${row}`);
  }
  return row;
}
