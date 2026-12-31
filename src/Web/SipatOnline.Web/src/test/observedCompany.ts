import { vi } from 'vitest';
import type { LearningActivity, LearningExperience, LearningLessonProgress, LearningTrackCard, VideoComment, VideoCommentPage, VideoLike } from '@/api';

const observation = '/api/admin/observation';

const lesson = (id: string, title: string, position: number): LearningLessonProgress => ({
  id, title, description: null, position, durationMilliseconds: 100_000, lastPlaybackPositionMilliseconds: 0,
  watchedPercentage: 0, isCompleted: false, completedAt: null,
});

const track: LearningTrackCard = {
  id: 'track-1', sipatEventId: 'sipat-1', title: 'Riscos no trabalho', description: null, revisionNumber: 1, lessonCount: 2,
  completedLessonCount: 0, progressPercentage: 0, dayTitle: 'Riscos no trabalho', dayPosition: 1, sipatTitle: 'SIPAT 2026',
};
const day: LearningExperience = { track, lessons: [lesson('lesson-1', 'Reconhecer um risco', 1), lesson('lesson-2', 'Avisar a tempo', 2)] };

const game: LearningActivity = {
  id: 'game-1', afterVideoCount: 2, lessonId: null, timeMilliseconds: null, outcome: null,
  module: {
    id: 'module-1', title: 'Certo ou errado', gameType: 'Quiz', createdAt: '2026-12-01T12:00:00Z', usageCount: 1,
    questions: [{ text: 'Capacete é opcional?', options: ['Sim', 'Não'], correctIndex: 1 }],
  },
};

const comment = (id: number, author: string, body: string, over: Partial<VideoComment> = {}): VideoComment => ({
  id, author, body, picture: null, mine: false, fromOperation: false, fromCompany: false, sentAt: '2026-12-07T12:00:00Z',
  replyCount: 0, replies: [], likes: 0, liked: false, ...over,
});
const comments: VideoCommentPage = {
  available: true, muted: false, moderates: false, myName: 'Operação', myPicture: null, total: 1, more: false,
  items: [comment(7, 'Maria', 'Mudou o meu jeito de olhar o canteiro.', { likes: 2, replyCount: 1, replies: [comment(8, 'João', 'O meu também.')] })],
};

const video = (id: string) => ({
  videoId: `video-${id}`, durationMilliseconds: 100_000, url: `https://media.example.test/${id}.mp4`, contentType: 'video/mp4',
  sources: [{ url: `https://media.example.test/${id}.mp4`, quality: null, fallbackUrl: null }], captions: [], audioTracks: [],
  signLanguageUrl: null, isDevelopmentDemo: false,
});
const like: VideoLike = { liked: false, count: 3, comment: null };

/**
 * The server of a company with a training of one day, two videos and a game, as it answers the operation observing it; and
 * what was asked of it. `others`: what the portal around the pages asks. Anything else is not expected.
 */
export function observedCompany(others: Record<string, (company: string | null) => unknown> = {}) {
  const asked: { method: string; path: string; company: string | null }[] = [];
  const inDay = `${observation}/tracks/track-1`;
  const answers: Record<string, unknown> = {
    [`${observation}/home`]: { tracks: [track], experiences: [day] },
    [inDay]: day,
    [`${inDay}/activities`]: { revisionId: 'revision-1', items: [game] },
    [`${observation}/comments/7/replies?after=8`]: [],
    ...Object.fromEntries(day.lessons.flatMap(({ id }) => [
      [`${inDay}/lessons/${id}/playback`, video(id)], [`${inDay}/lessons/${id}/like`, like], [`${inDay}/lessons/${id}/comments`, comments],
    ])),
  };
  const server = vi.fn(async (path: string, init?: RequestInit) => {
    const company = new Headers(init?.headers).get('X-Sipat-Company');
    asked.push({ method: init?.method ?? 'GET', path, company });
    if (path in answers) return Response.json(answers[path]);
    if (path in others) return Response.json(others[path](company));
    throw new Error(`Unexpected request: ${init?.method ?? 'GET'} ${path}`);
  });
  return { asked, server, day };
}
