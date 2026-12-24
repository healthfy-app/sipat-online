import { describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, waitFor, within } from '@testing-library/react';
import { getAssignedTrack, listAssignedTracks, startPlayback, recordRange } from '@/test/learningApiDouble';
import { trackCard, trainingPage, lesson, renderAt, progress, playableCourse, atTime, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('@/api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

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
});
