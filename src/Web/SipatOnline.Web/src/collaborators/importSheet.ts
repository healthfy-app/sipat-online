import type { ImportRow } from '@/api';
import { limits } from '@/lib/limits';
import { decodeCsv, detectDelimiter, parseRecords } from './csvRecords';
import { readExcelRecords } from './excelRecords';
import { readBuffer } from './fileBuffer';
import { SheetError } from './sheetError';

export const MAX_IMPORT_ROWS = limits.importRows;
export const MAX_IMPORT_BYTES = 5 * 1024 * 1024;
/** Lines per save call: each call is one transaction on the server and must fit its request timeout (100 s). */
export const IMPORT_SAVE_CHUNK = 100;

/** `columns` are the fields the header was recognized as, in the order of the sheet, so a column left out shows. */
export type SheetReadResult = { rows: ImportRow[]; columns: (keyof ImportRow)[]; fatalError?: string };
type Field = Exclude<keyof ImportRow, 'row'>;

const synonyms: Record<Field, string[]> = {
  name: ['nome', 'nome completo', 'colaborador', 'funcionario'],
  login: ['login', 'usuario'],
  password: ['senha', 'senha inicial'],
  registrationNumber: ['matricula', 'registro', 're', 'chapa'],
  email: ['email', 'e-mail', 'e mail'],
  phone: ['telefone', 'celular', 'whatsapp', 'fone'],
  unit: ['unidade', 'unidade empresarial', 'filial', 'planta', 'unidade organizacional'],
  sector: ['setor', 'departamento', 'area'],
};

/** The columns every sheet must have, and every line must fill. */
export const REQUIRED_COLUMNS: readonly Field[] = ['login', 'password', 'name'];
const requiredLabels: Record<string, string> = { login: 'Login', password: 'Senha', name: 'Nome completo' };

/** Ignores accents, case and the "*" that marks an optional column in the model ("*e-mail"). */
const normalize = (value: string) =>
  value.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/\*/g, '').toLocaleLowerCase('pt-BR').replace(/\s+/g, ' ').trim();

/** Maps a spreadsheet header to the field it fills, ignoring accents and case. */
export function mapHeader(header: string): keyof ImportRow | null {
  const key = normalize(header);
  for (const [field, names] of Object.entries(synonyms)) if (names.includes(key)) return field as keyof ImportRow;
  return null;
}

const unknownColumns = 'Não reconhecemos as colunas. Use o modelo.';

/** "Login, Senha e Nome completo" from the fields the header lacks. */
function missingColumnsMessage(missing: Field[]): string {
  const names = missing.map(field => requiredLabels[field]);
  const list = names.length === 1 ? names[0] : `${names.slice(0, -1).join(', ')} e ${names[names.length - 1]}`;
  return `A planilha precisa ${names.length === 1 ? 'da coluna' : 'das colunas'} ${list}. Use o modelo: Login, Senha e Nome completo são obrigatórios.`;
}

/** The required fields a line left empty, in words, or null when the line has all of them. */
export function missingInRow(row: ImportRow): string | null {
  const missing = REQUIRED_COLUMNS.filter(field => !row[field]?.toString().trim()).map(field => requiredLabels[field].toLocaleLowerCase('pt-BR'));
  if (missing.length === 0) return null;
  const list = missing.length === 1 ? missing[0] : `${missing.slice(0, -1).join(', ')} e ${missing[missing.length - 1]}`;
  return `Falta ${list}.`;
}

/** Reads a .csv or .xlsx file; `row` is the line in the sheet (header = 1). Blank lines are skipped. */
export async function readSheet(file: File): Promise<SheetReadResult> {
  let records: string[][];
  try {
    records = await readRecords(file);
  } catch (error) {
    return failed(error instanceof SheetError ? error.message : 'Não foi possível ler o arquivo. Use o modelo (.xlsx) ou um CSV.');
  }
  return mapRecords(records);
}

/** The cells of a .csv or .xlsx file, line by line, whatever its columns are. */
export async function readRecords(file: File): Promise<string[][]> {
  if (/\.xlsx$/i.test(file.name)) return readExcelRecords(file);
  const text = decodeCsv(await readBuffer(file));
  const parsed = parseRecords(text, detectDelimiter(text));
  if (parsed.error) throw new SheetError(parsed.error);
  return parsed.records;
}

const failed = (fatalError: string): SheetReadResult => ({ rows: [], columns: [], fatalError });

function mapRecords(records: string[][]): SheetReadResult {
  const header = records[0];
  if (!header || !header.some(cell => cell.trim())) return failed(unknownColumns);
  const columns = new Map<Field, number>();
  header.forEach((cell, index) => {
    const field = mapHeader(cell) as Field | null;
    if (field && !columns.has(field)) columns.set(field, index);
  });
  if (columns.size === 0) return failed(unknownColumns);
  const missing = REQUIRED_COLUMNS.filter(field => !columns.has(field));
  if (missing.length > 0) return failed(missingColumnsMessage(missing));

  const rows: ImportRow[] = [];
  records.forEach((record, index) => {
    if (index === 0 || record.every(cell => !cell.trim())) return;
    const row: ImportRow = { row: index + 1 };
    columns.forEach((column, field) => {
      // a password is kept exactly as typed: spaces may be part of it
      const value = field === 'password' ? (record[column] ?? '') : (record[column] ?? '').trim();
      if (value.trim()) row[field] = value;
    });
    rows.push(row);
  });
  if (rows.length > MAX_IMPORT_ROWS) return failed(`O limite é ${MAX_IMPORT_ROWS} linhas por carga.`);
  if (rows.length === 0) return failed('A planilha não tem linhas de dados.');
  // Map keeps the order of insertion, which is the order of the header
  return { rows, columns: [...columns.keys()] };
}
