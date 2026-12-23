import { saveFile, XLSX_TYPE } from '@/lib/saveFile';
import type { Workbook } from 'exceljs';
import type { LearningParticipantProgress } from '../api';
import type { CompanyLearningOverview } from '../participantProgress';
import type { ParticipantRow } from './companyDashboardData';
import { addDetailSheet } from './excelDetailSheet';
import { addHeatmapSheet } from './excelHeatmapSheet';
import { addParticipantsSheet } from './excelParticipantsSheet';
import { readableBrand } from './excelStyle';
import { addSummarySheet } from './excelSummarySheet';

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

  const brand = readableBrand(input.brandColor);
  addSummarySheet(workbook, input, brand, generatedAt);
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
  const slugOf = (value: string) => value.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase()
    .replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
  const slug = slugOf(companyName) || 'empresa';
  const day = `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
  return `relatorio-${(trainingTitle && slugOf(trainingTitle)) || 'treinamentos'}-${slug}-${day}.xlsx`;
}
