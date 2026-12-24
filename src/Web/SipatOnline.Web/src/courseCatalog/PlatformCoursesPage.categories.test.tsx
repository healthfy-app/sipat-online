import { describe, expect, it, vi } from 'vitest';
import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PlatformCoursesPage from './PlatformCoursesPage';
import * as api from '../api';
import { render, fire, preparePlatformCoursesTests } from '@/test/platformCoursesScene';

vi.mock('../api', async importOriginal => (await import('@/test/platformCoursesApiDouble')).platformCoursesApi(importOriginal));

preparePlatformCoursesTests();

describe('Platform course catalog', () => {
  it('creates a course inside the chosen category', async () => {
    const user = userEvent.setup();
    vi.mocked(api.createPlatformCourse).mockResolvedValue(fire);
    render(<PlatformCoursesPage />);
    await user.click(screen.getByRole('button', { name: 'Criar treinamento' }));
    await user.selectOptions(await screen.findByLabelText('Categoria'), 'cat-food');
    await user.type(screen.getByLabelText('Título (obrigatório)'), 'Qualidade do sono');
    await user.click(screen.getByRole('button', { name: 'Criar' }));

    expect(api.createPlatformCourse).toHaveBeenCalledWith({
      title: 'Qualidade do sono', description: null, gamificationEnabled: false,
    });
    expect(api.setCourseCategory).toHaveBeenCalledWith('c-2', 'cat-food');
  });

  it('creates a new category right from the subject form, without leaving it', async () => {
    const user = userEvent.setup();
    vi.mocked(api.createCourseCategory).mockResolvedValue({ id: 'cat-new', name: 'Ergonomia', courseCount: 0 });
    vi.mocked(api.createPlatformCourse).mockResolvedValue(fire);
    render(<PlatformCoursesPage />);
    await user.click(screen.getByRole('button', { name: 'Criar treinamento' }));
    await user.selectOptions(await screen.findByLabelText('Categoria'), '__create__');
    await user.type(screen.getByLabelText('Nome da nova categoria'), 'Ergonomia{Enter}');

    expect(api.createCourseCategory).toHaveBeenCalledWith('Ergonomia');
    expect(await screen.findByRole('option', { name: 'Ergonomia' })).toBeInTheDocument();
    expect(screen.getByLabelText('Categoria')).toHaveValue('cat-new');
  });

  it('manages the categories in a dialog over the library: rename and delete', async () => {
    const user = userEvent.setup();
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    render(<PlatformCoursesPage />);
    await user.click(await screen.findByRole('button', { name: 'Gerenciar categorias' }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByText('Alimentação')).toBeVisible();

    await user.click(within(dialog).getByRole('button', { name: 'Renomear Alimentação' }));
    const field = within(dialog).getByLabelText('Novo nome de Alimentação');
    await user.clear(field);
    await user.type(field, 'Nutrição');
    await user.click(within(dialog).getByRole('button', { name: 'Salvar nome' }));
    expect(api.renameCourseCategory).toHaveBeenCalledWith('cat-food', 'Nutrição');

    await user.click(within(dialog).getByRole('button', { name: 'Excluir Segurança no trabalho' }));
    // the dialog asks in its own row: nothing is deleted before the answer
    expect(api.deleteCourseCategory).not.toHaveBeenCalled();
    await user.click(within(dialog).getByRole('button', { name: 'Excluir' }));
    expect(api.deleteCourseCategory).toHaveBeenCalledWith('cat-safe');
  });

  it('deletes a theme only after asking', async () => {
    const user = userEvent.setup();
    vi.mocked(api.deletePlatformCourse).mockResolvedValue(undefined);
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    render(<PlatformCoursesPage />);

    await user.click(await screen.findByRole('button', { name: 'Mais ações de Ergonomia' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Excluir' }));
    expect(api.deletePlatformCourse).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: 'Mais ações de Ergonomia' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Excluir' }));
    expect(api.deletePlatformCourse).toHaveBeenCalledWith('c-1');
    expect(await screen.findByText('O treinamento "Ergonomia" foi excluído.')).toBeVisible();
    confirm.mockRestore();
  });
});
