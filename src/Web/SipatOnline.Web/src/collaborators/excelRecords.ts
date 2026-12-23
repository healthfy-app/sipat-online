import { readBuffer } from './fileBuffer';

export async function readExcelRecords(file: File): Promise<string[][]> {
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
