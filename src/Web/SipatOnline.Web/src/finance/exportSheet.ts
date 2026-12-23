import { downloadCsv } from '@/collaborators/csvFile';
import { historyStatusNames, type HistorySale } from './salesHistory';
import { dayLabel } from '@/access/dates';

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

/** The sales, a line each, for a spreadsheet: `;` between the cells and the mark that makes Excel read the accents. */
export function salesSheet(sales: HistorySale[]): string {
  const head = ['Empresa', 'Origem', 'Data', 'Valor (R$)', 'Pessoas', 'Valor por pessoa (R$)', 'Situação', 'Pedido do site', 'Observação', 'CNPJ', 'Comprador', 'E-mail', 'Telefone'];
  const lines = sales.map(sale => [
    sale.company, sale.origin === 'Site' ? 'Site' : 'Por fora', dayLabel(sale.day), decimal(sale.value), sale.people,
    sale.people > 0 ? decimal(sale.value / sale.people) : '', historyStatusNames[sale.status], sale.number, sale.note,
    sale.buyer?.cnpj ?? null, sale.buyer?.name ?? null, sale.buyer?.email ?? null, sale.buyer?.phone ?? null,
  ]);
  return `﻿${[head, ...lines].map(line => line.map(cell).join(';')).join('\r\n')}`;
}

/** Hands the sales over as a file. */
export const downloadSales = (year: number, sales: HistorySale[]) => downloadCsv(`vendas-${year}.csv`, salesSheet(sales));
