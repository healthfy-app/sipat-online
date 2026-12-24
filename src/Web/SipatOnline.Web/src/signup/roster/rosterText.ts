import type { SignupRosterRow } from '@/api';
import { mapHeader } from '@/collaborators/sheet/importSheet';
import { limits } from '@/lib/limits';

const MAX_ROSTER_ROWS = limits.rosterLines;
/** Lines per call: each is one transaction on the server. */
export const ROSTER_CHUNK = 500;

type Column = 'name' | 'registration' | 'unit' | 'sector';
export interface RosterRead { rows: SignupRosterRow[]; columns: Column[]; error?: string }

const columnOf = (header: string): Column | null => {
  switch (mapHeader(header)) {
    case 'name': return 'name';
    // a company whose login is the registration may have only that column
    case 'registrationNumber': case 'login': return 'registration';
    case 'unit': return 'unit';
    case 'sector': return 'sector';
    default: return null;
  }
};
const failed = (error: string): RosterRead => ({ rows: [], columns: [], error });

/** What was pasted from Excel, as lines and cells: Excel separates the cells with tabs. */
export function pastedRecords(text: string): string[][] {
  const lines = text.replace(/\r\n?/g, '\n').split('\n');
  const first = lines.find(line => line.trim()) ?? '';
  const delimiter = ['\t', ';', ','].find(item => first.includes(item)) ?? '\t';
  return lines.map(line => line.split(delimiter).map(cell => cell.trim().replace(/^"(.*)"$/, '$1')));
}

/**
 * The HR list from a sheet or from what was pasted. With a header it goes by it; without one, the column with the
 * numbers is the registration, the first of the others is the name, and then the unit and the sector.
 */
export function readRoster(records: string[][]): RosterRead {
  const filled = records.map((cells, index) => ({ cells, row: index + 1 })).filter(line => line.cells.some(cell => cell.trim()));
  if (filled.length === 0) return failed('Nada para ler. Cole as colunas Matrícula e Nome.');

  let columns = new Map<Column, number>();
  filled[0].cells.forEach((cell, index) => {
    const column = columnOf(cell);
    if (column && !columns.has(column)) columns.set(column, index);
  });
  let lines = filled;
  if (columns.has('name') && columns.has('registration')) lines = filled.slice(1);
  else {
    const width = Math.max(...filled.map(line => line.cells.length));
    if (width < 2) return failed('São necessárias duas colunas: Matrícula e Nome.');
    const numeric = (index: number) => filled.filter(line => /\d/.test(line.cells[index] ?? '')).length;
    const registration = Array.from({ length: width }, (_, index) => index).reduce((best, index) => (numeric(index) > numeric(best) ? index : best), 0);
    const others = Array.from({ length: width }, (_, index) => index).filter(index => index !== registration);
    columns = new Map<Column, number>([['registration', registration], ['name', others[0]]]);
    if (others[1] !== undefined) columns.set('unit', others[1]);
    if (others[2] !== undefined) columns.set('sector', others[2]);
  }

  if (lines.length === 0) return failed('A lista só tem o cabeçalho.');
  if (lines.length > MAX_ROSTER_ROWS) return failed(`Envie até ${MAX_ROSTER_ROWS.toLocaleString('pt-BR')} pessoas por vez.`);
  const cell = (line: { cells: string[] }, column: Column) => (line.cells[columns.get(column) ?? -1] ?? '').trim();
  return {
    columns: [...columns.keys()],
    rows: lines.map(line => {
      const row: SignupRosterRow = { row: line.row, name: cell(line, 'name'), registration: cell(line, 'registration') };
      const unit = cell(line, 'unit');
      const sector = cell(line, 'sector');
      if (unit) row.unit = unit;
      if (sector) row.sector = sector;
      return row;
    }),
  };
}
