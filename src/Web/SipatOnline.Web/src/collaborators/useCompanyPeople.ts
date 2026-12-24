import { useCallback, useEffect, useState } from 'react';
import type { CompanyRegistry, LearningParticipantProgress, ParticipantAccount, ParticipantProfile } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { latestOnly } from '@/lib/latestOnly';
import { companyParticipants, companyParticipation, companyProfiles, companyRegistry, forgetCompanyPeople } from './companyPeople';

/**
 * The people of the list (of one unit, when `place` names it), how far each one got, and where each one is. What goes
 * wrong reading is said in `error`, which what is done on the page writes in too.
 */
export function useCompanyPeople(place: string | null) {
  const [people, setPeople] = useState<ParticipantAccount[] | null>(null);
  const [rows, setRows] = useState<LearningParticipantProgress[]>([]);
  const [error, setError] = useState('');
  const [profiles, setProfiles] = useState<Map<string, ParticipantProfile> | null>(null);
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);

  const [loads] = useState(latestOnly);
  const load = useCallback(async () => {
    setError('');
    // unit and sector are extra: if they fail the list stays usable, just without those columns
    // with a unit chosen at the top, the server sends its people only
    // switching unit quickly: only the last answer asked for is shown
    const current = loads.ask();
    const extras = Promise.allSettled([companyProfiles(place), companyRegistry()]);
    try {
      const [accounts, participation] = await Promise.all([companyParticipants(place), companyParticipation(place)]);
      if (!current()) return;
      setPeople(accounts); setRows(participation);
    } catch (failure) {
      if (!current()) return;
      setError(getErrorMessage(failure));
      setPeople(current => current ?? []);
    }
    const [profileResult, registryResult] = await extras;
    if (!current()) return;
    setProfiles(profileResult.status === 'fulfilled' ? new Map(profileResult.value.map(profile => [profile.id, profile])) : null);
    setRegistry(registryResult.status === 'fulfilled' ? registryResult.value : null);
    const failure = profileResult.status === 'rejected' ? profileResult.reason : registryResult.status === 'rejected' ? registryResult.reason : null;
    if (failure) setError(current => current || getErrorMessage(failure));
  }, [loads, place]);
  useEffect(() => { void load(); }, [load]);
  // after a change made here, what was read before it does not count
  const reload = () => { forgetCompanyPeople(); return load(); };

  return { people, rows, profiles, registry, setRegistry, error, setError, reload };
}
