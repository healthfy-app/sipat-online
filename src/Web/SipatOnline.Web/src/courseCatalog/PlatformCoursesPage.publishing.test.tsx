import { describe, expect, it, vi } from 'vitest';
import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PlatformCoursesPage from './PlatformCoursesPage';
import * as api from '../api';
import { render, ergonomics, preparePlatformCoursesTests } from '@/test/platformCoursesScene';

vi.mock('../api', async importOriginal => (await import('@/test/platformCoursesApiDouble')).platformCoursesApi(importOriginal));

preparePlatformCoursesTests();

describe('Platform course catalog', () => {
  it('keeps unsaved settings on failure and asks before leaving', async () => {
    const user = userEvent.setup();
    vi.mocked(api.updatePlatformCourse).mockRejectedValue(new Error('Falha ao salvar.'));
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
    await user.click(await screen.findByRole('button', { name: 'Configurar' }));
    await user.clear(screen.getByLabelText('Nome do treinamento'));
    await user.type(screen.getByLabelText('Nome do treinamento'), 'Ergonomia revisada');
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Falha ao salvar.');
    expect(screen.getByLabelText('Nome do treinamento')).toHaveValue('Ergonomia revisada');
    expect(screen.getByText('Alterações não salvas')).toBeVisible();
    await user.click(screen.getByRole('button', { name: '← Voltar ao conteúdo' }));
    expect(confirm).toHaveBeenCalledOnce();
    expect(screen.getByLabelText('Nome do treinamento')).toBeVisible();
    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: '← Voltar ao conteúdo' }));
    expect(await screen.findByRole('link', { name: 'Abrir Ergonomia' })).toBeVisible();
    confirm.mockRestore();
  });

  it('publishes the reviewed settings only on explicit publication and reloads them', async () => {
    const user = userEvent.setup();
    const draft = { ...ergonomics, status: 'Draft' as const };
    vi.mocked(api.listPlatformCourses).mockResolvedValue([draft]);
    vi.mocked(api.updatePlatformCourse).mockImplementation(async (_id, request) => {
      const saved = { ...ergonomics, ...request };
      vi.mocked(api.listPlatformCourses).mockResolvedValue([saved]);
      return saved;
    });
    const view = render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
    await user.click(await screen.findByRole('button', { name: 'Configurar' }));
    await user.clear(screen.getByLabelText('Nome do treinamento'));
    await user.type(screen.getByLabelText('Nome do treinamento'), 'Revisado');
    await user.click(screen.getByLabelText(/Gamificação após os vídeos/));
    await user.click(screen.getByRole('button', { name: 'Publicar' }));
    expect(api.updatePlatformCourse).not.toHaveBeenCalled();
    await user.click(screen.getByRole('button', { name: 'Publicar agora' }));
    await waitFor(() => expect(api.updatePlatformCourse).toHaveBeenCalledWith('c-1', {
      title: 'Revisado', description: 'Postura', status: 'Published', gamificationEnabled: false, gameType: 'Quiz',
    }));
    // the status and the publish button both say Publicado once nothing is pending
    expect((await screen.findAllByText('Publicado'))[0]).toBeVisible();
    view.unmount();
    render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
    await user.click(await screen.findByRole('button', { name: 'Configurar' }));
    expect(screen.getByLabelText('Nome do treinamento')).toHaveValue('Revisado');
    expect(screen.getByLabelText(/Gamificação após os vídeos/)).not.toBeChecked();
  });

  it('blocks publishing a course without videos', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />, '/platform/courses/c-2/edit');
    await user.click(await screen.findByRole('button', { name: 'Publicar' }));
    expect(screen.getByText('Adicione ao menos um vídeo antes de publicar.')).toBeVisible();
    expect(screen.getByRole('button', { name: 'Publicar agora' })).toBeDisabled();
    expect(api.updatePlatformCourse).not.toHaveBeenCalled();
  });

  it('protects browser reload only while settings are unsaved', async () => {
    const user = userEvent.setup();
    vi.mocked(api.updatePlatformCourse).mockResolvedValue({ ...ergonomics, title: 'Revisado' });
    render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
    await user.click(await screen.findByRole('button', { name: 'Configurar' }));
    const clean = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(clean);
    expect(clean.defaultPrevented).toBe(false);
    await user.clear(screen.getByLabelText('Nome do treinamento'));
    await user.type(screen.getByLabelText('Nome do treinamento'), 'Revisado');
    const dirty = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(dirty);
    expect(dirty.defaultPrevented).toBe(true);
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(await screen.findByText('Salvo')).toBeVisible();
    expect(screen.getByRole('button', { name: 'Salvar' })).toBeDisabled();
    const saved = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(saved);
    expect(saved.defaultPrevented).toBe(false);
  });

  it('rejects a whitespace title without sending an update', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
    await user.click(await screen.findByRole('button', { name: 'Configurar' }));
    await user.clear(screen.getByLabelText('Nome do treinamento'));
    await user.type(screen.getByLabelText('Nome do treinamento'), '   ');
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(screen.getByRole('alert')).toHaveTextContent('Informe o nome do treinamento antes de salvar.');
    expect(api.updatePlatformCourse).not.toHaveBeenCalled();
  });

  it('uses the saved server values and allows retry when refreshing after a save fails', async () => {
    const user = userEvent.setup();
    vi.mocked(api.updatePlatformCourse).mockResolvedValue({ ...ergonomics, title: 'Revisado' });
    render(<PlatformCoursesPage />, '/platform/courses/c-1/edit');
    await user.click(await screen.findByRole('button', { name: 'Configurar' }));
    await user.clear(screen.getByLabelText('Nome do treinamento'));
    await user.type(screen.getByLabelText('Nome do treinamento'), ' Revisado ');
    vi.mocked(api.listPlatformCourses).mockRejectedValueOnce(new Error('Falha ao atualizar catálogo.'));
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Falha ao atualizar catálogo.');
    expect(screen.getByLabelText('Nome do treinamento')).toHaveValue('Revisado');
    expect(screen.queryByText('As alterações do treinamento foram salvas.')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Salvar alterações' })).toBeEnabled();
    await user.click(screen.getByRole('button', { name: 'Salvar alterações' }));
    expect(await screen.findByRole('status')).toHaveTextContent('As alterações do treinamento foram salvas.');
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
