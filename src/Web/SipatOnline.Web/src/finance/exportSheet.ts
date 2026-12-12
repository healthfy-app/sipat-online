import type { FinanceReport } from '@/api';
import { downloadCsv } from '@/collaborators/csvFile';
import { dayText, saleStatus, statusNames } from './format';

/**
 * A cell of the sheet. A name or a note that would start a formula in a spreadsheet (a company's name on a site order
 * is written by whoever bought) gets an apostrophe in front, so it stays text.
 */
function cell(value: string | number | null): string {
  const text = String(value ?? '');
  return `"${(/^[=+\-@\t\r]/.test(text) ? `'${text}` : text).replaceAll('"', '""')}"`;
}

/** 3000,5 as a spreadsheet in Portuguese reads a number: 3000,50 */
const decimal = (value: number) => value.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2, useGrouping: false });

/** Every sale of the year, a line each, for a spreadsheet: `;` between the cells and the mark that makes Excel read the accents. */
export function salesSheet(report: FinanceReport): string {
  const head = ['Empresa', 'Origem', 'Data', 'Valor (R$)', 'Pessoas', 'Valor por pessoa (R$)', 'Situação', 'Pedido do site', 'Observação'];
  const lines = report.companies.flatMap(company => company.sales.map(sale => [
    company.name, sale.origin === 'Site' ? 'Site' : 'Por fora', dayText(sale.day), decimal(sale.value), sale.people,
    sale.people > 0 ? decimal(sale.value / sale.people) : '', statusNames[saleStatus(sale, report.today)], sale.number, sale.note,
  ]));
  return `﻿${[head, ...lines].map(line => line.map(cell).join(';')).join('\r\n')}`;
}

/** Hands the year's sales over as a file; answers how many went. */
export function downloadSales(report: FinanceReport): number {
  downloadCsv(`financeiro-${report.year}.csv`, salesSheet(report));
  return report.companies.reduce((count, company) => count + company.sales.length, 0);
}
