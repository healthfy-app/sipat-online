import { useEffect, useState } from 'react';
import { getLearningHome, listAssignedLearningTracks, type LearningExperience, type LearningHome, type LearningTrackCard } from '@/api';
import { getLearningErrorMessage, sortTracksByProgram } from './learningHelpers';
import { useDayOpening } from './useDayOpening';

/**
 * The home as it was last seen on this device, by person: the page opens on it at once and the fresh answer replaces it
 * a moment later, so coming back never starts from an empty screen.
 */
const homeKey = (participantId: string) => `sipat:learning-home:${participantId}`;
function readHome(participantId?: string): LearningHome | null {
  if (!participantId) return null;
  try {
    const saved = JSON.parse(localStorage.getItem(homeKey(participantId)) ?? 'null') as LearningHome | null;
    return saved && Array.isArray(saved.tracks) && Array.isArray(saved.experiences) ? saved : null;
  } catch { return null; }
}
function writeHome(participantId: string | undefined, home: LearningHome) {
  if (!participantId) return;
  try { localStorage.setItem(homeKey(participantId), JSON.stringify(home)); } catch { /* no room or private mode: the page loads the usual way next time */ }
}

interface Shown { tracks: LearningTrackCard[]; experiences: Record<string, LearningExperience> }
const toShow = (home: LearningHome): Shown => ({
  tracks: sortTracksByProgram(home.tracks.filter(track => track.sipatStatus !== 'Cancelled' && track.sipatStatus !== 'Draft')),
  experiences: Object.fromEntries(home.experiences.map(experience => [experience.track.id, experience])),
});

/**
 * Every day assigned to the participant, each with its videos: what the trainings page and the page of one training
 * are made of. What was last seen on this device is there from the first paint.
 */
export function useLearningHome(participantId?: string) {
  const [shown, setShown] = useState<Shown | null>(() => {
    const remembered = readHome(participantId);
    return remembered && toShow(remembered);
  });
  // the server's own answer arrived: what is missing from it is really not there
  const [isFresh, setIsFresh] = useState(false);
  const [failure, setFailure] = useState('');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    getLearningHome()
      // a server that does not have the single answer yet: the list alone, and each day asks for its videos
      .catch(async () => ({ tracks: await listAssignedLearningTracks(), experiences: [] }) as LearningHome)
      .then(home => {
        if (!active) return;
        setShown(toShow(home));
        setIsFresh(true);
        if (home.experiences.length > 0) writeHome(participantId, home);
      })
      .catch((loadError: unknown) => { if (active) setFailure(getLearningErrorMessage(loadError)); });
    return () => { active = false; };
  }, [attempt, participantId]);

  // a day that opens while the page is there shows open without a reload
  useDayOpening(shown?.tracks ?? none.tracks, () => setAttempt(value => value + 1));

  return {
    tracks: shown?.tracks ?? none.tracks,
    experiences: shown?.experiences ?? none.experiences,
    isLoading: !shown && !failure,
    isFresh,
    /** Why the server did not answer. With something on the screen already, a page may keep quiet about it. */
    failure,
    retry: () => { setFailure(''); setAttempt(value => value + 1); },
  };
}

// always the same object, so that "nothing yet" does not look like a change on every render
const none: Shown = { tracks: [], experiences: {} };
