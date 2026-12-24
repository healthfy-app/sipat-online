import { describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PlatformCoursesPage from './PlatformCoursesPage';
import * as api from '../api';
import { render, makeVideo, opening, closing, memoryModule, ergonomics, fire, preparePlatformCoursesTests } from '@/test/platformCoursesScene';

vi.mock('../api', async importOriginal => (await import('@/test/platformCoursesApiDouble')).platformCoursesApi(importOriginal));

preparePlatformCoursesTests();

describe('Platform course catalog', () => {
  describe('extras (YouTube and Vimeo)', () => {
    const extra: api.PlatformCourseVideo = {
      ...makeVideo('v-9', 'Dicas de postura'), provider: 'YouTube', externalId: 'dQw4w9WgXcQ',
      fileUrl: '', durationMilliseconds: 0, contentType: 'video/external',
    };

    async function openAddVideo(user: ReturnType<typeof userEvent.setup>) {
      render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
      await user.click((await screen.findAllByRole('button', { name: 'Novo vídeo' }))[0]);
      return screen.findByRole('dialog', { name: 'Adicionar vídeo' });
    }

    it('swaps the library for the link form when YouTube is chosen', async () => {
      const user = userEvent.setup();
      vi.mocked(api.listPlatformLibraryVideos).mockResolvedValue([{ video: opening, courseCount: 1 }, { video: closing, courseCount: 1 }, { video: makeVideo('v-7', 'Pronto'), courseCount: 0 }]);
      const dialog = await openAddVideo(user);
      expect(within(dialog).getByRole('button', { name: 'Nosso vídeo' })).toHaveAttribute('aria-pressed', 'true');
      expect(within(dialog).getByLabelText('Vincular da biblioteca')).toBeVisible();

      await user.click(within(dialog).getByRole('button', { name: 'YouTube' }));

      expect(within(dialog).getByLabelText('Link do vídeo')).toBeVisible();
      expect(within(dialog).getByLabelText('Título')).toBeVisible();
      expect(within(dialog).getByLabelText('Duração (min)')).toBeVisible();
      expect(within(dialog).queryByLabelText('Vincular da biblioteca')).not.toBeInTheDocument();
      expect(within(dialog).getByText('Conta no progresso e no certificado: o participante assiste em sequência, sem pular.')).toBeVisible();
    });

    it('keeps Adicionar disabled while the link does not parse and previews it once it does', async () => {
      const user = userEvent.setup();
      const dialog = await openAddVideo(user);
      await user.click(within(dialog).getByRole('button', { name: 'YouTube' }));
      await user.type(within(dialog).getByLabelText('Título'), 'Dicas de postura');
      await user.type(within(dialog).getByLabelText('Link do vídeo'), 'https://example.com/abc');
      expect(within(dialog).getByRole('button', { name: 'Adicionar' })).toBeDisabled();
      expect(dialog.querySelector('iframe')).toBeNull();

      await user.clear(within(dialog).getByLabelText('Link do vídeo'));
      await user.type(within(dialog).getByLabelText('Link do vídeo'), 'https://youtu.be/dQw4w9WgXcQ');
      await user.type(within(dialog).getByLabelText('Duração (min)'), '10');
      expect(within(dialog).getByRole('button', { name: 'Adicionar' })).toBeEnabled();
      expect(dialog.querySelector('iframe')).toHaveAttribute('src', expect.stringContaining('/embed/dQw4w9WgXcQ'));
      expect(within(dialog).getByText(/Não abriu\?/)).toBeVisible();
    });

    it('creates the external video and links it to the Treinamento', async () => {
      const user = userEvent.setup();
      vi.mocked(api.createExternalPlatformVideo).mockResolvedValue(extra);
      vi.mocked(api.setPlatformCourseStructure).mockResolvedValue({ ...ergonomics, videos: [opening, closing, extra] });
      const dialog = await openAddVideo(user);
      await user.click(within(dialog).getByRole('button', { name: 'YouTube' }));
      await user.type(within(dialog).getByLabelText('Link do vídeo'), 'https://youtu.be/dQw4w9WgXcQ');
      await user.type(within(dialog).getByLabelText('Título'), 'Dicas de postura');
      await user.type(within(dialog).getByLabelText('Duração (min)'), '10');
      await user.click(within(dialog).getByRole('button', { name: 'Adicionar' }));

      await waitFor(() => expect(api.createExternalPlatformVideo).toHaveBeenCalledWith({
        provider: 'YouTube', url: 'https://youtu.be/dQw4w9WgXcQ', title: 'Dicas de postura', durationMilliseconds: 600000,
      }));
      await waitFor(() => expect(api.setPlatformCourseStructure).toHaveBeenCalledWith('c-1', [
        expect.objectContaining({ videos: [{ videoId: 'v-1', title: null }, { videoId: 'v-2', title: null }, { videoId: 'v-9', title: null }] }),
      ]));
    });

    it('creates the external video once when submitted twice in the same tick', async () => {
      const user = userEvent.setup();
      vi.mocked(api.createExternalPlatformVideo).mockReturnValue(new Promise(() => {}));
      const dialog = await openAddVideo(user);
      await user.click(within(dialog).getByRole('button', { name: 'YouTube' }));
      await user.type(within(dialog).getByLabelText('Link do vídeo'), 'https://youtu.be/dQw4w9WgXcQ');
      await user.type(within(dialog).getByLabelText('Título'), 'Dicas');
      await user.type(within(dialog).getByLabelText('Duração (min)'), '10');
      const form = within(dialog).getByLabelText('Título').closest('form') as HTMLFormElement;
      fireEvent.submit(form);
      fireEvent.submit(form);
      expect(api.createExternalPlatformVideo).toHaveBeenCalledTimes(1);
      await waitFor(() => expect(within(dialog).getByRole('button', { name: 'YouTube' })).toBeDisabled());
    });

    it('does not let an Treinamento with only an extra pass the video checklist or publish', async () => {
      const user = userEvent.setup();
      vi.mocked(api.listPlatformCourses).mockResolvedValue([{ ...ergonomics, status: 'Draft', videos: [extra] }, fire]);
      render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
      await user.click(await screen.findByRole('button', { name: 'Publicar' }));
      expect(screen.getByText('Adicione ao menos um vídeo antes de publicar.')).toBeVisible();
      expect(screen.getByRole('button', { name: 'Publicar agora' })).toBeDisabled();
      expect(api.updatePlatformCourse).not.toHaveBeenCalled();
    });

    it('lets an Treinamento with a house video and an extra pass the checklist as before', async () => {
      const user = userEvent.setup();
      vi.mocked(api.listPlatformCourses).mockResolvedValue([{ ...ergonomics, status: 'Draft', videos: [opening, extra] }, fire]);
      render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
      await user.click(await screen.findByRole('button', { name: 'Publicar' }));
      expect(screen.queryByText('Adicione ao menos um vídeo antes de publicar.')).not.toBeInTheDocument();
      expect(screen.getByRole('button', { name: 'Publicar agora' })).toBeEnabled();
    });

    it('sends whole minutes as milliseconds', async () => {
      const user = userEvent.setup();
      vi.mocked(api.createExternalPlatformVideo).mockResolvedValue({ ...extra, provider: 'Vimeo', externalId: '123456789' });
      vi.mocked(api.setPlatformCourseStructure).mockResolvedValue(ergonomics);
      const dialog = await openAddVideo(user);
      await user.click(within(dialog).getByRole('button', { name: 'Vimeo' }));
      await user.type(within(dialog).getByLabelText('Link do vídeo'), 'https://vimeo.com/123456789');
      await user.type(within(dialog).getByLabelText('Título'), 'Ergonomia no escritório');
      await user.type(within(dialog).getByLabelText('Duração (min)'), '12');
      await user.click(within(dialog).getByRole('button', { name: 'Adicionar' }));

      await waitFor(() => expect(api.createExternalPlatformVideo).toHaveBeenCalledWith({
        provider: 'Vimeo', url: 'https://vimeo.com/123456789', title: 'Ergonomia no escritório', durationMilliseconds: 720000,
      }));
    });

    it('shows the server refusal under the link field and does not link anything', async () => {
      const user = userEvent.setup();
      vi.mocked(api.createExternalPlatformVideo).mockRejectedValue(new Error('Esse vídeo não permite incorporação.'));
      const dialog = await openAddVideo(user);
      await user.click(within(dialog).getByRole('button', { name: 'YouTube' }));
      await user.type(within(dialog).getByLabelText('Link do vídeo'), 'https://youtu.be/dQw4w9WgXcQ');
      await user.type(within(dialog).getByLabelText('Título'), 'Dicas');
      await user.type(within(dialog).getByLabelText('Duração (min)'), '10');
      await user.click(within(dialog).getByRole('button', { name: 'Adicionar' }));

      expect(await within(dialog).findByText('Esse vídeo não permite incorporação.')).toBeVisible();
      expect(api.setPlatformCourseStructure).not.toHaveBeenCalled();
    });

    it('marks an extra in the outline, previews it in the provider frame and hides the question controls', async () => {
      const user = userEvent.setup();
      vi.mocked(api.listPlatformCourses).mockResolvedValue([{ ...ergonomics, videos: [opening, extra] }, fire]);
      render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');

      const outline = await screen.findByRole('list', { name: /^Vídeos de / });
      expect(within(outline).getAllByText('Extra')).toHaveLength(1);
      expect(within(outline).getByText('YouTube')).toBeVisible();

      await user.click(screen.getByLabelText('Título do vídeo 2'));
      expect(document.querySelector('iframe')).toHaveAttribute('src', expect.stringContaining('/embed/dQw4w9WgXcQ'));
      const bar = screen.getByRole('group', { name: 'Item selecionado' });
      expect(within(bar).queryByRole('button', { name: 'Jogo no meio do vídeo' })).not.toBeInTheDocument();
      expect(within(bar).getByText('Vídeo extra: sem duração, não conta no progresso nem no certificado.')).toBeVisible();
    });

    it('offers a game in the middle of the video only for house videos', async () => {
      const user = userEvent.setup();
      vi.mocked(api.listGameModules).mockResolvedValue([memoryModule]);
      vi.mocked(api.listPlatformCourses).mockResolvedValue([{ ...ergonomics, videos: [opening, extra] }, fire]);
      render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');

      const bar = await screen.findByRole('group', { name: 'Item selecionado' });
      expect(within(bar).getByRole('button', { name: 'Jogo no meio do vídeo' })).toBeEnabled();
      await user.click(screen.getByLabelText('Título do vídeo 2'));
      expect(within(bar).queryByRole('button', { name: 'Jogo no meio do vídeo' })).not.toBeInTheDocument();
    });

    it('counts only house videos in the summary and appends the extras', async () => {
      vi.mocked(api.listPlatformCourses).mockResolvedValue([{ ...ergonomics, videos: [opening, closing, extra] }, fire]);
      render(<PlatformCoursesPage />);
      expect(await screen.findByText('2 vídeos · 3 min + 1 extra')).toBeVisible();
    });
  });
});
