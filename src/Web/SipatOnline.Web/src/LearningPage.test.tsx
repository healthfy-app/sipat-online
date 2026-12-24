import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Outlet, Route, Routes } from 'react-router-dom';
import LearningPage, { type LearningSummary } from './LearningPage';
import { forgetLearningHome } from './learning/useLearningHome';
import { brasiliaToday } from '@/access/dates';

const { getAssignedTrack, listAssignedTracks, startPlayback, savePosition, recordRange, sendQuality, primeToken, listComments, sendComment } = vi.hoisted(() => ({
  getAssignedTrack: vi.fn(),
  listAssignedTracks: vi.fn(),
  startPlayback: vi.fn(),
  savePosition: vi.fn(),
  recordRange: vi.fn(),
  sendQuality: vi.fn(),
  primeToken: vi.fn(),
  listComments: vi.fn(),
  sendComment: vi.fn(),
}));

vi.mock('./api', () => ({
  ApiError: class ApiError extends Error {
    constructor(message: string, public readonly status: number, public readonly code?: string) {
      super(message);
    }
  },
  getAssignedLearningTrack: getAssignedTrack,
  listAssignedLearningTracks: listAssignedTracks,
  // these tests walk the page through the list and each day's own call: a home that sends no video with its days
  getLearningHome: async () => ({ tracks: await listAssignedTracks(), experiences: [] }),
  startLearningPlayback: startPlayback,
  saveLearningPosition: savePosition,
  recordLearningPlaybackRange: recordRange,
  sendPlaybackQuality: sendQuality,
  primeAntiforgeryToken: primeToken,
  getLearningActivities: vi.fn().mockResolvedValue({ revisionId: 'revision-1', items: [] }),
  listVideoComments: listComments,
  sendVideoComment: sendComment,
  // nobody liked anything yet
  getVideoLike: () => Promise.resolve({ liked: false, count: 0, comment: null }),
  saveVideoLike: () => Promise.resolve({ liked: true, count: 1, comment: null }),
  listMyVideoReactions: () => Promise.resolve([]),
  getMyProfile: () => Promise.resolve({ picture: null }),
  // the welcome card asks for the place in the games ranking: closed here, so no badge shows
  getRanking: () => Promise.resolve({ visible: false }),
  // and for the prize draw of its trainings: the company has none
  listMyDraws: () => Promise.resolve([]),
}));

// the page of a training and the one of a day load on demand: they are fetched once before the tests, as the phone
// fetches them ahead (see LearningPage), so no test waits for them to be built
beforeAll(async () => { await Promise.all([import('./learning/TrainingPage'), import('./learning/LearningTrackPage')]); });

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

function commentPage(available: boolean) {
  return { available, muted: false, moderates: false, myName: 'Maria Souza', myPicture: null, total: 0, items: [], more: false };
}

const trackCard = {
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
const trainingPage = '/learning/treinamentos/sipat-2026';

const lesson = {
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

function renderAt(path: string, onSummary?: (summary: LearningSummary | null) => void) {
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

function progress(position: number, percentage = 40) {
  return { ...lesson, lessonId: lesson.id, lastPlaybackPositionMilliseconds: position,
    watchedPercentage: percentage, isCompleted: percentage >= 90, completedAt: null };
}

async function playableCourse(lessons: Array<typeof lesson & { sectionTitle?: string }> = [lesson]) {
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
const longLesson = [{ ...lesson, durationMilliseconds: 60000 }];

function atTime(video: HTMLVideoElement, seconds: number) {
  Object.defineProperty(video, 'currentTime', { configurable: true, writable: true, value: seconds });
}

describe('learning experience', () => {
  it.each([90, 99])('shows completed courses and the formation at 100 when raw coverage is %i', async (coverage) => {
    const onSummary = vi.fn();
    listAssignedTracks.mockResolvedValue([{ ...trackCard, lessonCount: 5, completedLessonCount: 5, progressPercentage: coverage }]);
    getAssignedTrack.mockResolvedValue({ track: trackCard, lessons: [lesson] });
    renderAt(trainingPage, onSummary);

    expect(await screen.findByRole('heading', { level: 1, name: 'SIPAT 2026' })).toBeVisible();
    const top = screen.getByRole('region', { name: 'SIPAT 2026' });
    expect(within(top).getByText('Treinamento concluído. Parabéns!')).toBeVisible();
    expect(screen.getByRole('progressbar', { name: 'Progresso de Segurança no trabalho' })).toHaveAttribute('aria-valuenow', '100');
    expect(within(top).getByText('1 de 1 módulo concluído')).toBeVisible();
    expect(screen.getByRole('progressbar', {
      name: 'Progresso do treinamento: 1 de 1 módulo concluído',
    })).toHaveAttribute('aria-valuenow', '100');
    // nothing left to continue: the trophy instead of the way forward
    expect(within(top).queryByRole('link', { name: /Continuar|Começar/ })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Ver certificados' })).not.toBeInTheDocument();
    // o resumo é enviado por um efeito: sob carga ele pode chegar depois do cabeçalho
    await waitFor(() => expect(onSummary).toHaveBeenLastCalledWith({ percentage: 100, completed: 1, total: 1, word: 'Módulo' }));
    // a training without days shows its parts as blocks, like the days of the others, without filters
    expect(screen.queryByRole('tab', { name: /Em andamento/ })).not.toBeInTheDocument();
    expect(screen.getByRole('region', { name: /Segurança no trabalho/ })).toBeVisible();
  });

  it('continues an unfinished course instead of a completed course with 99 percent raw coverage', async () => {
    const unfinishedTrack = { ...trackCard, id: 'track-2', title: 'Ergonomia', lessonCount: 5, progressPercentage: 40 };
    listAssignedTracks.mockResolvedValue([
      { ...trackCard, lessonCount: 5, completedLessonCount: 5, progressPercentage: 99 },
      unfinishedTrack,
    ]);
    getAssignedTrack.mockResolvedValue({
      track: unfinishedTrack,
      lessons: [{ ...lesson, lastPlaybackPositionMilliseconds: 1500, watchedPercentage: 30 }],
    });
    renderAt(trainingPage);
    expect(await screen.findByRole('link', { name: /Continuar vídeo/ }))
      .toBeVisible();
    const top = screen.getByRole('region', { name: 'SIPAT 2026' });
    // the green stage says which training it is, with its cover, and where the person is in it
    expect(within(top).getByRole('heading', { level: 1, name: 'SIPAT 2026' })).toBeVisible();
    expect(within(top).getByText('Em andamento')).toBeVisible();
    expect(top.querySelector('[data-cover="sipat-1"]')).toBeInTheDocument();
    expect(screen.getAllByRole('heading', { level: 1 })).toHaveLength(1);
    await waitFor(() => expect(screen.getByRole('link', { name: /Continuar vídeo/ }))
      .toHaveAttribute('href', '/learning/tracks/ergonomia?lesson=lesson-1'));
    expect(within(top).getByText('1 de 2 módulos concluídos')).toBeVisible();
    expect(screen.getByRole('progressbar', {
      name: 'Progresso do treinamento: 1 de 2 módulos concluídos',
    })).toHaveAttribute('aria-valuenow', '50');
    // each part is a block; the one still to finish opens, the finished one stays closed
    expect(screen.getByRole('button', { name: 'Recolher Módulo 2' })).toHaveAttribute('aria-expanded', 'true');
    expect(screen.getByRole('button', { name: 'Abrir Módulo 1' })).toHaveAttribute('aria-expanded', 'false');
  });

  it('groups the lesson list by course section only when there is more than one', async () => {
    const second = { ...lesson, id: 'lesson-2', position: 2, title: 'Postura' };
    await playableCourse([
      { ...lesson, sectionTitle: 'Introdução' },
      { ...second, sectionTitle: 'Prática' },
    ]);
    expect(await screen.findByText('Introdução')).toBeVisible();
    expect(screen.getByText('Prática')).toBeVisible();
  });

  it('hides the section heading for a course with a single section', async () => {
    await playableCourse([{ ...lesson, sectionTitle: 'Aula 1' }]);
    await screen.findByText('Vídeos do dia');
    expect(screen.queryByText('Aula 1')).not.toBeInTheDocument();
  });

  it('says once, under the video, that a watched video is done', async () => {
    const completedLesson = { ...lesson, isCompleted: true, watchedPercentage: 100 };
    const { container } = await playableCourse([completedLesson]);

    expect(container.querySelector('[data-day-controls] [data-day-status]')).toHaveTextContent('Concluído');
    expect(container.querySelectorAll('[data-day-status]')).toHaveLength(1);
  });

  it('shows what the video is about on the stage, without a window or empty tabs', async () => {
    await playableCourse();

    expect(screen.getByRole('region', { name: 'Sobre o vídeo' })).toHaveTextContent(lesson.description);
    expect(screen.queryByRole('button', { name: 'Ver detalhes do vídeo' })).not.toBeInTheDocument();
    expect(screen.queryByRole('tab', { name: 'Minhas anotações' })).not.toBeInTheDocument();
    expect(screen.queryByText('Quiz final')).not.toBeInTheDocument();
  });

  it('keeps the way forward under the video and the videos of the day on the side', async () => {
    const { container } = await playableCourse();

    expect(container.querySelector('[data-day-stage] [data-day-player] + [data-day-controls]')).toBeInTheDocument();
    expect(container.querySelector('[data-day-rail] [data-day-playlist]')).toBeInTheDocument();
    expect(screen.getByRole('complementary', { name: 'Conteúdo do dia' })).toBeVisible();
  });

  it.each([
    { label: 'unfinished', lessonCount: 1, raw: 100, expected: 0 },
    { label: 'empty', lessonCount: 0, raw: 100, expected: 0 },
  ])('does not mark an $label course complete from its percentage alone', async ({ lessonCount, raw, expected }) => {
    listAssignedTracks.mockResolvedValue([{ ...trackCard, lessonCount, progressPercentage: raw }]);
    getAssignedTrack.mockResolvedValue({ track: trackCard, lessons: [lesson] });
    renderAt(trainingPage);
    expect(await screen.findByRole('region', { name: /Segurança no trabalho/ })).toBeVisible();
    expect(screen.getByRole('progressbar', { name: 'Progresso de Segurança no trabalho' })).toHaveAttribute('aria-valuenow', String(expected));
    expect(screen.queryByRole('link', { name: 'Ver certificado de Segurança no trabalho' })).not.toBeInTheDocument();
  });

  it('shows 100 course completion at the accepted threshold without changing watched coverage', async () => {
    const { video } = await playableCourse();
    recordRange.mockResolvedValue(progress(4500, 90));
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 4.5); fireEvent.pause(video);
    await waitFor(() => expect(screen.getByRole('progressbar', { name: 'Progresso do dia' })).toHaveAttribute('aria-valuenow', '100'));
    // done at the accepted threshold: the screen says it is done instead of a raw percentage
    expect(screen.getByText('Concluído', { selector: '[data-day-status]' })).toBeVisible();
    expect(screen.getByText('1 de 1 vídeos · 100%')).toBeVisible();
    expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 4500, 4500);
  });

  it('advances to the next lesson only after the backend confirms completion', async () => {
    const secondLesson = { ...lesson, id: 'lesson-2', title: 'Próximos passos', position: 2 };
    const { video, container } = await playableCourse([lesson, secondLesson]);
    recordRange.mockResolvedValue(progress(5000, 90));
    atTime(video, 0);
    fireEvent.playing(video);
    atTime(video, 5);
    fireEvent.ended(video);

    // the finished video shows the countdown to the next one; "Assistir agora" skips the wait
    const upNext = await screen.findByRole('dialog', { name: 'Próximo vídeo' });
    expect(within(upNext).getByText('Próximos passos')).toBeVisible();
    fireEvent.click(within(upNext).getByRole('button', { name: 'Assistir agora' }));
    await waitFor(() => expect(container.querySelector('video'))
      .toHaveAttribute('src', 'https://media.example.test/lesson-2.mp4'));
    expect(screen.getByRole('heading', { name: 'Próximos passos' })).toBeVisible();
    expect(screen.queryByRole('button', { name: /Marcar como concluída/ })).not.toBeInTheDocument();
  });

  it('restores the saved position and keeps the player locked at normal speed', async () => {
    const { video } = await playableCourse([{ ...lesson, lastPlaybackPositionMilliseconds: 2400 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 5 });
    fireEvent.loadedMetadata(video);
    expect(video.currentTime).toBe(2.4);
    // our own bar replaces the browser controls, so no native speed menu or seek bar is offered
    expect(video).not.toHaveAttribute('controls');
    expect(video).toHaveAttribute('playsinline');
    expect(screen.queryByLabelText('Velocidade de reprodução')).not.toBeInTheDocument();
    expect(screen.getByRole('slider', { name: 'Posição do vídeo' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Tela cheia' })).toBeInTheDocument();
    video.playbackRate = 2;
    fireEvent.rateChange(video);
    expect(video.playbackRate).toBe(1);
    expect(recordRange).not.toHaveBeenCalled();
  });

  it('only lets the timeline go as far as what was already watched', async () => {
    const { video } = await playableCourse([{ ...lesson, lastPlaybackPositionMilliseconds: 12000 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    fireEvent.loadedMetadata(video);
    const timeline = screen.getByRole('slider', { name: 'Posição do vídeo' });
    // the player moves to where the participant stopped as the video loads; on a slow machine the bar follows a moment later
    await waitFor(() => expect(timeline).toHaveAttribute('aria-valuetext', '0:12 de 1:00'));
    fireEvent.keyDown(timeline, { key: 'ArrowRight' });
    expect(video.currentTime).toBe(12);
    expect(screen.getByText(/não é possível avançar além do que já assistiu/)).toBeVisible();
    fireEvent.keyDown(timeline, { key: 'ArrowLeft' });
    expect(video.currentTime).toBe(7);
    fireEvent.keyDown(timeline, { key: 'End' });
    expect(video.currentTime).toBe(12);
  });

  it('sends the viewer back when they try to skip ahead of what was watched', async () => {
    const { video } = await playableCourse([{ ...lesson, lastPlaybackPositionMilliseconds: 2400 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    fireEvent.loadedMetadata(video);
    video.currentTime = 40;
    fireEvent.seeking(video);
    expect(video.currentTime).toBe(2.4);
    expect(await screen.findByText(/não é possível avançar/i)).toBeVisible();

    video.currentTime = 1;
    fireEvent.seeking(video);
    expect(video.currentTime).toBe(1);
  });

  it('lets a finished lesson be reviewed freely', async () => {
    const { video } = await playableCourse([{ ...lesson, isCompleted: true, lastPlaybackPositionMilliseconds: 0 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    fireEvent.loadedMetadata(video);
    video.currentTime = 40;
    fireEvent.seeking(video);
    expect(video.currentTime).toBe(40);
  });

  it('waits for pending progress and the final range before changing lessons', async () => {
    const user = userEvent.setup();
    const { video, container } = await playableCourse([lesson, { ...lesson, id: 'lesson-2', title: 'Segunda aula', position: 2 }]);
    let finish!: (value: ReturnType<typeof progress>) => void;
    recordRange.mockImplementationOnce(() => new Promise(resolve => { finish = resolve; }));
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2); fireEvent.pause(video);
    expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 2000, 2000);
    atTime(video, 3.9); fireEvent.ended(video);
    await user.click(screen.getByRole('button', { name: 'Próximo' }));
    expect(startPlayback).toHaveBeenCalledTimes(1);
    expect(screen.getByRole('button', { name: 'Próximo' })).toBeDisabled();
    finish(progress(2000));
    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/lesson-2.mp4'));
    expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 3900, 3900);
    const secondVideo = container.querySelector('video')!;
    atTime(secondVideo, 0); fireEvent.playing(secondVideo);
    atTime(secondVideo, 1); fireEvent.pause(secondVideo);
    await waitFor(() => expect(recordRange).toHaveBeenLastCalledWith('track-1', 'lesson-2', 'session-lesson-2', 0, 1000, 1000));
  });

  it('saves watched coverage before rewinding, and the new place goes with the next save', async () => {
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 4); fireEvent.timeUpdate(video);
    atTime(video, 1); fireEvent.seeking(video); fireEvent.seeked(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 4000, 4000));
    expect(savePosition).not.toHaveBeenCalled();
    fireEvent.playing(video);
    atTime(video, 2); fireEvent.pause(video);
    await waitFor(() => expect(recordRange).toHaveBeenLastCalledWith('track-1', 'lesson-1', 'session-lesson-1', 1000, 2000, 2000));
  });

  it('warns that the progress was not saved before leaving, and leaves once the retry saves it', async () => {
    const user = userEvent.setup();
    const { video } = await playableCourse();
    recordRange.mockRejectedValue(new Error('Não foi possível salvar. Tente novamente.'));
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2);
    await user.click(screen.getByRole('link', { name: /Seu treinamento/ }));
    const warning = await screen.findByRole('dialog', { name: 'Seu progresso não foi salvo' });
    expect(screen.queryByRole('heading', { name: 'SIPAT 2026' })).not.toBeInTheDocument();
    recordRange.mockResolvedValue(progress(2000));
    await user.click(within(warning).getByRole('button', { name: 'Tentar de novo' }));
    expect(await screen.findByRole('heading', { level: 1, name: 'SIPAT 2026' })).toBeVisible();
  });

  const dayHasChanged = async () => new (await import('./api')).ApiError('O dia mudou. Siga pelos vídeos da lista.', 404, 'learning.lesson_not_found');
  // the day read again answers as the server does, a moment later: the page is empty in between
  const readingAgain = (lessons: Array<typeof lesson>) => getAssignedTrack.mockImplementation(() =>
    new Promise(done => setTimeout(() => done({ track: trackCard, lessons }), 20)));

  it('reads the day again when the video on stage left it, with nothing to try saving', async () => {
    const { video, container } = await playableCourse();
    recordRange.mockRejectedValue(await dayHasChanged());
    readingAgain([{ ...lesson, id: 'lesson-2' }]);
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2); fireEvent.pause(video);

    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/lesson-2.mp4'));
    const said = 'Este dia mudou enquanto a página estava aberta. Já está atualizado: é só continuar.';
    expect(screen.getByText(said)).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Tentar salvar progresso' })).not.toBeInTheDocument();
    expect(getAssignedTrack).toHaveBeenCalledTimes(2);
    fireEvent.playing(container.querySelector('video')!);
    expect(screen.queryByText(said)).not.toBeInTheDocument();
  });

  it('goes to the next video that is missing after reading the day again, not back to the one the address asked for', async () => {
    const [done, second, third] = [{ ...lesson, isCompleted: true, watchedPercentage: 100 }, { ...lesson, id: 'lesson-2', title: 'Segunda aula', position: 2 },
      { ...lesson, id: 'lesson-3', title: 'Terceira aula', position: 3 }];
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValue({ track: trackCard, lessons: [done, second, third] });
    const changed = await dayHasChanged();
    startPlayback.mockReset().mockImplementation((_track: string, id: string) => id === 'lesson-2' ? Promise.reject(changed) : Promise.resolve({
      url: `https://media.example.test/${id}.mp4`, sessionId: `session-${id}`, expiresAt: '2099-01-01T00:00:00Z', isDevelopmentDemo: false,
    }));
    const { container } = renderAt('/learning/tracks/track-1?video=lesson-1');
    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/lesson-1.mp4'));
    readingAgain([done, third]);
    await userEvent.click(screen.getAllByRole('button', { name: /Segunda aula/ })[0]);

    await waitFor(() => expect(getAssignedTrack).toHaveBeenCalledTimes(2));
    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/lesson-3.mp4'));
  });

  it('does not read the day twice in a row: a start refused after it is an ordinary error', async () => {
    const { video } = await playableCourse();
    const changed = await dayHasChanged();
    recordRange.mockRejectedValue(changed);
    startPlayback.mockReset().mockRejectedValue(changed);
    readingAgain([lesson]);
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2); fireEvent.pause(video);

    expect(await screen.findByRole('alert')).toHaveTextContent('O dia mudou.');
    expect(screen.getByRole('button', { name: 'Tentar novamente' })).toBeVisible();
    expect(screen.getAllByText('O dia mudou. Siga pelos vídeos da lista.')).toHaveLength(1);
    expect(getAssignedTrack).toHaveBeenCalledTimes(2);
    expect(startPlayback).toHaveBeenCalledTimes(1);
  });

  it('does not hold who is leaving over a video that left the day', async () => {
    const user = userEvent.setup();
    const { video } = await playableCourse();
    recordRange.mockRejectedValue(await dayHasChanged());
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2);
    await user.click(screen.getByRole('link', { name: /Seu treinamento/ }));
    expect(await screen.findByRole('heading', { level: 1, name: 'SIPAT 2026' })).toBeVisible();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('lets the person leave without saving once warned', async () => {
    const user = userEvent.setup();
    const { video } = await playableCourse();
    recordRange.mockRejectedValue(new Error('Sem conexão.'));
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2);
    await user.click(screen.getByRole('link', { name: /Seu treinamento/ }));
    await user.click(await screen.findByRole('button', { name: 'Sair sem salvar' }));
    expect(await screen.findByRole('heading', { level: 1, name: 'SIPAT 2026' })).toBeVisible();
  });

  it('persists the final subsecond range rather than losing the end of a lesson', async () => {
    const { video } = await playableCourse();
    recordRange.mockResolvedValue(progress(5000, 100));
    atTime(video, 4.7); fireEvent.playing(video);
    atTime(video, 5); fireEvent.ended(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 4700, 5000, 5000));
    expect(screen.getByRole('progressbar', { name: 'Progresso do dia' })).toHaveAttribute('aria-valuenow', '100');
  });

  it('stops an expired playback session and requests an explicit retry', async () => {
    const { video } = await playableCourse();
    startPlayback.mockResolvedValue({
      url: 'https://media.example.test/expired.mp4', sessionId: 'expired', expiresAt: '2000-01-01T00:00:00Z',
    });
    fireEvent.error(video);
    await userEvent.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    const expired = document.querySelector('video')!;
    fireEvent.playing(expired);
    expect(await screen.findByRole('alert')).toHaveTextContent('Sua sessão de vídeo expirou');
    expect(document.querySelector('video')).not.toBeInTheDocument();
    expect(recordRange).not.toHaveBeenCalled();
  });
  it('retries a failed media download with a fresh playback session', async () => {
    const user = userEvent.setup();
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValue({ track: trackCard, lessons: [lesson] });
    startPlayback.mockResolvedValue({
      url: 'https://media.example.test/first.mp4', sessionId: 'session-1', isDevelopmentDemo: false,
    });
    const { container } = renderAt('/learning/tracks/track-1');
    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/first.mp4'));
    fireEvent.error(container.querySelector('video')!);
    expect(await screen.findByRole('alert')).toHaveTextContent('Não foi possível carregar o vídeo.');
    expect(container.querySelector('video')).not.toBeInTheDocument();
    startPlayback.mockResolvedValue({
      url: 'https://media.example.test/renewed.mp4', sessionId: 'session-2', isDevelopmentDemo: false,
    });
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/renewed.mp4'));
    expect(startPlayback).toHaveBeenCalledTimes(2);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('shows a loading state then a retryable failure without presenting an empty catalog', async () => {
    const user = userEvent.setup();
    listAssignedTracks.mockRejectedValueOnce(new Error('Cursos indisponíveis.')).mockResolvedValueOnce([trackCard]);
    renderAt('/learning');
    expect(screen.getByText('Carregando os seus treinamentos...')).toBeVisible();
    expect(await screen.findByRole('alert')).toHaveTextContent('Cursos indisponíveis.');
    expect(screen.queryByText('Você ainda não tem um treinamento disponível')).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    expect(await screen.findByRole('link', { name: 'Começar: SIPAT 2026' })).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('shows assigned courses and verified progress without automatically starting playback', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValue({ track: trackCard, lessons: [lesson] });
    startPlayback.mockRejectedValue(new Error('A reprodução não está configurada.'));

    renderAt('/learning');

    const box = (await screen.findAllByRole('article'))[0];
    expect(within(box).getByRole('link', { name: 'Começar: SIPAT 2026' })).toHaveAttribute('href', trainingPage);
    expect(within(box).getByText('Para fazer')).toBeVisible();
    expect(within(box).getByText('Não iniciado')).toBeVisible();
    expect(screen.getByRole('heading', { level: 1, name: 'Meus treinamentos' })).toBeVisible();
    expect(startPlayback).not.toHaveBeenCalled();
  });

  it('uses a readable track slug and resolves it only against assigned tracks', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValue({ track: trackCard, lessons: [lesson] });
    startPlayback.mockRejectedValue(new Error('A reprodução não está configurada.'));

    renderAt('/learning/tracks/seguranca-no-trabalho');

    expect(await screen.findByRole('heading', { name: 'Identificação de riscos' })).toBeVisible();
    expect(getAssignedTrack).toHaveBeenCalledWith('track-1');
    expect(await screen.findByRole('heading', { name: 'Vídeo indisponível' })).toBeVisible();
    expect(startPlayback).toHaveBeenCalledWith('track-1', 'lesson-1');
  });

  it('returns to the course catalog to switch courses without a global journey in playback', async () => {
    const secondTrack = {
      ...trackCard,
      id: 'track-2',
      title: 'Ergonomia',
      lessonCount: 2,
      progressPercentage: 25,
    };
    const secondLesson = {
      ...lesson,
      id: 'lesson-2',
      title: 'Postura no computador',
    };
    const completedTrack = {
      ...trackCard,
      id: 'track-3',
      title: 'Primeiros socorros',
      completedLessonCount: 1,
      progressPercentage: 100,
    };
    listAssignedTracks.mockResolvedValue([trackCard, secondTrack, completedTrack]);
    getAssignedTrack.mockImplementation((trackId: string) => Promise.resolve(
      trackId === secondTrack.id
        ? { track: secondTrack, lessons: [secondLesson] }
        : { track: trackCard, lessons: [lesson] },
    ));
    startPlayback.mockRejectedValue(new Error('A reprodução não está configurada.'));
    const user = userEvent.setup();

    renderAt('/learning/tracks/track-1');

    expect(await screen.findByRole('heading', { name: 'Identificação de riscos' })).toBeVisible();
    expect(screen.queryByRole('navigation', { name: 'Trilhas da SIPAT' })).not.toBeInTheDocument();
    expect(screen.queryByText('Ergonomia')).not.toBeInTheDocument();
    expect(screen.getByRole('progressbar', { name: 'Progresso do dia' })).toHaveAttribute('aria-valuenow', '0');
    await user.click(screen.getByRole('link', { name: /Seu treinamento/ }));
    await user.click(await screen.findByRole('link', { name: 'Ir para o Módulo 2' }));

    expect(await screen.findByRole('heading', { name: 'Postura no computador' })).toBeVisible();
    expect(screen.getByRole('progressbar', { name: 'Progresso do dia' })).toHaveAttribute('aria-valuenow', '0');
    expect(getAssignedTrack).toHaveBeenLastCalledWith('track-2');
  });

  it('renders the native player and playback speed selector from a real session response', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValueOnce({
      track: trackCard,
      lessons: [lesson],
    });
    startPlayback.mockResolvedValueOnce({
      url: 'https://media.example.test/session/video.mp4',
      contentType: 'video/mp4',
      expiresAt: '2099-01-01T00:00:00Z',
      sessionId: 'session-1',
      isDevelopmentDemo: true,
    });

    const { container } = renderAt('/learning/tracks/track-1');

    expect(await screen.findByRole('heading', { name: 'Identificação de riscos' })).toBeVisible();
    expect(await screen.findByText(/não comprova participação oficial/i)).toBeVisible();
    expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/session/video.mp4');

    expect(screen.queryByLabelText('Velocidade de reprodução')).not.toBeInTheDocument();
    expect(startPlayback).toHaveBeenCalledWith('track-1', 'lesson-1');
  });

  it('passes both renditions of the session to the player', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValueOnce({ track: trackCard, lessons: [lesson] });
    startPlayback.mockResolvedValueOnce({
      url: 'https://media.example.test/session/720.mp4',
      sources: [
        { url: 'https://media.example.test/session/720.mp4', quality: '720p' },
        { url: 'https://media.example.test/session/480.mp4', quality: '480p' },
      ],
      contentType: 'video/mp4',
      expiresAt: '2099-01-01T00:00:00Z',
      sessionId: 'session-1',
      isDevelopmentDemo: false,
    });
    localStorage.setItem('sipat-player-quality', '480p');
    try {
      const { container } = renderAt('/learning/tracks/track-1');
      expect(await screen.findByRole('heading', { name: 'Identificação de riscos' })).toBeVisible();
      await screen.findByRole('button', { name: 'Qualidade: 480p' });
      expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/session/480.mp4');
    } finally {
      localStorage.removeItem('sipat-player-quality');
    }
  });

  it('shows no comments where the company has them off', async () => {
    await playableCourse();
    await waitFor(() => expect(listComments).toHaveBeenCalledWith('track-1', 'lesson-1'));
    expect(screen.queryByRole('heading', { name: /Comentários/ })).not.toBeInTheDocument();
  });

  it('publishes a comment under the video and keeps a refused one written, with the reason', async () => {
    listComments.mockResolvedValue(commentPage(true));
    const user = userEvent.setup();
    await playableCourse();
    const field = await screen.findByRole('textbox', { name: 'Escreva um comentário' });

    sendComment.mockRejectedValueOnce(new Error('Os comentários não aceitam links.'));
    await user.type(field, 'veja www.exemplo.com');
    await user.click(screen.getByRole('button', { name: 'Publicar' }));
    expect(await screen.findByText('Os comentários não aceitam links.')).toBeVisible();
    expect(field).toHaveValue('veja www.exemplo.com');

    sendComment.mockResolvedValueOnce({ id: 1, author: 'Maria Souza', picture: null, mine: true, fromOperation: false, fromCompany: false,
      body: 'Muito bom', sentAt: new Date().toISOString(), replyCount: 0, replies: [] });
    await user.clear(field);
    await user.type(field, 'Muito bom');
    await user.click(screen.getByRole('button', { name: 'Publicar' }));
    expect(await screen.findByRole('article')).toHaveTextContent('Muito bom');
    expect(sendComment).toHaveBeenLastCalledWith('track-1', 'lesson-1', 'Muito bom');
    expect(field).toHaveValue('');
  });

  it('does not take who is writing a comment to the next video', async () => {
    listComments.mockResolvedValue(commentPage(true));
    const user = userEvent.setup();
    const { video } = await playableCourse([longLesson[0], { ...longLesson[0], id: 'lesson-2', position: 2, title: 'Postura' }]);
    const field = await screen.findByRole('textbox', { name: 'Escreva um comentário' });
    recordRange.mockResolvedValue({ ...progress(60000, 100), isCompleted: true });
    const finish = () => {
      atTime(video, 0);
      fireEvent.playing(video);
      atTime(video, 60);
      fireEvent.ended(video);
    };

    await user.type(field, 'Estou escrevendo');
    finish();
    await waitFor(() => expect(recordRange).toHaveBeenCalled());
    await screen.findByText('Concluído', { selector: '[data-day-status]' });
    expect(screen.queryByRole('dialog', { name: 'Próximo vídeo' })).not.toBeInTheDocument();

    // with nothing written and the cursor out of the field, the countdown comes; coming back to write stops it
    await user.clear(field);
    act(() => field.blur());
    finish();
    expect(await screen.findByRole('dialog', { name: 'Próximo vídeo' })).toBeVisible();
    await user.click(field);
    await waitFor(() => expect(screen.queryByRole('dialog', { name: 'Próximo vídeo' })).not.toBeInTheDocument());
  });

  it('clamps the final playback range to the configured duration', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValueOnce({ track: trackCard, lessons: [lesson] });
    startPlayback.mockResolvedValueOnce({
      url: 'https://media.example.test/session/video.mp4',
      contentType: 'video/mp4',
      expiresAt: '2099-01-01T00:00:00Z',
      sessionId: 'session-1',
      isDevelopmentDemo: true,
    });
    recordRange.mockResolvedValueOnce({
      lessonId: 'lesson-1',
      lastPlaybackPositionMilliseconds: 5000,
      durationMilliseconds: 5000,
      watchedPercentage: 100,
      isCompleted: true,
      firstStartedAt: '2026-11-02T13:00:00Z',
      lastAccessedAt: '2026-11-02T13:01:00Z',
      completedAt: '2026-11-02T13:01:00Z',
    });

    const { container } = renderAt('/learning/tracks/track-1');
    await screen.findByText(/não comprova participação oficial/i);
    const video = container.querySelector('video');
    if (!video) {
      throw new Error('The playback session did not render a video element.');
    }

    Object.defineProperty(video, 'currentTime', { configurable: true, writable: true, value: 0 });
    fireEvent.playing(video);
    Object.defineProperty(video, 'currentTime', { configurable: true, writable: true, value: 5.055 });
    fireEvent.ended(video);

    await waitFor(() => expect(recordRange).toHaveBeenCalledWith(
      'track-1',
      'lesson-1',
      'session-1',
      0,
      5000,
      5000,
    ));
    expect(screen.getByRole('progressbar', { name: 'Progresso do dia' }))
      .toHaveAttribute('aria-valuenow', '100');
  });

  it('shows a real empty state when no learning track is assigned', async () => {
    listAssignedTracks.mockResolvedValueOnce([]);

    renderAt('/learning');

    expect(await screen.findByRole('heading', {
      name: 'Você ainda não tem um treinamento disponível',
    })).toBeVisible();
    expect(screen.queryByRole('progressbar')).not.toBeInTheDocument();
  });

  it('does not present a player when the provider cannot create a session', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValueOnce({ track: trackCard, lessons: [lesson] });
    startPlayback.mockRejectedValueOnce(new Error('A reprodução não está configurada.'));

    const { container } = renderAt('/learning/tracks/track-1');

    expect(await screen.findByRole('heading', { name: 'Vídeo indisponível' })).toBeVisible();
    expect(container.querySelector('video')).not.toBeInTheDocument();
    expect(screen.getByText('A reprodução não está configurada.')).toBeVisible();
  });

  it('lists the videos of the week day by day, in program order, with the date and the progress of each day', async () => {
    const day1 = { ...trackCard, id: 'a', title: 'Opção 1 · Ergonomia', lessonCount: 2, completedLessonCount: 1, progressPercentage: 50, dayTitle: 'Boa postura e movimento', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-09' };
    const day2 = { ...trackCard, id: 'b', title: 'Opção 1 · Higiene Mental', dayTitle: 'Mente tranquila', dayPosition: 2, dayDate: '2026-11-09', coursePosition: 1 };
    listAssignedTracks.mockResolvedValue([day2, day1]);
    const watched = { ...lesson, id: 'v-1', title: 'Ginástica laboral', isCompleted: true, watchedPercentage: 100 };
    const next = { ...lesson, id: 'v-2', title: 'Trabalho sentado', position: 2 };
    getAssignedTrack.mockImplementation((trackId: string) => Promise.resolve(
      trackId === 'a' ? { track: day1, lessons: [watched, next] } : { track: day2, lessons: [{ ...lesson, id: 'v-3', title: 'Respiração' }] }));
    renderAt(trainingPage);

    expect(await screen.findByRole('heading', { name: 'Vídeos do treinamento' })).toBeVisible();
    const first = await screen.findByRole('region', { name: 'Boa postura e movimento' });
    const second = screen.getByRole('region', { name: 'Mente tranquila' });
    expect(first.compareDocumentPosition(second) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(within(first).getByText(/segunda-feira, 09\/11 · 1 de 2 vídeos assistidos/i)).toBeVisible();
    // each video opens the day at that video, and the next one to watch is marked
    expect(await within(first).findByRole('link', { name: /Vídeo 1.*Ginástica laboral.*Assistido/ })).toHaveAttribute('href', '/learning/tracks/opcao-1-ergonomia?video=v-1');
    expect(within(first).getByRole('link', { name: /Vídeo 2.*Trabalho sentado.*Próximo/ })).toHaveAttribute('href', '/learning/tracks/opcao-1-ergonomia?video=v-2');
    expect(await within(second).findByRole('link', { name: /Respiração/ })).toBeVisible();
    // the course list with search and categories gives way to the week
    expect(screen.queryByRole('searchbox')).not.toBeInTheDocument();
  });

  it('lets each day of the week be collapsed and opened again', async () => {
    const user = userEvent.setup();
    const day1 = { ...trackCard, id: 'a', title: 'Ergonomia', dayTitle: 'Boa postura', dayPosition: 1, dayDate: '2026-11-09', coursePosition: 1 };
    const day2 = { ...trackCard, id: 'b', title: 'Higiene', dayTitle: 'Mente tranquila', dayPosition: 2, dayDate: '2026-11-09', coursePosition: 1 };
    listAssignedTracks.mockResolvedValue([day1, day2]);
    getAssignedTrack.mockImplementation((trackId: string) => Promise.resolve({ track: trackId === 'a' ? day1 : day2, lessons: [{ ...lesson, id: trackId, title: trackId === 'a' ? 'Ginástica' : 'Respiração' }] }));
    renderAt(trainingPage);

    const first = await screen.findByRole('region', { name: 'Boa postura' });
    expect(await within(first).findByRole('link', { name: /Ginástica/ })).toBeVisible();
    const toggle = within(first).getByRole('button', { name: 'Recolher Dia 1' });
    expect(toggle).toHaveAttribute('aria-expanded', 'true');

    await user.click(toggle);
    expect(within(first).getByRole('button', { name: 'Abrir Dia 1' })).toHaveAttribute('aria-expanded', 'false');
    expect(document.getElementById(toggle.getAttribute('aria-controls')!)).toHaveAttribute('inert');
    // the way into the day stays at hand while it is collapsed
    expect(within(first).getByRole('link', { name: 'Ir para o Dia 1' })).toHaveAttribute('href', '/learning/tracks/ergonomia');
    expect(await screen.findByRole('link', { name: /Respiração/ })).toBeVisible();

    await user.click(within(first).getByRole('button', { name: 'Abrir Dia 1' }));
    expect(await within(first).findByRole('link', { name: /Ginástica/ })).toBeVisible();
  });

  it('shows all days and videos without a separate day-selection panel', async () => {
    const day1 = { ...trackCard, id: 'a', title: 'Uso de EPI', lessonCount: 2, completedLessonCount: 2, progressPercentage: 100, dayTitle: 'Segurança', dayPosition: 1, dayDate: '2026-11-09', coursePosition: 1 };
    const day2 = { ...trackCard, id: 'b', title: 'Alongamento', dayTitle: 'Saúde', dayPosition: 2, dayDate: '2026-11-09', coursePosition: 1 };
    listAssignedTracks.mockResolvedValue([day2, day1]);
    getAssignedTrack.mockImplementation((trackId: string) => Promise.resolve({
      track: trackId === 'a' ? day1 : day2,
      lessons: [{ ...lesson, title: trackId === 'a' ? 'Ginástica' : 'Respiração' }],
    }));
    renderAt(trainingPage);

    expect(await screen.findByRole('heading', { name: 'Vídeos do treinamento' })).toBeVisible();
    expect(document.querySelector('.learning-trail')).toBeNull();
    expect(screen.queryByRole('button', { name: 'Ver a semana toda' })).not.toBeInTheDocument();
    expect(screen.getByRole('region', { name: 'Segurança' })).toBeVisible();
    expect(screen.getByRole('region', { name: 'Saúde' })).toBeVisible();
    expect(await screen.findByRole('link', { name: /Ginástica/ })).toBeVisible();
    expect(await screen.findByRole('link', { name: /Respiração/ })).toBeVisible();
  });

  it('shows a training delivered without days in blocks, like the others, without the old search', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    renderAt(trainingPage);
    expect(await screen.findByRole('heading', { name: 'Vídeos do treinamento' })).toBeVisible();
    expect(screen.getByRole('region', { name: /Segurança no trabalho/ })).toBeVisible();
    expect(screen.queryByRole('searchbox')).not.toBeInTheDocument();
    expect(document.querySelector('.learning-trail')).toBeNull();
  });

  it('shows every training in its box, and a box opens the page of its training', async () => {
    const user = userEvent.setup();
    const now = { ...trackCard, id: 'n', sipatEventId: 'sipat-2026', title: 'Opção 1 · Ergonomia', dayTitle: 'Boa postura', dayPosition: 1, dayDate: '2026-11-09', coursePosition: 1, sipatTitle: 'SIPAT 2026', sipatStartsAt: '2026-11-09T00:00:00Z', sipatEndsAt: '2099-11-15T00:00:00Z', sipatStatus: 'Published' as const };
    const before = { ...trackCard, id: 'o', sipatEventId: 'sipat-2025', title: 'Opção 1 · Higiene Mental', dayTitle: 'Mente tranquila', dayPosition: 1, dayDate: '2026-11-09', coursePosition: 1, lessonCount: 1, completedLessonCount: 1, progressPercentage: 100, sipatTitle: 'SIPAT 2025', sipatStartsAt: '2025-11-10T00:00:00Z', sipatEndsAt: '2025-11-15T00:00:00Z', sipatStatus: 'Published' as const };
    listAssignedTracks.mockResolvedValue([before, now]);
    getAssignedTrack.mockImplementation((trackId: string) => Promise.resolve({ track: trackId === 'n' ? now : before, lessons: [{ ...lesson, title: trackId === 'n' ? 'Ginástica laboral' : 'Respiração' }] }));
    renderAt('/learning');

    // what is to be done comes before what is behind, and each says where the person is in it
    const boxes = await screen.findAllByRole('article');
    expect(boxes).toHaveLength(2);
    expect(within(boxes[0]).getByRole('link', { name: 'Começar: SIPAT 2026' })).toHaveAttribute('href', '/learning/treinamentos/sipat-2026');
    expect(within(boxes[0]).getByText('Para fazer')).toBeVisible();
    expect(within(boxes[0]).getByText('1 dia · 1 vídeo')).toBeVisible();
    expect(within(boxes[1]).getByText('Concluído')).toBeVisible();
    expect(within(boxes[1]).getByText('10/11 a 14/11 de 2025')).toBeVisible();
    // the filter offers the states there are, and each shows only its own
    const filter = screen.getByRole('group', { name: 'Filtrar os treinamentos' });
    expect(within(filter).getAllByRole('button').map(item => item.textContent)).toEqual(['Todos 2', 'Para fazer 1', 'Concluídos 1']);
    await user.click(within(filter).getByRole('button', { name: 'Concluídos 1' }));
    expect(screen.getAllByRole('heading', { level: 2 }).map(title => title.textContent)).toEqual(['SIPAT 2025']);
    await user.click(within(filter).getByRole('button', { name: 'Todos 2' }));
    expect(screen.getAllByRole('article')).toHaveLength(2);

    await user.click(within(screen.getAllByRole('article')[1]).getByRole('link', { name: 'Rever: SIPAT 2025' }));
    expect(await screen.findByRole('heading', { level: 1, name: 'SIPAT 2025' })).toBeVisible();
    expect(await screen.findByRole('region', { name: 'Mente tranquila' })).toBeVisible();
    expect(screen.queryByRole('region', { name: 'Boa postura' })).not.toBeInTheDocument();

    await user.click(screen.getByRole('link', { name: 'Meus treinamentos' }));
    expect(await screen.findByRole('link', { name: 'Começar: SIPAT 2026' })).toBeVisible();
  });

  it('offers the video where the person stopped without going through the page of the training', async () => {
    const day = { ...trackCard, id: 'n', title: 'Ergonomia', lessonCount: 2, completedLessonCount: 1, progressPercentage: 60, dayTitle: 'Boa postura', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-09' };
    const home = { tracks: [day], experiences: [{ track: day, lessons: [{ ...lesson, id: 'v-1', isCompleted: true, watchedPercentage: 100 }, { ...lesson, id: 'v-2', title: 'Trabalho sentado', position: 2, watchedPercentage: 20, lastPlaybackPositionMilliseconds: 1000 }] }] };
    const api = await import('./api');
    vi.spyOn(api, 'getLearningHome').mockResolvedValueOnce(home as never);
    renderAt('/learning');

    expect(await screen.findByRole('link', { name: /^Continue de onde parou\s*Trabalho sentado\s*SIPAT 2026$/ }))
      .toHaveAttribute('href', '/learning/tracks/ergonomia?lesson=v-2');
    expect(screen.getByRole('link', { name: 'Continuar: SIPAT 2026' })).toHaveAttribute('href', trainingPage);
    // the ball on the box goes straight to the same video
    expect(screen.getByRole('link', { name: 'Assistir agora: SIPAT 2026' })).toHaveAttribute('href', '/learning/tracks/ergonomia?lesson=v-2');
    expect(screen.getByText('1 de 2 vídeos')).toBeVisible();
  });

  it('puts the running training that started first before the other', async () => {
    const sipat = { ...trackCard, id: 's', sipatEventId: 'sipat-2026', title: 'Opção 1 · Ergonomia', dayTitle: 'Boa postura', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-09', sipatTitle: 'SIPAT 2026', sipatStartsAt: '2026-11-09T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: 'Published' as const };
    const fire = { ...trackCard, id: 'f', sipatEventId: 'fogo', title: 'Extintores', dayTitle: 'Combate ao fogo', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-20', sipatTitle: 'Treinamento contra incêndios', sipatStartsAt: '2026-11-20T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: 'Published' as const };
    listAssignedTracks.mockResolvedValue([fire, sipat]);
    renderAt('/learning');

    expect((await screen.findAllByRole('heading', { level: 2 })).map(title => title.textContent)).toEqual(['SIPAT 2026', 'Treinamento contra incêndios']);
  });

  it('goes back from a day to the page of its own training', async () => {
    const user = userEvent.setup();
    const sipat = { ...trackCard, id: 's', sipatEventId: 'sipat-2026', title: 'Opção 1 · Ergonomia', dayTitle: 'Boa postura', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-09', sipatTitle: 'SIPAT 2026', sipatStartsAt: '2026-11-09T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: 'Published' as const };
    const fire = { ...trackCard, id: 'f', sipatEventId: 'fogo', title: 'Extintores', dayTitle: 'Combate ao fogo', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-20', sipatTitle: 'Treinamento contra incêndios', sipatStartsAt: '2026-11-20T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: 'Published' as const };
    listAssignedTracks.mockResolvedValue([fire, sipat]);
    getAssignedTrack.mockImplementation((trackId: string) => Promise.resolve({ track: trackId === 's' ? sipat : fire, lessons: [lesson] }));
    startPlayback.mockRejectedValue(new Error('A reprodução não está configurada.'));
    const onSummary = vi.fn();
    renderAt('/learning/tracks/extintores', onSummary);

    // inside a training the side bar counts that training, not all of them
    await waitFor(() => expect(onSummary).toHaveBeenLastCalledWith({ percentage: 0, completed: 0, total: 1, word: 'Dia' }));
    await user.click(await screen.findByRole('link', { name: /Seu treinamento/ }));
    expect(await screen.findByRole('heading', { level: 1, name: 'Treinamento contra incêndios' })).toBeVisible();
    expect(await screen.findByRole('region', { name: 'Combate ao fogo' })).toBeVisible();
    expect(screen.queryByRole('region', { name: 'Boa postura' })).not.toBeInTheDocument();
  });

  it('takes who arrives by the link of a training straight to its page', async () => {
    sessionStorage.setItem('sipat:link-arrival', 'fogo');
    const fire = { ...trackCard, id: 'f', sipatEventId: 'fogo', title: 'Extintores', dayTitle: 'Combate ao fogo', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-20', sipatTitle: 'Treinamento contra incêndios' };
    listAssignedTracks.mockResolvedValue([trackCard, fire]);
    getAssignedTrack.mockResolvedValue({ track: fire, lessons: [lesson] });
    renderAt('/learning');

    expect(await screen.findByRole('heading', { level: 1, name: 'Treinamento contra incêndios' })).toBeVisible();
    expect(sessionStorage.getItem('sipat:link-arrival')).toBeNull();
  });

  it('says when a link is for a training the person does not have, over the ones they have', async () => {
    sessionStorage.setItem('sipat:link-arrival', 'de-outra-empresa');
    listAssignedTracks.mockResolvedValue([trackCard]);
    renderAt('/learning');

    expect(await screen.findByRole('link', { name: 'Começar: SIPAT 2026' })).toBeVisible();
    expect(screen.getByText(/Este treinamento não está disponível para você/)).toBeVisible();
  });

  describe('a day that has not opened yet', () => {
    const tomorrow = brasiliaToday(new Date(Date.now() + 86_400_000));
    const period = { sipatStartsAt: '2026-11-09T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: 'Published' as const };
    const seen = { ...trackCard, ...period, id: 'a', title: 'Ergonomia', dayTitle: 'Boa postura', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-09', opensOn: '2026-11-09', isLocked: false, completedLessonCount: 1, progressPercentage: 100 };
    const closed = { ...trackCard, ...period, id: 'b', title: 'Hábitos', dayTitle: 'Hábitos de vida', dayPosition: 2, coursePosition: 1, dayDate: tomorrow, opensOn: tomorrow, isLocked: true };
    const watched = { ...lesson, isCompleted: true, watchedPercentage: 100 };
    beforeEach(() => {
      listAssignedTracks.mockResolvedValue([seen, closed]);
      getAssignedTrack.mockImplementation((id: string) => Promise.resolve(id === 'a' ? { track: seen, lessons: [watched] } : { track: closed, lessons: [] }));
      startPlayback.mockRejectedValue(new Error('A reprodução não está configurada.'));
    });

    it('is named in the training, with when it opens and no way in', async () => {
      renderAt(trainingPage);
      const day = await screen.findByRole('region', { name: 'Hábitos de vida' });
      expect(day).toHaveTextContent('Dia 2 · 1 vídeo');
      expect(day).toHaveTextContent('Abre amanhã');
      expect(within(day).queryByRole('link')).not.toBeInTheDocument();
      expect(within(day).queryByRole('button')).not.toBeInTheDocument();
      // in the place of the way to the next video: when there is one
      expect(screen.getByText('Dia 2 abre amanhã')).toBeVisible();
      expect(screen.getByText('Você está em dia.')).toBeVisible();
      expect(screen.queryByRole('link', { name: /Começar/ })).not.toBeInTheDocument();
      expect(getAssignedTrack).not.toHaveBeenCalledWith('b');
    });

    it('is what the box of the training waits for', async () => {
      renderAt('/learning');
      expect(await screen.findByRole('link', { name: 'Abrir: SIPAT 2026' })).toHaveAttribute('href', trainingPage);
      expect(screen.getByText('Dia 2 abre amanhã')).toBeVisible();
      expect(screen.queryByRole('link', { name: /Assistir/ })).not.toBeInTheDocument();
      expect(screen.queryByText('Continue de onde parou')).not.toBeInTheDocument();
    });

    it('leads nowhere by its address, and the day before it says when it opens', async () => {
      const page = renderAt('/learning/tracks/habitos');
      expect(await screen.findByRole('heading', { name: 'Este dia abre amanhã' })).toBeVisible();
      expect(screen.getByRole('link', { name: /Voltar ao seu treinamento/ })).toHaveAttribute('href', trainingPage);
      expect(screen.queryByRole('region', { name: 'Vídeo' })).not.toBeInTheDocument();
      expect(startPlayback).not.toHaveBeenCalled();
      page.unmount();

      renderAt('/learning/tracks/ergonomia');
      expect(await screen.findByText('Dia 2 abre amanhã')).toBeVisible();
      expect(screen.queryByRole('button', { name: 'Próximo' })).not.toBeInTheDocument();
      expect(screen.queryByRole('link', { name: /Ir para o Dia 2/ })).not.toBeInTheDocument();
    });

    it('shows open once its date comes, to who left the page there', async () => {
      const due = { ...closed, opensOn: brasiliaToday() };
      listAssignedTracks.mockResolvedValue([seen, due]);
      renderAt(trainingPage);
      expect(await screen.findByText('Abre hoje')).toBeVisible();

      listAssignedTracks.mockResolvedValue([seen, { ...due, isLocked: false }]);
      getAssignedTrack.mockResolvedValue({ track: { ...due, isLocked: false }, lessons: [lesson] });
      // looked at again until it answers: the page may show the day an instant before it starts listening
      const opened = await waitFor(() => {
        act(() => { document.dispatchEvent(new Event('visibilitychange')); });
        return screen.getByRole('link', { name: 'Ir para o Dia 2' });
      });
      expect(opened).toBeVisible();
      expect(screen.queryByText('Abre hoje')).not.toBeInTheDocument();
    });
  });

  it('says Módulo for a training without dates', async () => {
    const part = { ...trackCard, id: 'm', sipatEventId: 'integracao', title: 'Boas-vindas', dayTitle: 'Conheça a empresa', dayPosition: 1, coursePosition: 1, dayDate: null, sipatTitle: 'Integração', sipatStartsAt: '2026-11-01T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: 'Published' as const };
    listAssignedTracks.mockResolvedValue([part]);
    getAssignedTrack.mockResolvedValue({ track: part, lessons: [lesson] });
    renderAt('/learning/treinamentos/integracao');

    expect(await screen.findByRole('region', { name: 'Conheça a empresa' })).toBeVisible();
    expect(screen.getByText('0 de 1 módulo concluído')).toBeVisible();
  });

  it.each(['Cancelled', 'Draft'] as const)('does not show the days of a %s SIPAT', async (status) => {
    const live = { ...trackCard, id: 'a', sipatEventId: 'sipat-live', title: 'Opção 1 · Ergonomia', dayTitle: 'Boa postura', dayPosition: 1, dayDate: '2026-11-09', coursePosition: 1, sipatTitle: 'SIPAT 2026', sipatStartsAt: '2026-11-09T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: 'Published' as const };
    const gone = { ...trackCard, id: 'b', sipatEventId: 'sipat-old', title: 'Teste antigo', sipatTitle: 'SIPAT de teste', sipatStartsAt: '2026-11-11T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: status };
    listAssignedTracks.mockResolvedValue([gone, live]);
    getAssignedTrack.mockResolvedValue({ track: live, lessons: [lesson] });
    // its own address leads to the list, which says so and does not have it
    renderAt('/learning/treinamentos/sipat-de-teste');

    expect(await screen.findByText(/Este treinamento não está disponível para você/)).toBeVisible();
    expect(await screen.findByRole('link', { name: 'Começar: SIPAT 2026' })).toBeVisible();
    expect(screen.getAllByRole('article')).toHaveLength(1);
    expect(screen.queryByText('SIPAT de teste')).not.toBeInTheDocument();
  });

  it('names the day, its date and subject, and offers the next day once every video is watched', async () => {
    const day1 = { ...trackCard, id: 'track-1', title: 'Opção 1 · Ergonomia', dayTitle: 'Boa postura e movimento', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-09', lessonCount: 1, completedLessonCount: 1, progressPercentage: 100 };
    const day2 = { ...trackCard, id: 'track-2', title: 'Opção 1 · Higiene Mental', dayTitle: 'Mente tranquila', dayPosition: 2, dayDate: '2026-11-09', coursePosition: 1 };
    listAssignedTracks.mockResolvedValue([day1, day2]);
    getAssignedTrack.mockResolvedValue({ track: day1, lessons: [{ ...lesson, isCompleted: true, watchedPercentage: 100 }] });
    startPlayback.mockReset().mockResolvedValue({ url: 'https://media.example.test/lesson-1.mp4', sessionId: 's', expiresAt: '2099-01-01T00:00:00Z', isDevelopmentDemo: false });
    renderAt('/learning/tracks/track-1');

    expect(await screen.findByRole('heading', { level: 1, name: 'Boa postura e movimento' })).toBeVisible();
    expect(screen.getByText('Dia 1')).toBeVisible();
    expect(screen.getByText(/segunda-feira, 09\/11/i)).toBeVisible();
    expect(screen.getByText('Ergonomia')).toBeVisible();
    expect(screen.getByText('Vídeo 1 de 1')).toBeVisible();

    const done = screen.getByRole('status', { name: 'Dia concluído' });
    expect(done).toHaveTextContent('Dia 1 concluído!');
    expect(within(done).getByRole('link', { name: /Ir para o Dia 2/ })).toHaveAttribute('href', '/learning/tracks/opcao-1-higiene-mental');
  });

  it('does not celebrate a day that still has a video to watch', async () => {
    await playableCourse([lesson, { ...lesson, id: 'lesson-2', title: 'Próximos passos', position: 2 }]);
    expect(screen.queryByRole('status', { name: 'Dia concluído' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Próximo' })).toBeEnabled();
    expect(screen.getByRole('button', { name: /Vídeo anterior/ })).toBeDisabled();
  });

  it('saves the watched range when the tab is hidden', async () => {
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2);
    Object.defineProperty(document, 'visibilityState', { configurable: true, value: 'hidden' });
    try {
      document.dispatchEvent(new Event('visibilitychange'));
      await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 2000, expect.any(Number)));
    } finally {
      Reflect.deleteProperty(document, 'visibilityState');
    }
  });

  it('reports video quality when the tab is hidden', async () => {
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.play(video); fireEvent.playing(video);
    atTime(video, 2);
    Object.defineProperty(document, 'visibilityState', { configurable: true, value: 'hidden' });
    try {
      document.dispatchEvent(new Event('visibilitychange'));
      await waitFor(() => expect(sendQuality).toHaveBeenCalledWith('track-1',
        expect.objectContaining({ playbackSessionId: 'session-lesson-1', lessonId: 'lesson-1' })));
    } finally {
      Reflect.deleteProperty(document, 'visibilityState');
    }
  });

  it('keeps playing and shows nothing when the quality report fails', async () => {
    sendQuality.mockRejectedValue(new Error('offline'));
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.play(video); fireEvent.playing(video);
    atTime(video, 2);
    Object.defineProperty(document, 'visibilityState', { configurable: true, value: 'hidden' });
    try {
      document.dispatchEvent(new Event('visibilitychange'));
      await waitFor(() => expect(sendQuality).toHaveBeenCalled());
      await waitFor(() => expect(recordRange).toHaveBeenCalled());
      expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    } finally {
      Reflect.deleteProperty(document, 'visibilityState');
    }
  });

  it('reports video quality before leaving through a link', async () => {
    const user = userEvent.setup();
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.play(video); fireEvent.playing(video);
    atTime(video, 2);
    await user.click(screen.getByRole('link', { name: /Seu treinamento/ }));
    await waitFor(() => expect(sendQuality).toHaveBeenCalledWith('track-1',
      expect.objectContaining({ playbackSessionId: 'session-lesson-1' })));
  });

  it('saves by itself only at the milestones, once 30 seconds are new', async () => {
    const { video } = await playableCourse(longLesson);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    atTime(video, 0); fireEvent.playing(video);
    for (let second = 1; second <= 29; second += 1) { atTime(video, second); fireEvent.timeUpdate(video); }
    // a quarter of the video passed with 15 seconds new: it waits for more
    expect(recordRange).not.toHaveBeenCalled();
    atTime(video, 30); fireEvent.timeUpdate(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 30000, 30000));
    expect(recordRange).toHaveBeenCalledTimes(1);
  });

  it('starts a new range after a jump of more than five seconds, saving the stretch before it', async () => {
    const { video } = await playableCourse(longLesson);
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 3); fireEvent.timeUpdate(video);
    atTime(video, 9.5); fireEvent.timeUpdate(video);
    atTime(video, 10); fireEvent.timeUpdate(video);
    fireEvent.pause(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 9500, 10000, expect.any(Number)));
    expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 3000, 3000);
    const ranges = recordRange.mock.calls.map(call => [call[3], call[4]]);
    expect(ranges.some(([start, end]) => start === 0 && end >= 9500)).toBe(false);
  });

  it('starts a new range when time goes backwards', async () => {
    const { video } = await playableCourse(longLesson);
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 4); fireEvent.timeUpdate(video);
    atTime(video, 2); fireEvent.timeUpdate(video);
    atTime(video, 3); fireEvent.timeUpdate(video);
    fireEvent.pause(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 2000, 3000, expect.any(Number)));
  });

  it('stops a drag on the timeline at what was already watched', async () => {
    const { video, container } = await playableCourse([{ ...longLesson[0], lastPlaybackPositionMilliseconds: 12000 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    fireEvent.loadedMetadata(video);
    const timeline = screen.getByRole('slider', { name: 'Posição do vídeo' });
    // until the bar knows how long the video is, a touch on it is ignored: on a slow machine it follows a moment later
    await waitFor(() => expect(timeline).toHaveAttribute('aria-valuetext', '0:12 de 1:00'));
    const track = container.querySelector('.sipat-scrubber-track') as HTMLElement;
    track.getBoundingClientRect = () => ({ left: 0, width: 100, right: 100, top: 0, bottom: 10, height: 10, x: 0, y: 0, toJSON: () => ({}) });
    // jsdom has no PointerEvent: without it clientX would be lost
    Object.defineProperty(window, 'PointerEvent', { configurable: true, writable: true, value: class extends MouseEvent {} });
    try {
      fireEvent.pointerDown(timeline, { clientX: 90, button: 0 });
    } finally { Reflect.deleteProperty(window, 'PointerEvent'); }
    expect(video.currentTime).toBe(12);
    expect(await screen.findByText(/não é possível avançar/)).toBeVisible();
  });

  it('saves when the video is paused, and a seek alone sends nothing', async () => {
    const { video } = await playableCourse(longLesson);
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2); fireEvent.pause(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 2000, expect.any(Number)));
    atTime(video, 1); fireEvent.seeking(video); fireEvent.seeked(video);
    await act(async () => {});
    expect(recordRange).toHaveBeenCalledTimes(1);
    expect(savePosition).not.toHaveBeenCalled();
  });
});

describe('extras in the day', () => {
  const houseA = { ...lesson, id: 'house-a', title: 'Vídeo da casa A', position: 1 };
  const extra = { ...lesson, id: 'extra-x', title: 'Vídeo externo X', position: 2, durationMilliseconds: 0,
    isBonus: true, provider: 'YouTube', externalId: 'dQw4w9WgXcQ' };
  const houseB = { ...lesson, id: 'house-b', title: 'Vídeo da casa B', position: 3 };
  const done = (item: typeof lesson) => ({ ...item, isCompleted: true, watchedPercentage: 100 });

  async function extraCourse(lessons: Array<Record<string, unknown>>, houseCount: number, completed = 0) {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValue({
      track: { ...trackCard, lessonCount: houseCount, completedLessonCount: completed,
        progressPercentage: houseCount === 0 ? 0 : Math.floor(completed * 100 / houseCount) },
      lessons,
    });
    startPlayback.mockReset().mockImplementation((_track: string, id: string) => Promise.resolve({
      url: `https://media.example.test/${id}.mp4`, sessionId: `session-${id}`,
      expiresAt: '2099-01-01T00:00:00Z', isDevelopmentDemo: false,
    }));
    recordRange.mockReset().mockResolvedValue(progress(2000));
    savePosition.mockReset().mockImplementation((_t: string, _l: string, position: number) => Promise.resolve(progress(position)));
    return renderAt('/learning/tracks/track-1');
  }

  async function houseVideo(container: HTMLElement, id: string) {
    return waitFor(() => {
      const found = container.querySelector('video');
      expect(found).toHaveAttribute('src', `https://media.example.test/${id}.mp4`);
      return found!;
    });
  }

  it('lists the extra with its provider, without a check, and counts only the house videos', async () => {
    const { container } = await extraCourse([houseA, extra, houseB], 2);
    await screen.findByRole('heading', { name: 'Vídeo da casa A' });

    const item = screen.getByRole('button', { name: /Vídeo externo X/ });
    expect(item).toHaveTextContent('Extra · YouTube');
    expect(item.querySelector('svg.lucide-check')).toBeNull();
    expect(item).not.toHaveTextContent('Não iniciado');
    expect(screen.getByText('0 de 2 vídeos · 0%')).toBeVisible();
    expect(container.querySelector('[data-day-count]')).toHaveTextContent('0/2');
    expect(screen.getByText('Vídeo 1 de 2')).toBeVisible();
  });

  it('plays the extra in the same frame without touching playback, position, ranges or quality', async () => {
    const user = userEvent.setup();
    const { container } = await extraCourse([houseA, extra, houseB], 2);
    await houseVideo(container, 'house-a');
    startPlayback.mockClear();

    await user.click(screen.getByRole('button', { name: /Vídeo externo X/ }));

    const frame = container.querySelector('[data-day-player]')!;
    await waitFor(() => expect(frame.querySelector('iframe')).toHaveAttribute('src', 'https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ'));
    expect(frame.querySelector('iframe')).toHaveAttribute('title', 'Vídeo externo X');
    expect(container.querySelector('video')).toBeNull();
    expect(screen.getByRole('link', { name: 'Abrir no YouTube' })).toBeVisible();
    expect(screen.getByRole('heading', { name: 'Vídeo externo X' })).toBeVisible();
    expect(container.querySelector('[data-day-controls] [data-day-status]')).toHaveTextContent('Extra · YouTube');
    expect(container.querySelector('[data-day-player] + [data-day-controls]')).toBeInTheDocument();
    expect(startPlayback).not.toHaveBeenCalled();
    expect(recordRange).not.toHaveBeenCalled();
    expect(savePosition).not.toHaveBeenCalled();
    expect(sendQuality).not.toHaveBeenCalled();
  });

  it('shows 2 de 2 and 100 percent with both house videos done, extra untouched', async () => {
    await extraCourse([done(houseA), extra, done(houseB)], 2, 2);
    await screen.findByText('2 de 2 vídeos · 100%');

    expect(screen.getByText('2 de 2 vídeos · 100%')).toBeVisible();
    expect(screen.getByRole('progressbar', { name: 'Progresso do dia' })).toHaveAttribute('aria-valuenow', '100');
    expect(screen.getByRole('status', { name: 'Tudo assistido' })).toBeVisible();
  });

  it('goes from the house video to the extra and from the extra to the next video', async () => {
    const user = userEvent.setup();
    const { container } = await extraCourse([houseA, extra, houseB], 2);
    await houseVideo(container, 'house-a');

    await user.click(screen.getByRole('button', { name: 'Próximo' }));
    await waitFor(() => expect(container.querySelector('iframe')).toBeInTheDocument());
    expect(screen.getByRole('heading', { name: 'Vídeo externo X' })).toBeVisible();

    await user.click(screen.getByRole('button', { name: 'Próximo' }));
    await houseVideo(container, 'house-b');
    expect(screen.getByText('Vídeo 2 de 2')).toBeVisible();
  });

  it('opens a track that starts with an extra on the first house video', async () => {
    const { container } = await extraCourse([{ ...extra, position: 1 }, { ...houseA, position: 2 }], 1);
    await houseVideo(container, 'house-a');
    expect(container.querySelector('iframe')).toBeNull();
  });

  it('recomputes progress over the house videos only, and reaches 100 when the last item is an extra', async () => {
    const { container } = await extraCourse([houseA, { ...extra, position: 2 }], 1);
    const video = await houseVideo(container, 'house-a');
    Object.defineProperty(video, 'paused', { configurable: true, writable: true, value: false });
    recordRange.mockResolvedValue({ ...progress(5000, 100), lessonId: 'house-a' });
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 5); fireEvent.ended(video);

    await waitFor(() => expect(screen.getByText('1 de 1 vídeos · 100%')).toBeVisible());
    expect(screen.getByRole('status', { name: 'Tudo assistido' })).toBeVisible();
    // after a house video ends the way forward can be the extra
    fireEvent.click(await screen.findByRole('button', { name: 'Assistir agora' }));
    await waitFor(() => expect(container.querySelector('iframe')).toBeInTheDocument());
  });

  it('keeps the list and the next button working when the provider is blocked', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    try {
      const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
      const { container } = await extraCourse([houseA, extra, houseB], 2);
      await houseVideo(container, 'house-a');
      await user.click(screen.getByRole('button', { name: /Vídeo externo X/ }));
      await waitFor(() => expect(container.querySelector('iframe')).toBeInTheDocument());
      await act(async () => { vi.advanceTimersByTime(9000); });
      expect(await screen.findByRole('alert')).toBeVisible();
      await user.click(screen.getByRole('button', { name: 'Próximo' }));
      await houseVideo(container, 'house-b');
    } finally { vi.useRealTimers(); }
  });

  it('opens the end game after the last house video even when an extra follows', async () => {
    const api = await import('./api');
    vi.mocked(api.getLearningActivities).mockResolvedValue({ revisionId: 'r', items: [{
      id: 'placement-end', afterVideoCount: 1, lessonId: null, timeMilliseconds: null, outcome: null,
      module: { id: 'quiz', title: 'Jogo final', gameType: 'Quiz', createdAt: '', usageCount: 0,
        questions: [{ text: 'Qual a opção segura?', options: ['Usar EPI', 'Ignorar'], correctIndex: 0 }] },
    }] });
    const { container } = await extraCourse([houseA, { ...extra, position: 2 }], 1);
    const video = await houseVideo(container, 'house-a');
    await screen.findByRole('region', { name: 'Atividades para praticar' });
    Object.defineProperty(video, 'paused', { configurable: true, writable: true, value: false });
    recordRange.mockResolvedValue({ ...progress(5000, 100), lessonId: 'house-a' });
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 5); fireEvent.ended(video);

    expect(await screen.findByRole('dialog')).toHaveAccessibleName('Jogo final');
  });
});

describe('extras in the week list', () => {
  it('marks an extra as Extra, numbers only the house videos and never makes it the next video', async () => {
    const day = { ...trackCard, id: 'a', title: 'Opção 1 · Ergonomia', lessonCount: 2, dayTitle: 'Boa postura', dayPosition: 1, coursePosition: 1, dayDate: '2026-11-09' };
    listAssignedTracks.mockResolvedValue([day]);
    const first = { ...lesson, id: 'v-1', title: 'Ginástica laboral', isCompleted: true, watchedPercentage: 100 };
    const extra = { ...lesson, id: 'v-x', title: 'Dica externa', position: 2, durationMilliseconds: 0, isBonus: true, provider: 'Vimeo', externalId: '76979871' };
    const second = { ...lesson, id: 'v-2', title: 'Trabalho sentado', position: 3 };
    getAssignedTrack.mockResolvedValue({ track: day, lessons: [first, extra, second] });
    renderAt(trainingPage);

    const region = await screen.findByRole('region', { name: 'Boa postura' });
    expect(await within(region).findByRole('link', { name: /Extra.*Dica externa.*Extra · Vimeo/ })).toBeVisible();
    expect(within(region).getByRole('link', { name: /Vídeo 2.*Trabalho sentado.*Próximo/ })).toBeVisible();
  });
});
