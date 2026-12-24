import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  listCompanyCertificates,
  type CompanyCertificate, type CompanyRegistry, type LearningParticipantProgress, type ParticipantProfile, type listAllParticipants, type Place,
} from '@/api';
import { companyParticipants, companyParticipation, companyProfiles, companyRegistry, forgetCompanyPeople } from '@/collaborators/companyPeople';
import { getErrorMessage } from '@/lib/errorMessage';

/** Everything the overview reads of the unit chosen at the top: the people and how far they got, where each one is and their certificates. */
export function useCompanyOverview(place: Place) {
  const [loaded, setLoaded] = useState<{ participants: Awaited<ReturnType<typeof listAllParticipants>>; participation: LearningParticipantProgress[] } | null>(null);
  // asked again when people are placed from here
  const [placed, setPlaced] = useState(0);
  const [profiles, setProfiles] = useState<ReadonlyMap<string, ParticipantProfile> | null>(null);
  useEffect(() => {
    let current = true;
    companyProfiles(place).then(
      list => { if (current) setProfiles(Array.isArray(list) ? new Map(list.map(item => [item.id, item])) : null); },
      () => { if (current) setProfiles(null); });
    return () => { current = false; };
  }, [place, placed]);
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  useEffect(() => { companyRegistry().then(loaded => setRegistry(Array.isArray(loaded?.units) ? loaded : null), () => setRegistry(null)); }, []);
  // each person's certificates, for the column of the table: of the training chosen, or all of them; without them (the
  // call failed), the table goes on without the column
  const [certificates, setCertificates] = useState<CompanyCertificate[] | null>(null);
  useEffect(() => {
    let current = true;
    Promise.resolve().then(() => (place ? listCompanyCertificates(place) : listCompanyCertificates())).then(
      list => { if (current) setCertificates(Array.isArray(list) ? list : null); },
      () => { if (current) setCertificates(null); });
    return () => { current = false; };
  }, [place]);
  // unit and sector of each person by name, for the spreadsheet
  const placement = useMemo(() => {
    if (!profiles || !registry || registry.units.length + registry.sectors.length === 0) return undefined;
    const name = (items: { id: string; name: string }[], id: string | null) => items.find(item => item.id === id)?.name ?? '—';
    return new Map([...profiles].map(([id, profile]) => [id, { unit: name(registry.units, profile.unitId), sector: name(registry.sectors, profile.sectorId) }]));
  }, [profiles, registry]);
  // who coordinates each unit, for the column of the board of units; only the administration has them
  const coordinators = useMemo(() => {
    const byUnitId = new Map<string, string[]>();
    for (const person of registry?.coordinators ?? []) byUnitId.set(person.unitId, [...(byUnitId.get(person.unitId) ?? []), person.name]);
    return byUnitId;
  }, [registry]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');

  const lastLoad = useRef(0);
  const loadOverview = useCallback(async () => {
    setIsLoading(true);
    setError('');
    const asked = ++lastLoad.current;
    try {
      // with a unit chosen at the top, the server sends its people only
      const [participants, participation] = await Promise.all([companyParticipants(place), companyParticipation(place)]);
      if (asked !== lastLoad.current) return;
      setLoaded({ participants, participation });
    } catch (loadError) {
      if (asked !== lastLoad.current) return;
      setError(getErrorMessage(loadError, 'Não foi possível carregar o painel.'));
    } finally {
      // the answer for a unit that is no longer the one chosen changes nothing on screen
      if (asked === lastLoad.current) setIsLoading(false);
    }
  }, [place]);

  useEffect(() => { void loadOverview(); }, [loadOverview]);

  // asked for again by hand, or after a change: what was read before does not count
  const refresh = () => { forgetCompanyPeople(); return loadOverview(); };
  /** People were given a unit from here: where each one is is read again. */
  const placedPeople = () => { setPlaced(value => value + 1); return refresh(); };

  return { loaded, profiles, registry, certificates, placement, coordinators, isLoading, error, setError, refresh, placedPeople };
}
