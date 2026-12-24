import type { CompanyRegistry } from '@/api';
import { saveFile, XLSX_TYPE } from '@/lib/saveFile';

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
