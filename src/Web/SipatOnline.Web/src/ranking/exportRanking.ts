import { getCompanyRanking, type CompanyRanking, type Place, type RankingPeriod } from '@/api';
import { brasiliaToday } from '@/access/dates';
import { csv } from '@/lib/csv';
import { saveFile } from '@/lib/saveFile';

/** Every person in order, as a CSV the company's Excel opens. Returns how many people went in it. */
export async function exportRanking(filters: { place: Place; sectorId: string | null; period: RankingPeriod }) {
  // every person in order, a page at a time
  const people: CompanyRanking['people'] = [];
  for (let skip = 0, total = 1; skip < total; skip += 200) {
    const part = await getCompanyRanking({ ...filters, skip, take: 200 });
    people.push(...part.people); total = part.found;
  }
  saveFile(new Blob([csv([['Posição', 'Colaborador', 'Unidade', 'Setor', 'Jogos', 'Estrelas', 'Pontos'],
    ...people.map(person => [person.position, person.name, person.unit, person.sector, person.games, person.stars, person.points])])],
  { type: 'text/csv;charset=utf-8' }), `ranking-dos-jogos-${brasiliaToday()}.csv`);
  return people.length;
}
