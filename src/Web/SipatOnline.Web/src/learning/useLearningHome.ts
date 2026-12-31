import { useEffect, useState } from 'react';
import type { LearningExperience, LearningHome, LearningTrackCard } from '@/api';
import { deviceCopy } from '@/lib/deviceCopy';
import type { LearnerDays } from './door/learnerDoor';
import { useLearnerDoor } from './door/useLearnerDoor';
import { getLearningErrorMessage, sortTracksByProgram } from './learningHelpers';
import { useDayOpening } from './useDayOpening';

/**
 * The home as it was last seen on this device, by person: the page opens on it at once and the fresh answer replaces it
 * a moment later, so coming back never starts from an empty screen.
 */
const lastSeen = deviceCopy<LearningHome>('sipat:learning-home:', home => Array.isArray(home.tracks) && Array.isArray(home.experiences));

/**
 * The home last asked for, kept for a short while: the list of trainings, the page of one and the page of a day share
 * it as the person moves between them, instead of each downloading every day again. It is of who asked it and of where it
 * came from. A day's page, where the progress moves, and a day that opens, drop it (see forgetLearningHome).
 */
const FRESH_MS = 30_000;
// a home kept for a while is written on the device once, not on every page that shows it
const written = new WeakSet<LearningHome>();
let kept: { days: LearnerDays; who: string | undefined; at: number; answer: Promise<LearningHome>; home?: LearningHome } | null = null;

/** The home kept for this person, read by this door; however long ago. */
const keptFor = (days: LearnerDays, who: string | undefined) => (kept?.days === days && kept.who === who ? kept : null);

function askHome(days: LearnerDays, who: string | undefined): Promise<LearningHome> {
  const known = keptFor(days, who);
  if (known && Date.now() - known.at < FRESH_MS) return known.answer;
  // one call only: a server that cannot answer it is not asked again day by day; the copy on the device, or the error, shows
  const asked: NonNullable<typeof kept> = { days, who, at: Date.now(), answer: days.home() };
  kept = asked;
  asked.answer.then(home => { asked.home = home; }, () => { if (kept === asked) kept = null; });
  return asked.answer;
}

/** The progress moved or a day opened: the next page that shows the home asks the server again. */
export function forgetLearningHome() { kept = null; }

/** The days assigned to the person, if the home was read a moment ago (and none is being asked again). */
export function keptTracks(days: LearnerDays, who: string | undefined): LearningTrackCard[] | null {
  const known = keptFor(days, who);
  return known?.home && Date.now() - known.at < FRESH_MS ? known.home.tracks : null;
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
  const { days } = useLearnerDoor();
  const [shown, setShown] = useState<Shown | null>(() => {
    const remembered = keptFor(days, participantId)?.home ?? lastSeen.read(participantId);
    return remembered && toShow(remembered);
  });
  // the server's own answer arrived: what is missing from it is really not there
  const [isFresh, setIsFresh] = useState(false);
  const [failure, setFailure] = useState('');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    askHome(days, participantId)
      .then(home => {
        if (!active) return;
        setShown(toShow(home));
        setIsFresh(true);
        if (home.experiences.length > 0 && !written.has(home)) { written.add(home); lastSeen.write(participantId, home); }
      })
      .catch((loadError: unknown) => { if (active) setFailure(getLearningErrorMessage(loadError)); });
    return () => { active = false; };
  }, [attempt, days, participantId]);

  // a day that opens while the page is there shows open without a reload
  useDayOpening(shown?.tracks ?? none.tracks, () => { forgetLearningHome(); setAttempt(value => value + 1); });

  return {
    tracks: shown?.tracks ?? none.tracks,
    experiences: shown?.experiences ?? none.experiences,
    isLoading: !shown && !failure,
    isFresh,
    /** Why the server did not answer. With something on the screen already, a page may keep quiet about it. */
    failure,
    retry: () => { forgetLearningHome(); setFailure(''); setAttempt(value => value + 1); },
  };
}

// always the same object, so that "nothing yet" does not look like a change on every render
const none: Shown = { tracks: [], experiences: {} };
