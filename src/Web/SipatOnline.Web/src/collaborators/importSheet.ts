import { saveFile, XLSX_TYPE } from '@/lib/saveFile';
import type { CompanyRegistry, ImportRow } from '@/api';

export const MAX_IMPORT_ROWS = 2000;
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

/** What is wrong inside a file that could be opened, in words for who sent it. */
class SheetError extends Error {}

/** The cells of a .csv or .xlsx file, line by line, whatever its columns are. */
export async function readRecords(file: File): Promise<string[][]> {
  if (/\.xlsx$/i.test(file.name)) return readExcelRecords(file);
  const text = decodeCsv(await readBuffer(file));
  const parsed = parseRecords(text, detectDelimiter(text));
  if (parsed.error) throw new SheetError(parsed.error);
  return parsed.records;
}

const failed = (fatalError: string): SheetReadResult => ({ rows: [], columns: [], fatalError });

/**
 * A CSV is UTF-8 when it decodes as UTF-8; otherwise it is what Excel pt-BR saves by default, Windows-1252. Reading
 * that as UTF-8 would turn "Matrícula" and "João" into unreadable characters, losing the column and the names.
 */
export function decodeCsv(buffer: ArrayBuffer): string {
  let text: string;
  try {
    text = new TextDecoder('utf-8', { fatal: true }).decode(buffer);
  } catch {
    text = new TextDecoder('windows-1252').decode(buffer);
  }
  return text.charCodeAt(0) === 0xfeff ? text.slice(1) : text;
}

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

async function readExcelRecords(file: File): Promise<string[][]> {
  const ExcelJS = (await import('exceljs')).default;
  const workbook = new ExcelJS.Workbook();
  await workbook.xlsx.load(await readBuffer(file));
  const sheet = workbook.worksheets[0];
  if (!sheet) return [];
  const width = sheet.columnCount;
  const records: string[][] = [];
  for (let r = 1; r <= sheet.rowCount; r++) {
    const row = sheet.getRow(r);
    records.push(Array.from({ length: width }, (_, c) => {
      const cell = row.getCell(c + 1);
      return cellText(cell.value, cell.numFmt);
    }));
  }
  return records;
}

/** `format` is the cell's number format: a CPF kept as a number shows its leading zeros only through it. */
function cellText(value: unknown, format?: string): string {
  if (value === null || value === undefined) return '';
  if (typeof value === 'string') return value;
  if (typeof value === 'number') {
    if (!Number.isInteger(value)) return String(value);
    return (format ? zeroMask(value, format) : null) ?? value.toFixed(0);
  }
  if (typeof value === 'boolean') return value ? 'true' : 'false';
  if (value instanceof Date) {
    const pad = (n: number) => String(n).padStart(2, '0');
    return `${pad(value.getUTCDate())}/${pad(value.getUTCMonth() + 1)}/${value.getUTCFullYear()}`;
  }
  const object = value as { result?: unknown; richText?: { text: string }[]; text?: unknown };
  if ('result' in object) return cellText(object.result, format);
  if (Array.isArray(object.richText)) return object.richText.map(part => part.text).join('');
  if (object.text !== undefined) return cellText(object.text);
  return '';
}

/**
 * A whole number as Excel shows it under a format made of zeros, such as "00000000000" or "000\.000\.000-00"
 * (a CPF typed as a number keeps its leading zeros only in the format). Null for any other format.
 */
export function zeroMask(value: number, format: string): string | null {
  const section = format.split(';')[0];
  const parts: ({ digit: true } | { text: string })[] = [];
  for (let i = 0; i < section.length; i++) {
    const character = section[i];
    if (character === '0') parts.push({ digit: true });
    else if (character === '\\' && i + 1 < section.length) parts.push({ text: section[++i] });
    else if (character === '"') {
      const end = section.indexOf('"', i + 1);
      if (end < 0) return null;
      parts.push({ text: section.slice(i + 1, end) });
      i = end;
    } else if ('-/ ()'.includes(character)) parts.push({ text: character });
    else return null;
  }
  const places = parts.filter(part => 'digit' in part).length;
  if (places < 2 || value < 0) return null;
  const digits = value.toFixed(0).padStart(places, '0');
  let next = digits.length - places;
  let text = '';
  let first = true;
  for (const part of parts) {
    if (!('digit' in part)) {
      text += part.text;
      continue;
    }
    // digits beyond the format go in front, as Excel does
    text += first ? digits.slice(0, next + 1) : digits[next];
    next++;
    first = false;
  }
  return text;
}

function readBuffer(file: File): Promise<ArrayBuffer> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onerror = () => reject(reader.error ?? new Error('read'));
    reader.onload = () => (reader.result instanceof ArrayBuffer ? resolve(reader.result) : reject(new Error('read')));
    reader.readAsArrayBuffer(file);
  });
}

/**
 * Downloads the sample sheet: the people tab plus the lists of active units and sectors. Login, Senha and Nome completo
 * are required; a "*" marks the optional columns.
 */
export async function downloadTemplate(registry: CompanyRegistry): Promise<void> {
  const ExcelJS = (await import('exceljs')).default;
  const workbook = new ExcelJS.Workbook();
  const units = registry.units.filter(unit => unit.isActive).map(unit => unit.name);
  const sectors = registry.sectors.filter(sector => sector.isActive).map(sector => sector.name);

  const people = workbook.addWorksheet('Participantes');
  people.addRow(['Login', 'Senha', 'Nome completo', '*e-mail', '*matrícula', '*setor', '*unidade empresarial']);
  // an example left in the sheet is obvious in the preview: it would create "Exemplo (Apague Esta Linha)"
  people.addRow(['exemplo', 'Troque@2026', 'Exemplo (apague esta linha)', 'exemplo@empresa.com.br', '123456', sectors[0] ?? '', units[0] ?? '']);
  people.getRow(1).font = { bold: true };
  people.columns.forEach(column => { column.width = 22; });
  // Excel would turn a login or a password made only of digits into a number ("0123" into 123): the columns are text
  [1, 2, 5].forEach(index => { people.getColumn(index).numFmt = '@'; });

  const lists = workbook.addWorksheet('Listas válidas');
  lists.addRow(['Unidades', 'Setores']);
  for (let i = 0; i < Math.max(units.length, sectors.length); i++) lists.addRow([units[i] ?? '', sectors[i] ?? '']);
  lists.getRow(1).font = { bold: true };
  lists.columns.forEach(column => { column.width = 28; });

  const buffer = await workbook.xlsx.writeBuffer();
  saveFile(new Blob([buffer], { type: XLSX_TYPE }), 'modelo-carga-participantes.xlsx');
}

function detectDelimiter(content: string): string {
  let commas = 0;
  let semicolons = 0;
  let inQuotes = false;

  for (let index = 0; index < content.length; index++) {
    const character = content[index];
    if (character === '"') {
      if (inQuotes && content[index + 1] === '"') {
        index++;
      } else {
        inQuotes = !inQuotes;
      }
    } else if (!inQuotes && (character === '\r' || character === '\n')) {
      break;
    } else if (!inQuotes && character === ',') {
      commas++;
    } else if (!inQuotes && character === ';') {
      semicolons++;
    }
  }

  return semicolons > commas ? ';' : ',';
}

/** Keeps blank records so the line numbers stay those of the sheet. */
function parseRecords(content: string, delimiter: string): { records: string[][]; error?: string } {
  const records: string[][] = [];
  let record: string[] = [];
  let cell = '';
  let inQuotes = false;
  let afterQuote = false;

  const finishCell = () => {
    record.push(cell);
    cell = '';
    afterQuote = false;
  };
  const finishRecord = () => {
    finishCell();
    records.push(record);
    record = [];
  };

  for (let index = 0; index < content.length; index++) {
    const character = content[index];

    if (inQuotes) {
      if (character === '"') {
        if (content[index + 1] === '"') {
          cell += '"';
          index++;
        } else {
          inQuotes = false;
          afterQuote = true;
        }
      } else {
        cell += character;
      }
      continue;
    }

    if (afterQuote) {
      if (character === delimiter) {
        finishCell();
      } else if (character === '\r' || character === '\n') {
        finishRecord();
        if (character === '\r' && content[index + 1] === '\n') index++;
      } else if (character !== ' ' && character !== '\t') {
        return { records: [], error: 'O CSV contém aspas ou caracteres inválidos após um campo entre aspas.' };
      }
      continue;
    }

    if (character === '"' && cell.trim() === '') {
      cell = '';
      inQuotes = true;
    } else if (character === '"') {
      return { records: [], error: 'O CSV contém aspas em posição inválida.' };
    } else if (character === delimiter) {
      finishCell();
    } else if (character === '\r' || character === '\n') {
      finishRecord();
      if (character === '\r' && content[index + 1] === '\n') index++;
    } else {
      cell += character;
    }
  }

  if (inQuotes) {
    return { records: [], error: 'O CSV termina com aspas sem fechamento.' };
  }
  if (cell.length > 0 || record.length > 0 || afterQuote) {
    finishRecord();
  }

  return { records };
}
