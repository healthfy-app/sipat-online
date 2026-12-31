import { useEffect, useState } from 'react';
import type { LearningExperience, LearningTrackCard } from '@/api';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import {
  getLearningErrorMessage, getNextLesson, getRemainingCourseMinutes, getResumeLesson, getTrackDisplayTitle, getTrackProgress, isClosed,
} from '@/learning/learningHelpers';
import type { Training } from '@/learning/trainings';

/** What there is to do next in a training: the day, the video in it and the way there. */
export function useNextStep(training: Training, allTracks: LearningTrackCard[], experiences: Readonly<Record<string, LearningExperience>>) {
  const { paths } = useLearnerDoor();
  const { tracks, percentage, state } = training;
  // the day in the middle of which the person is; else the next one with something to watch
  const open = tracks.filter(track => !isClosed(track));
  const resumeTrack = open.find(track => getTrackProgress(track) > 0 && getTrackProgress(track) < 100) ?? null;
  const nextTrack = state === 'done' ? null : resumeTrack ?? open.find(track => getTrackProgress(track) < 100) ?? null;
  const { experience, problem } = useDay(nextTrack?.id ?? null, experiences);
  const lesson = experience ? (resumeTrack ? getResumeLesson(experience.lessons) : getNextLesson(experience.lessons)) : null;
  const resuming = !!resumeTrack && !!lesson;
  const minutesLeft = resuming && experience ? getRemainingCourseMinutes(experience.lessons, lesson) : null;
  const path = nextTrack ? `${paths.day(nextTrack, allTracks)}${resuming ? `?lesson=${encodeURIComponent(lesson.id)}` : ''}` : '';
  const started = percentage > 0 || tracks.some(track => getTrackProgress(track) > 0);
  const subject = nextTrack ? getTrackDisplayTitle(nextTrack.title) : '';
  return { nextTrack, lesson, resuming, minutesLeft, path, started, subject, problem };
}

export type NextStep = ReturnType<typeof useNextStep>;

/** The videos of a day: they came with the home, unless the server does not send them with it yet; then they are asked for. */
function useDay(trackId: string | null, experiences: Readonly<Record<string, LearningExperience>>) {
  const { days } = useLearnerDoor();
  const known = trackId ? experiences[trackId] ?? null : null;
  const [asked, setAsked] = useState<LearningExperience | null>(null);
  const [problem, setProblem] = useState('');
  useEffect(() => {
    if (!trackId || known) return;
    let active = true;
    setAsked(null);
    setProblem('');
    days.day(trackId)
      .then(result => { if (active) setAsked(result); })
      .catch((failure: unknown) => { if (active) setProblem(getLearningErrorMessage(failure)); });
    return () => { active = false; };
  }, [days, trackId, known]);
  const experience = known ?? (asked && asked.track.id === trackId ? asked : null);
  return { experience, problem: experience ? '' : problem };
}
