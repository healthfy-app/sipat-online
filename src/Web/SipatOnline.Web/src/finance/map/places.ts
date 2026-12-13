import type { PlatformCompanyOverview, UnitPlace } from '@/api';
import type { CitySpot } from './BrazilMap';
import { place, type City } from './cities';

/** A client in a city: one of its units, or the company itself while none of its units says where it is. */
export interface ClientPlace { company: PlatformCompanyOverview; unit: UnitPlace | null; city: City }

/** Where the clients are: a company with units placed shows in each of them; one without shows in its own city. */
export function placesOf(companies: PlatformCompanyOverview[], units: UnitPlace[], byCode: Map<number, City>): ClientPlace[] {
  return companies.flatMap((company): ClientPlace[] => {
    const placed = units.flatMap(unit => {
      const city = unit.companyId === company.id && unit.cityCode ? byCode.get(unit.cityCode) : undefined;
      return city ? [{ company, unit, city }] : [];
    });
    if (placed.length > 0) return placed;
    const city = company.cityCode ? byCode.get(company.cityCode) : undefined;
    return city ? [{ company, unit: null, city }] : [];
  });
}

/** One circle per city, counting each company once however many units it has there. */
export function spotsOf(items: { company: { id: string }; city: City }[]): CitySpot[] {
  const found = new Map<number, { city: City; ids: Set<string> }>();
  for (const { company, city } of items) {
    const spot = found.get(city.code);
    if (spot) spot.ids.add(company.id); else found.set(city.code, { city, ids: new Set([company.id]) });
  }
  return [...found.values()].map(({ city, ids }) => ({ code: city.code, name: city.name, uf: city.uf, ...place(city), count: ids.size }));
}

/** How many companies each state has, a company counted once in each state it works in. */
export function companiesByState(places: ClientPlace[]): Map<string, number> {
  const found = new Map<string, Set<string>>();
  for (const { company, city } of places) found.set(city.uf, (found.get(city.uf) ?? new Set()).add(company.id));
  return new Map([...found].map(([uf, ids]) => [uf, ids.size]));
}
