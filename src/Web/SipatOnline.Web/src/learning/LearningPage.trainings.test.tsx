import { describe, expect, it, vi } from 'vitest';
import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { getAssignedTrack, listAssignedTracks, startPlayback } from '@/test/learningApiDouble';
import { trackCard, trainingPage, lesson, renderAt, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('@/api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

describe('learning experience', () => {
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

  it('shows a real empty state when no learning track is assigned', async () => {
    listAssignedTracks.mockResolvedValueOnce([]);

    renderAt('/learning');

    expect(await screen.findByRole('heading', {
      name: 'Você ainda não tem um treinamento disponível',
    })).toBeVisible();
    expect(screen.queryByRole('progressbar')).not.toBeInTheDocument();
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
    const api = await import('@/api');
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
});
