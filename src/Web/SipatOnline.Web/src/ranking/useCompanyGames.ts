import { useCallback, useState } from 'react';
import { getCompanyGameMetrics, type Place } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { useLoaded } from '@/lib/useLoaded';

const say = (failure: unknown) => getErrorMessage(failure, 'Não foi possível carregar os jogos.');

/** How each game went for the people the page is about. It is read the first time something on the page needs it. */
export function useCompanyGames(place: Place, sectorId: string | null, wanted: boolean) {
  const [asked, ask] = useState(wanted);
  if (wanted && !asked) ask(true);
  return useLoaded(useCallback(() => (asked ? getCompanyGameMetrics(place, sectorId) : Promise.resolve(null)), [asked, place, sectorId]), say);
}
