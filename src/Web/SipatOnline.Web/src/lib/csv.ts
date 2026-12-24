/** A text that a spreadsheet would read as a formula gets an apostrophe in front, so it stays text. */
export const asText = (value: string): string => (/^[=+\-@\t\r]/.test(value) ? `'${value}` : value);

type Cell = string | number | null | undefined;

const cell = (value: Cell) => `"${asText(String(value ?? '')).replaceAll('"', '""')}"`;

/** Lines as the company's Excel opens them: `;` between the cells and the mark that makes it read the accents. */
export const csv = (rows: Cell[][]): string => `\uFEFF${rows.map(row => row.map(cell).join(';')).join('\r\n')}`;
