import { useEffect, useState, type RefObject } from 'react';
import { getLearningActivities, type LearningActivity } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';

/** The activities of a day, read again for another day or on demand; what was opened in the last one is forgotten. */
export function useDayActivityList({ trackId, opened, goingOn, setActivitiesOpen }: {
  trackId: string;
  opened: RefObject<Set<string>>;
  goingOn: RefObject<(() => void) | null>;
  setActivitiesOpen: (open: boolean) => void;
}) {
  const [activities, setActivities] = useState<LearningActivity[]>([]);
  const [error, setError] = useState('');
  const [retry, setRetry] = useState(0);
  useEffect(() => {
    let current = true;
    setError(''); setActivities([]); setActivitiesOpen(false); opened.current.clear();
    getLearningActivities(trackId).then(result => { if (current) setActivities(result.items); })
      .catch((failure: unknown) => { if (current) setError(getErrorMessage(failure, 'Não foi possível carregar as atividades.')); });
    // the day is gone, and with it where its games lead
    return () => { current = false; goingOn.current = null; };
  }, [trackId, retry, opened, goingOn, setActivitiesOpen]);
  return { activities, setActivities, error, reload: () => setRetry(value => value + 1) };
}
