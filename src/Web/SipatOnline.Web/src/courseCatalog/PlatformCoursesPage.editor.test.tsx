import { describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PlatformCoursesPage from './PlatformCoursesPage';
import * as api from '../api';
import { render, makeVideo, opening, closing, ergonomics, fire, preparePlatformCoursesTests } from '@/test/platformCoursesScene';

vi.mock('../api', async importOriginal => (await import('@/test/platformCoursesApiDouble')).platformCoursesApi(importOriginal));

preparePlatformCoursesTests();

describe('Platform course catalog', () => {
  it('sends people with an existing training to the video library', async () => {
    const user = userEvent.setup();
    vi.mocked(api.listPlatformCourses).mockResolvedValue([]);
    render(<PlatformCoursesPage />);

    await user.click(await screen.findByRole('button', { name: /Tenho um treinamento já existente/ }));
    expect(await screen.findByText('Biblioteca de vídeos aberta')).toBeVisible();
  });

  it('duplicates a course and opens the copy', async () => {
    const user = userEvent.setup();
    const copy = { ...ergonomics, id: 'c-3', title: 'Ergonomia (cópia)', status: 'Draft' as const };
    vi.mocked(api.duplicatePlatformCourse).mockResolvedValue(copy);
    vi.mocked(api.listPlatformCourses)
      .mockResolvedValueOnce([ergonomics, fire])
      .mockResolvedValueOnce([ergonomics, fire, copy]);
    render(<PlatformCoursesPage />);

    await user.click(await screen.findByRole('button', { name: 'Duplicar Ergonomia' }));

    expect(api.duplicatePlatformCourse).toHaveBeenCalledWith('c-1');
    expect(await screen.findByRole('heading', { name: 'Ergonomia (cópia)', level: 1 })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('foi criado como rascunho');
  });

  it('uploads a course cover as soon as a photo is chosen', async () => {
    const user = userEvent.setup();
    vi.mocked(api.setPlatformCourseCover).mockResolvedValue({ ...ergonomics, coverUrl: '/cover?v=1' });
    render(<PlatformCoursesPage />);

    await user.click(await screen.findByRole('button', { name: 'Editar treinamento: Ergonomia' }));
    await user.click(screen.getByRole('button', { name: 'Configurar' }));
    expect(screen.getByRole('heading', { name: 'Detalhes do treinamento' })).toBeVisible();
    expect(screen.getByRole('heading', { name: 'Informações e preferências' })).toBeVisible();
    expect(screen.getByText('PRÉVIA DA CAPA')).toBeVisible();
    const photo = new File(['img'], 'capa.png', { type: 'image/png' });
    await user.upload(screen.getByLabelText('Escolher foto'), photo);

    expect(api.setPlatformCourseCover).toHaveBeenCalledWith('c-1', photo);
    expect(await screen.findByRole('status')).toHaveTextContent('A foto do treinamento foi atualizada.');
  });

  it('reorders the videos of a course', async () => {
    const user = userEvent.setup();
    vi.mocked(api.setPlatformCourseStructure).mockResolvedValue({
      ...ergonomics,
      videos: [closing, opening],
    });
    render(<PlatformCoursesPage />);

    await user.click(await screen.findByRole('button', { name: 'Editar treinamento: Ergonomia' }));
    await user.click(screen.getByRole('button', { name: 'Mover Abertura para baixo' }));

    expect(api.setPlatformCourseStructure).toHaveBeenCalledWith('c-1', [
      expect.objectContaining({
        title: 'Título 1',
        videos: [{ videoId: 'v-2', title: null }, { videoId: 'v-1', title: null }],
      }),
    ]);
    expect(screen.getByRole('button', { name: 'Mover Abertura para cima' })).toBeDisabled();
  });

  it('edits course-only video titles straight from the flat list of videos', async () => {
    const user = userEvent.setup();
    vi.mocked(api.setPlatformCourseStructure).mockResolvedValue(ergonomics);
    render(<PlatformCoursesPage />);
    await user.click(await screen.findByRole('button', { name: 'Editar treinamento: Ergonomia' }));

    const videoTitle = screen.getByLabelText('Título do vídeo 1');
    await user.clear(videoTitle);
    await user.type(videoTitle, 'Boas-vindas{Enter}');
    expect(api.setPlatformCourseStructure).toHaveBeenLastCalledWith('c-1', [
      expect.objectContaining({ videos: [{ videoId: 'v-1', title: 'Boas-vindas' }, { videoId: 'v-2', title: null }] }),
    ]);

    // the theme is a flat list of videos: there is no lesson level to edit
    expect(screen.queryByRole('button', { name: 'Adicionar aula' })).not.toBeInTheDocument();
    expect(screen.queryByLabelText('Nome da aula 1')).not.toBeInTheDocument();
  });

  it('opens the dedicated editor route and previews the selected video', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
    expect(await screen.findByRole('heading', { name: 'Ergonomia' })).toBeVisible();
    expect(screen.getByRole('button', { name: 'Editar' })).toHaveAttribute('aria-current', 'step');
    expect(screen.getByLabelText('Prévia de Abertura')).toHaveAttribute('src', '/videos/v-1');
    await user.click(screen.getByLabelText('Título do vídeo 2'));
    expect(screen.getByLabelText('Prévia de Encerramento')).toHaveAttribute('src', '/videos/v-2');
    await user.click(screen.getByRole('button', { name: 'Desktop' }));
    expect(screen.getByRole('button', { name: 'Desktop' })).toHaveAttribute('aria-pressed', 'true');
    await user.click(screen.getByRole('button', { name: 'Próximo: Configurar →' }));
    expect(screen.getByRole('button', { name: 'Configurar' })).toHaveAttribute('aria-current', 'step');
    expect(screen.getByRole('button', { name: 'Editar' })).toHaveTextContent('1');
    expect(screen.getByLabelText('Nome do treinamento')).toHaveValue('Ergonomia');
    await user.click(screen.getByRole('button', { name: 'Próximo: Publicar →' }));
    const review = screen.getByRole('region', { name: 'Revisar e publicar' });
    expect(review).toBeVisible();
    expect(within(review).getByRole('heading', { name: 'Detalhes do treinamento' })).toBeVisible();
    expect(within(review).getByRole('heading', { name: 'Publicação no catálogo' })).toBeVisible();
    expect(within(review).getByText('Título').parentElement).toHaveTextContent('Ergonomia');
    expect(within(review).getByText('2 vídeos')).toBeVisible();
    expect(within(review).getByText('Ativada após os vídeos')).toBeVisible();
    expect(within(review).getByText('No catálogo')).toBeVisible();
    expect(api.updatePlatformCourse).not.toHaveBeenCalled();
  });

  it('offers only ready library videos when adding a video to a course', async () => {
    const user = userEvent.setup();
    const processing = { ...makeVideo('v-5', 'Ainda convertendo'), status: 'Processing' as const, hasSd480: false };
    const failed = { ...makeVideo('v-6', 'Conversão com falha'), status: 'Failed' as const, processingError: 'Arquivo inválido.' };
    const ready = makeVideo('v-7', 'Pronto para usar');
    vi.mocked(api.listPlatformLibraryVideos).mockResolvedValue([
      { video: opening, courseCount: 1 }, { video: processing, courseCount: 0 }, { video: failed, courseCount: 0 }, { video: ready, courseCount: 0 },
    ]);
    render(<PlatformCoursesPage />, '/platform/courses/c-2/edit');

    await user.click((await screen.findAllByRole('button', { name: 'Adicionar vídeo' }))[0]);
    const dialog = await screen.findByRole('dialog', { name: 'Adicionar vídeo' });
    const options = within(within(dialog).getByLabelText('Vincular da biblioteca')).getAllByRole('option').map(option => option.getAttribute('aria-label'));
    expect(options).toEqual(['Abertura', 'Pronto para usar']);
  });

  it('recovers from a media failure in the editor preview', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
    const video = await screen.findByLabelText('Prévia de Abertura');
    fireEvent.error(video);
    expect(screen.getByRole('alert')).toHaveTextContent('Não foi possível carregar o vídeo.');
    await user.click(screen.getByRole('button', { name: 'Tentar de novo' }));
    expect(screen.getByLabelText('Prévia de Abertura')).toHaveAttribute('src', '/videos/v-1');
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(api.updatePlatformCourse).not.toHaveBeenCalled();
  });
});
