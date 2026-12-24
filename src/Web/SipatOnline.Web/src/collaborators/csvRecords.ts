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

export function detectDelimiter(content: string): string {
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

/** The CSV being read: what is done, the line and the cell in hand, and where the reader is about the quotes. */
interface Reading { records: string[][]; record: string[]; cell: string; place: 'open' | 'quoted' | 'closed' }

/** Takes one character: how many of the next ones went with it, or what is wrong with the file. */
type Take = (reading: Reading, character: string, next: string | undefined, delimiter: string) => number | string;

function endCell(reading: Reading): void {
  reading.record.push(reading.cell);
  reading.cell = '';
  reading.place = 'open';
}

function endRecord(reading: Reading): void {
  endCell(reading);
  reading.records.push(reading.record);
  reading.record = [];
}

const isBreak = (character: string) => character === '\r' || character === '\n';

/** "\r\n" ends one line, not two. */
function endLine(reading: Reading, character: string, next: string | undefined): number {
  endRecord(reading);
  return character === '\r' && next === '\n' ? 1 : 0;
}

/** Between quotes everything is of the cell; two quotes are one. */
const takeQuoted: Take = (reading, character, next) => {
  if (character !== '"') reading.cell += character;
  else if (next === '"') { reading.cell += '"'; return 1; }
  else reading.place = 'closed';
  return 0;
};

/** After the closing quote only the end of the cell is left. */
const takeClosed: Take = (reading, character, next, delimiter) => {
  if (character === delimiter) endCell(reading);
  else if (isBreak(character)) return endLine(reading, character, next);
  else if (character !== ' ' && character !== '\t') return 'O CSV contém aspas ou caracteres inválidos após um campo entre aspas.';
  return 0;
};

const takeOpen: Take = (reading, character, next, delimiter) => {
  if (character === '"') {
    if (reading.cell.trim() !== '') return 'O CSV contém aspas em posição inválida.';
    reading.cell = '';
    reading.place = 'quoted';
  } else if (character === delimiter) endCell(reading);
  else if (isBreak(character)) return endLine(reading, character, next);
  else reading.cell += character;
  return 0;
};

const takers: Record<Reading['place'], Take> = { open: takeOpen, quoted: takeQuoted, closed: takeClosed };

/** Keeps blank records so the line numbers stay those of the sheet. */
export function parseRecords(content: string, delimiter: string): { records: string[][]; error?: string } {
  const reading: Reading = { records: [], record: [], cell: '', place: 'open' };

  for (let index = 0; index < content.length; index++) {
    const taken = takers[reading.place](reading, content[index], content[index + 1], delimiter);
    if (typeof taken === 'string') return { records: [], error: taken };
    index += taken;
  }

  if (reading.place === 'quoted') {
    return { records: [], error: 'O CSV termina com aspas sem fechamento.' };
  }
  if (reading.cell.length > 0 || reading.record.length > 0 || reading.place === 'closed') {
    endRecord(reading);
  }

  return { records: reading.records };
}
