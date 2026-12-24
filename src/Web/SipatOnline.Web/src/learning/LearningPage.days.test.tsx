import { beforeEach, describe, expect, it, vi } from 'vitest';
import { act, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { brasiliaToday } from '@/access/dates';
import { getAssignedTrack, listAssignedTracks, startPlayback } from '@/test/learningApiDouble';
import { trackCard, trainingPage, lesson, renderAt, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('@/api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

describe('learning experience', () => {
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
});
