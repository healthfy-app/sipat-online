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

/** Keeps blank records so the line numbers stay those of the sheet. */
export function parseRecords(content: string, delimiter: string): { records: string[][]; error?: string } {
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
