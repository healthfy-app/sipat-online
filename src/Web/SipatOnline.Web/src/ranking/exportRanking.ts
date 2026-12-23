import { getCompanyRanking, type CompanyRanking, type Place, type RankingPeriod } from '@/api';
import { brasiliaToday } from '@/access/dates';

/** Every person in order, as a CSV the company's Excel opens. Returns how many people went in it. */
export async function exportRanking(filters: { place: Place; sectorId: string | null; period: RankingPeriod }) {
  // every person in order, a page at a time
  const people: CompanyRanking['people'] = [];
  for (let skip = 0, total = 1; skip < total; skip += 200) {
    const part = await getCompanyRanking({ ...filters, skip, take: 200 });
    people.push(...part.people); total = part.found;
  }
  const cell = (value: string | number | null) => `"${String(value ?? '').replaceAll('"', '""')}"`;
  const lines = [['Posição', 'Colaborador', 'Unidade', 'Setor', 'Jogos', 'Estrelas', 'Pontos'].map(cell).join(';'),
    ...people.map(person => [person.position, person.name, person.unit, person.sector, person.games, person.stars, person.points].map(cell).join(';'))];
  const link = document.createElement('a');
  // the mark at the start makes Excel read the accents
  link.href = URL.createObjectURL(new Blob([`﻿${lines.join('\r\n')}`], { type: 'text/csv;charset=utf-8' }));
  link.download = `ranking-dos-jogos-${brasiliaToday()}.csv`;
  link.click();
  URL.revokeObjectURL(link.href);
  return people.length;
}
