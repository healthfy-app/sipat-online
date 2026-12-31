import { useCallback, useEffect, useMemo, useRef, useState, type RefObject } from 'react';
import type { LearningActivity, LearningExperience, LearningTrackCard } from '@/api';
import { useLearnerDoor } from '../door/useLearnerDoor';
import { getLearningErrorMessage, getNextLesson, isClosed } from '../learningHelpers';
import { useDayOpening } from '../useDayOpening';
import { askedLesson, loadDay } from './loadDay';

/** The day of the address: its videos, the list of the person's days and the video on stage. */
export function useDayLoad(
  trackId: string,
  participantId: string | undefined,
  asked: RefObject<{ video: string | null; lesson: string | null }>,
) {
  const door = useLearnerDoor();
  const [assignedTracks, setAssignedTracks] = useState<LearningTrackCard[]>([]);
  const [experience, setExperience] = useState<LearningExperience | null>(null);
  const [apiTrackId, setApiTrackId] = useState<string | null>(null);
  const [selectedLessonId, setSelectedLessonId] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');
  const [retry, setRetry] = useState(0);
  const [activities, setActivities] = useState<LearningActivity[]>([]);
  const reload = useCallback(() => setRetry((value) => value + 1), []);
  // a day read again because it changed goes on from where the person is, not from the video the address asked for
  const changed = useRef(false);
  const readAgain = useCallback(() => { changed.current = true; reload(); }, [reload]);

  useEffect(() => {
    let active = true;
    setIsLoading(true);
    setError('');
    setExperience(null);
    setApiTrackId(null);
    setAssignedTracks([]);
    setActivities([]);
    setSelectedLessonId(null);

    loadDay(door, trackId, participantId)
      .then(({ tracks, trackId: resolvedTrackId, day: data }) => {
        if (active) {
          setAssignedTracks(tracks);
          setApiTrackId(resolvedTrackId);
          setExperience(data);
          setSelectedLessonId((changed.current ? undefined : askedLesson(data.lessons, asked.current)?.id) ?? getNextLesson(data.lessons)?.id ?? null);
          changed.current = false;
        }
      })
      .catch((loadError: unknown) => { if (active) setError(getLearningErrorMessage(loadError)); })
      .finally(() => { if (active) setIsLoading(false); });

    return () => {
      active = false;
    };
  }, [door, trackId, participantId, retry, asked]);

  // a day that opens while the page is there: the one on it comes with its videos, and the next one can be gone to
  useDayOpening(assignedTracks, () => {
    if (experience && isClosed(experience.track)) setRetry(value => value + 1);
    else door.days.list().then(setAssignedTracks, () => undefined);
  });

  const selectedLesson = useMemo(
    () => experience?.lessons.find((lesson) => lesson.id === selectedLessonId) ?? null,
    [experience, selectedLessonId],
  );
  const experienceRef = useRef(experience);
  const selectedLessonRef = useRef(selectedLesson);
  experienceRef.current = experience;
  selectedLessonRef.current = selectedLesson;

  return {
    assignedTracks, experience, setExperience, experienceRef, apiTrackId,
    selectedLessonId, setSelectedLessonId, selectedLesson, selectedLessonRef,
    activities, setActivities, isLoading, error, reload, readAgain,
  };
}
