import { describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { getAssignedTrack, listAssignedTracks, startPlayback, recordRange } from '@/test/learningApiDouble';
import { trackCard, lesson, renderAt, progress, playableCourse, atTime, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('./api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

describe('learning experience', () => {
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
});
