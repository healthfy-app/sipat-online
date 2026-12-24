import { useMemo } from 'react';
import type { CitySpot } from './BrazilMap';
import { place } from './cities';
import { companiesByState, placesOf, spotsOf } from './places';
import type { useMapData } from './useMapData';

/** What goes on the map: the clients in their cities and, of the market, the circles and the colour by city. */
export function useMapPlaces({ companies, units, cities, prospects, cityMarket }: ReturnType<typeof useMapData>, demos: boolean) {
  const byCode = useMemo(() => new Map((cities ?? []).map(city => [city.code, city])), [cities]);
  const counted = useMemo(() => (companies ?? []).filter(company => demos || !company.isDemo), [companies, demos]);
  const placed = useMemo(() => placesOf(counted, units, byCode), [counted, units, byCode]);
  const missing = useMemo(() => { const there = new Set(placed.map(item => item.company.id)); return counted.filter(company => !there.has(company.id))
    .sort((a, b) => Number(b.isActive) - Number(a.isActive) || a.name.localeCompare(b.name, 'pt-BR')); }, [counted, placed]);
  const spots = useMemo(() => spotsOf(placed), [placed]);
  const rings = useMemo(() => [...prospects].flatMap(([code, count]): CitySpot[] => {
    const city = byCode.get(code);
    return city && count > 0 ? [{ code, name: city.name, uf: city.uf, ...place(city), count }] : [];
  }).sort((a, b) => b.count - a.count), [prospects, byCode]);
  const discs = useMemo(() => {
    if (!cityMarket) return [];
    const found: CitySpot[] = [];
    for (const [code, size] of cityMarket) {
      const city = byCode.get(code);
      if (city) found.push({ code, name: city.name, uf: city.uf, ...place(city), count: size.small + size.medium });
    }
    return found.sort((a, b) => b.count - a.count);
  }, [cityMarket, byCode]);
  const perState = useMemo(() => companiesByState(placed), [placed]);
  const onMap = counted.length - missing.length;

  return { byCode, placed, missing, spots, rings, discs, perState, onMap };
}
