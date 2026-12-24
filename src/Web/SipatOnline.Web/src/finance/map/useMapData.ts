import { useEffect, useState } from 'react';
import { countMarketCompanies, getFinanceReport, getPlatformDashboard, listLastLetters, listUnitPlaces, type FinanceReport, type LastLetter, type MarketFilter, type PlaceDraft, type PlatformCompanyOverview, type UnitPlace } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { loadCities, loadCityMarket, type City } from './cities';

/** Everything the map reads, and what changes in it from the screen. The market by city is read only when `atMarket`. */
export function useMapData(atMarket: boolean) {
  const [companies, setCompanies] = useState<PlatformCompanyOverview[] | null>(null);
  const [units, setUnits] = useState<UnitPlace[]>([]);
  const [cities, setCities] = useState<City[] | null>(null);
  // how many each city has, not who: the companies are thousands, and the list reads them a page at a time
  const [prospects, setProspects] = useState<Map<number, number>>(new Map());
  const [filter, setFilter] = useState<MarketFilter>({});
  const [version, setVersion] = useState(0);
  const [letters, setLetters] = useState<Map<string, LastLetter>>(new Map());
  const [chatAddress, setChatAddress] = useState('');
  const [finance, setFinance] = useState<FinanceReport | null>(null);
  const [cityMarket, setCityMarket] = useState<Map<number, { small: number; medium: number }> | null>(null);
  const [error, setError] = useState('');
  const [turn, setTurn] = useState(0);

  useEffect(() => {
    let current = true;
    Promise.all([getPlatformDashboard(), loadCities(), listUnitPlaces(), listLastLetters()]).then(
      ([loaded, list, places, book]) => {
        if (!current) return;
        setCompanies(loaded); setUnits(places); setCities(list); setError('');
        setChatAddress(book.chatAddress); setLetters(new Map(book.last.map(letter => [letter.companyId, letter])));
      },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [turn]);

  // the circles follow the filters; the ones of before stay until the new ones come
  useEffect(() => {
    let current = true;
    countMarketCompanies(filter).then(
      found => { if (current) setProspects(new Map(found.map(item => [item.cityCode, item.count]))); },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [filter, version, turn]);

  // the year's sales go in the box of a client's city; without them the map works the same
  useEffect(() => {
    let current = true;
    getFinanceReport().then(report => { if (current) setFinance(report); }, () => undefined);
    return () => { current = false; };
  }, []);

  // the market by city is a file of its own, read the first time the market is looked at
  useEffect(() => {
    if (!atMarket || cityMarket) return;
    let current = true;
    loadCityMarket().then(found => { if (current) setCityMarket(found); }, () => undefined);
    return () => { current = false; };
  }, [atMarket, cityMarket]);

  const retry = () => { setError(''); setTurn(value => value + 1); };
  const countCity = (code: number, by: number) => setProspects(now => new Map(now).set(code, Math.max(0, (now.get(code) ?? 0) + by)));
  /** A company was written down for the market: the filters come off, so it shows, and the list is read again. */
  const marketAdded = () => { setFilter({}); setVersion(value => value + 1); };
  const letterSent = (letter: LastLetter) => setLetters(now => new Map(now).set(letter.companyId, letter));
  const placeSaved = (company: PlatformCompanyOverview, unit: UnitPlace | null, spot: PlaceDraft) => {
    if (unit) setUnits(list => list.map(item => (item.id === unit.id ? { ...item, ...spot } : item)));
    else setCompanies(list => (list ?? []).map(item => (item.id === company.id ? { ...item, ...spot } : item)));
  };

  return { companies, units, cities, prospects, filter, setFilter, version, letters, chatAddress, finance, cityMarket, error, retry, countCity, marketAdded, letterSent, placeSaved };
}
