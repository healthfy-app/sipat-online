import { brasiliaToday } from '@/access/dates';
import { saveFile, XLSX_TYPE } from '@/lib/saveFile';
import type { Workbook } from 'exceljs';
import type { LearningParticipantProgress } from '@/api';
import type { CompanyLearningOverview } from '@/dashboard/participantProgress';
import type { ParticipantRow } from '@/dashboard/companyDashboardData';
import { addDetailSheet } from './excelDetailSheet';
import { addHeatmapSheet } from './excelHeatmapSheet';
import { addParticipantsSheet } from './excelParticipantsSheet';
import { addScheduleSheet } from './excelScheduleSheet';
import type { TrainingSchedule } from './schedule';
import { readableBrand } from './excelStyle';
import { addSummarySheet } from './excelSummarySheet';
import { slug } from '@/lib/fileName';
import { shownPrimary } from '@/branding';

export interface CompanyExcelReportInput {
  companyName: string;
  overview: CompanyLearningOverview;
  rows: readonly ParticipantRow[];
  participation: readonly LearningParticipantProgress[];
  /** Cor da marca da empresa (hex). Cai no verde do produto se for clara demais. */
  brandColor?: string;
  generatedAt?: Date;
  /** The training the report is about; absent when it covers every training. */
  trainingTitle?: string;
  /** Who it is for, in one line ("Empresa inteira", "Vila Velha"), when it is of one training. */
  audience?: string;
  /** How many people with access do not receive it: they are in no number of the report. */
  outside?: number;
  /** The unit and the sector of each person (by id), when the company has them: two more columns in "Colaboradores". */
  placement?: ReadonlyMap<string, { unit: string; sector: string }>;
  /** The days of each training of the report, with dates and content: the "Programação" tab. Absent, there is no such tab. */
  schedule?: readonly TrainingSchedule[];
}

/** Planilha bonita, pronta para imprimir e filtrar, gerada no navegador (sem custo de servidor). */
export async function buildCompanyExcelReport(input: CompanyExcelReportInput): Promise<Workbook> {
  const { default: ExcelJS } = await import('exceljs');
  const workbook = new ExcelJS.Workbook();
  const generatedAt = input.generatedAt ?? new Date();
  workbook.creator = 'SIPAT Online';
  workbook.company = input.companyName;
  workbook.title = `Relatório de treinamentos · ${input.companyName}`;
  workbook.created = generatedAt;
  workbook.modified = generatedAt;

  const brand = readableBrand(input.brandColor && shownPrimary(input.brandColor));
  addSummarySheet(workbook, input, brand, generatedAt);
  addScheduleSheet(workbook, input, brand);
  addParticipantsSheet(workbook, input, brand);
  addHeatmapSheet(workbook, input, brand);
  addDetailSheet(workbook, input, brand);
  return workbook;
}

export async function downloadCompanyExcelReport(input: CompanyExcelReportInput): Promise<string> {
  const workbook = await buildCompanyExcelReport(input);
  const buffer = await workbook.xlsx.writeBuffer();
  const fileName = excelReportFileName(input.companyName, input.generatedAt ?? new Date(), input.trainingTitle);
  saveFile(new Blob([buffer], { type: XLSX_TYPE }), fileName);
  return fileName;
}

export function excelReportFileName(companyName: string, date: Date, trainingTitle?: string): string {
  const company = slug(companyName) || 'empresa';
  const day = brasiliaToday(date);
  return `relatorio-${(trainingTitle && slug(trainingTitle)) || 'treinamentos'}-${company}-${day}.xlsx`;
}
