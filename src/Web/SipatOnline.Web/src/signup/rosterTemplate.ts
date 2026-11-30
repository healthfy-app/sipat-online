import type { CompanyRegistry } from '@/api';
import { sectorsOfUnit } from '@/collaborators/unitSectors';
import { saveFile } from '@/lib/saveFile';

const LINES = 2000;

/**
 * The sheet of the HR list to fill in: its columns as the screen reads them, the login kept as text (a leading zero is
 * part of it), and the company's units and sectors to pick from. Its example is on another sheet, so it is never sent.
 */
export async function rosterTemplate(registry: CompanyRegistry): Promise<ArrayBuffer> {
  const ExcelJS = (await import('exceljs')).default;
  const book = new ExcelJS.Workbook();
  const units = registry.units.filter(unit => unit.isActive);
  const sectors = [...new Set(units.flatMap(unit => sectorsOfUnit(registry, unit.id).map(sector => sector.name)))];
  const head = ['Login', 'Nome completo', ...(units.length > 0 ? ['Unidade', 'Setor'] : [])];

  const list = book.addWorksheet('Lista do RH', { views: [{ state: 'frozen', ySplit: 1 }] });
  list.columns = head.map((header, index) => ({ header, width: [18, 42, 28, 28][index], style: index === 0 ? { numFmt: '@' } : {} }));
  list.getRow(1).eachCell(cell => {
    cell.font = { bold: true, color: { argb: 'FFFFFFFF' } };
    cell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF14694B' } };
  });

  const help = book.addWorksheet('Como preencher');
  help.columns = [{ width: 28 }, { width: 70 }];
  help.addRow(['Login', 'Obrigatório. A matrícula da pessoa, como ela vai digitar no cadastro.']);
  help.addRow(['Nome completo', 'Obrigatório. Nome e sobrenome; é o nome que sai no certificado.']);
  if (units.length > 0) help.addRow(['Unidade e Setor', 'Opcionais. Escolha na lista da própria célula.']);
  help.addRow(['Exemplo', '12345 e Maria das Graças de Souza']);

  if (units.length > 0) {
    const options = book.addWorksheet('Unidades e setores');
    options.columns = [{ header: 'Unidades', width: 32 }, { header: 'Setores', width: 32 }];
    for (let index = 0; index < Math.max(units.length, sectors.length); index++) options.addRow([units[index]?.name ?? '', sectors[index] ?? '']);
    for (let line = 2; line <= LINES; line++) {
      list.getCell(line, 3).dataValidation = { type: 'list', allowBlank: true, formulae: [`'Unidades e setores'!$A$2:$A$${units.length + 1}`] };
      if (sectors.length > 0) list.getCell(line, 4).dataValidation = { type: 'list', allowBlank: true, formulae: [`'Unidades e setores'!$B$2:$B$${sectors.length + 1}`] };
    }
  }
  return await book.xlsx.writeBuffer() as ArrayBuffer;
}

export async function downloadRosterTemplate(registry: CompanyRegistry): Promise<void> {
  saveFile(new Blob([await rosterTemplate(registry)], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }), 'modelo-lista-do-rh.xlsx');
}
