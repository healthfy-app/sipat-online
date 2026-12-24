import { afterEach, beforeAll, beforeEach, expect, vi } from 'vitest';
import { cleanup, render, waitFor } from '@testing-library/react';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router-dom';
import LearningPage, { type LearningSummary } from '@/learning/LearningPage';
import { forgetLearningHome } from '@/learning/useLearningHome';
import {
  getAssignedTrack, listAssignedTracks, startPlayback, savePosition, recordRange, sendQuality, primeToken,
  listComments, sendComment,
} from './learningApiDouble';

export function commentPage(available: boolean) {
  return { available, muted: false, moderates: false, myName: 'Maria Souza', myPicture: null, total: 0, items: [], more: false };
}

export const trackCard = {
  id: 'track-1',
  sipatEventId: 'sipat-1',
  title: 'Segurança no trabalho',
  description: 'Orientações para o dia a dia.',
  revisionNumber: 1,
  lessonCount: 1,
  completedLessonCount: 0,
  progressPercentage: 0,
  sipatTitle: 'SIPAT 2026',
};

// the page of the training every track above belongs to
export const trainingPage = '/learning/treinamentos/sipat-2026';

export const lesson = {
  id: 'lesson-1',
  title: 'Identificação de riscos',
  description: 'Como reconhecer riscos no ambiente de trabalho.',
  position: 1,
  durationMilliseconds: 5000,
  lastPlaybackPositionMilliseconds: 0,
  watchedPercentage: 0,
  isCompleted: false,
  completedAt: null,
};

export function renderAt(path: string, onSummary?: (summary: LearningSummary | null) => void) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route element={<Outlet context={onSummary} />}>
          <Route element={<LearningPage />} path="/learning" />
          <Route element={<LearningPage />} path="/learning/treinamentos/:trainingId" />
          <Route element={<LearningPage />} path="/learning/tracks/:trackId" />
        </Route>
      </Routes>
    </MemoryRouter>,
  );
}

export function progress(position: number, percentage = 40) {
  return { ...lesson, lessonId: lesson.id, lastPlaybackPositionMilliseconds: position,
    watchedPercentage: percentage, isCompleted: percentage >= 90, completedAt: null };
}

export async function playableCourse(lessons: Array<typeof lesson & { sectionTitle?: string }> = [lesson]) {
  listAssignedTracks.mockResolvedValue([trackCard]);
  getAssignedTrack.mockResolvedValue({ track: { ...trackCard, lessonCount: lessons.length }, lessons });
  startPlayback.mockReset().mockImplementation((_track: string, id: string) => Promise.resolve({
    url: `https://media.example.test/${id}.mp4`, sessionId: `session-${id}`,
    expiresAt: '2099-01-01T00:00:00Z', isDevelopmentDemo: false,
  }));
  recordRange.mockReset().mockResolvedValue(progress(2000));
  savePosition.mockReset().mockImplementation((_track: string, _lesson: string, position: number) =>
    Promise.resolve(progress(position)));
  const result = renderAt('/learning/tracks/track-1');
  await waitFor(() => expect(result.container.querySelector('video')).toHaveAttribute('src',
    `https://media.example.test/${lessons[0].id}.mp4`));
  const video = result.container.querySelector('video')!;
  Object.defineProperty(video, 'paused', { configurable: true, writable: true, value: false });
  return { ...result, video };
}

// a lesson long enough that saved ranges are not clamped to the 5 s of the default fixture
export const longLesson = [{ ...lesson, durationMilliseconds: 60000 }];

export function atTime(video: HTMLVideoElement, seconds: number) {
  Object.defineProperty(video, 'currentTime', { configurable: true, writable: true, value: seconds });
}

/** The hooks every file of the learning page needs, called once at its top. */
export function prepareLearningPageTests() {
  // the page of a training and the one of a day load on demand: they are fetched once before the tests, as the phone
  // fetches them ahead (see LearningPage), so no test waits for them to be built
  beforeAll(async () => { await Promise.all([import('@/learning/training/TrainingPage'), import('@/learning/LearningTrackPage')]); });

  afterEach(() => {
    cleanup();
    sessionStorage.clear();
    vi.restoreAllMocks();
    vi.clearAllMocks();
  });

  beforeEach(() => {
    // each test has its own home: the one the last test read is not kept for the next
    forgetLearningHome();
    sendQuality.mockResolvedValue(undefined);
    primeToken.mockResolvedValue(undefined);
    // the company has its comments off, so nothing of them shows under the video, except where a test turns them on
    listComments.mockReset().mockResolvedValue(commentPage(false));
    sendComment.mockReset();
    vi.spyOn(HTMLMediaElement.prototype, 'pause').mockImplementation(function (this: HTMLMediaElement) {
      Object.defineProperty(this, 'paused', { configurable: true, writable: true, value: true });
    });
  });
}
