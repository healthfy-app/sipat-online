import type { ImportResult, ImportRow } from '@/api';
import { IMPORT_SAVE_CHUNK } from './importSheet';

export const emptyForm = { name: '', registrationNumber: '', login: '', email: '', phone: '', unit: '', sector: '', password: '' };
export type Mode = 'single' | 'sheet';
/** "Definir depois": who is added has no unit because it was said, never because nobody was asked. */
export const later = 'later';
/**
 * `rows` are the lines sent to the server; `result.rejected` also lists the lines refused here (a required cell empty).
 * `unplaced`: how many people the sheet leaves without a unit, before anything is chosen for them.
 */
export type Preview = { rows: ImportRow[]; columns: (keyof ImportRow)[]; refused: ImportResult['rejected']; result: ImportResult; unplaced: number };

export const columnLabels: Partial<Record<keyof ImportRow, string>> = {
  login: 'Login', password: 'Senha', name: 'Nome completo', registrationNumber: 'Matrícula', email: 'E-mail', phone: 'Telefone',
  unit: 'Unidade empresarial', sector: 'Setor',
};

export const chunksOf = (rows: ImportRow[]) =>
  Array.from({ length: Math.ceil(rows.length / IMPORT_SAVE_CHUNK) }, (_, index) => rows.slice(index * IMPORT_SAVE_CHUNK, (index + 1) * IMPORT_SAVE_CHUNK));

export const stopMessage = (row: number) =>
  `A carga parou na linha ${row}. As pessoas já gravadas estão no arquivo de acessos. Tente de novo para gravar o restante.`;

export const sum = (total: ImportResult | null, part: ImportResult): ImportResult => total === null ? part : {
  created: total.created + part.created, updated: total.updated + part.updated, unchanged: total.unchanged + part.unchanged,
  rejected: [...total.rejected, ...part.rejected], credentials: [...total.credentials, ...part.credentials],
  newUnits: [...(total.newUnits ?? []), ...(part.newUnits ?? [])], newSectors: [...(total.newSectors ?? []), ...(part.newSectors ?? [])],
  passwordsChanged: (total.passwordsChanged ?? 0) + (part.passwordsChanged ?? 0),
};
