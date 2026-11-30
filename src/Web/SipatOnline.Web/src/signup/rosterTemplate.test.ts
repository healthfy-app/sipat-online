import ExcelJS from 'exceljs';
import { expect, it } from 'vitest';
import { readRecords } from '@/collaborators/importSheet';
import { rosterTemplate } from './rosterTemplate';
import { readRoster } from './rosterText';

it('the sheet to fill in is read back by the screen, with the units to pick from', async () => {
  const rules = { requireRegistration: false, requireEmail: false, requirePhone: false, requireUnit: false, requireSector: false };
  const item = (id: string, name: string) => ({ id, name, isActive: true, peopleCount: 0 });
  const made = await rosterTemplate({ units: [item('u', 'Matriz')], sectors: [item('s', 'Produção')], unitSectors: [{ unitId: 'u', sectorId: 's', peopleCount: 0 }], rules });
  const book = new ExcelJS.Workbook();
  await book.xlsx.load(made);
  expect(book.worksheets[0].getCell('C2').dataValidation.formulae).toEqual(["'Unidades e setores'!$A$2:$A$2"]);
  book.worksheets[0].getRow(2).values = ['00123', 'Maria das Graças de Souza', 'Matriz', 'Produção'];
  const bytes = await book.xlsx.writeBuffer();
  const file = new File([new Uint8Array(bytes as ArrayBuffer)], 'lista.xlsx');
  expect(readRoster(await readRecords(file)).rows).toEqual([{ row: 2, name: 'Maria das Graças de Souza', registration: '00123', unit: 'Matriz', sector: 'Produção' }]);
}, 60_000);
