import { describe, expect, it, vi } from 'vitest';
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PlatformCoursesPage from './PlatformCoursesPage';
import * as api from '../api';
import { render, ergonomics, fire, preparePlatformCoursesTests } from '@/test/platformCoursesScene';

vi.mock('../api', async importOriginal => (await import('@/test/platformCoursesApiDouble')).platformCoursesApi(importOriginal));

preparePlatformCoursesTests();

describe('Platform course catalog', () => {
  it('shows two choices only when the catalog is empty', async () => {
    vi.mocked(api.listPlatformCourses).mockResolvedValue([]);
    render(<PlatformCoursesPage />);

    const choices = await screen.findByRole('region', { name: 'Como deseja começar?' });
    expect(within(choices).getAllByRole('button')).toHaveLength(2);
    expect(within(choices).getByRole('button', { name: /Tenho um treinamento já existente/ })).toBeVisible();
    expect(within(choices).getByRole('button', { name: /Quero criar um treinamento/ })).toBeVisible();
    await waitFor(() => expect(api.listPlatformCourses).toHaveBeenCalledOnce());
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Ergonomia' })).not.toBeInTheDocument();
    expect(screen.queryByRole('tablist')).not.toBeInTheDocument();
  });

  it('shows catalog load errors without empty choices and allows a retry', async () => {
    const user = userEvent.setup();
    vi.mocked(api.listPlatformCourses)
      .mockRejectedValueOnce(new Error('Catálogo indisponível.'))
      .mockResolvedValueOnce([ergonomics, fire]);
    render(<PlatformCoursesPage />);
    await screen.findByRole('alert');
    expect(screen.queryByRole('region', { name: 'Como deseja começar?' })).not.toBeInTheDocument();
    expect(screen.getByRole('alert')).toHaveTextContent('Catálogo indisponível.');
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));

    expect(await screen.findByRole('link', { name: 'Abrir Ergonomia' })).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(api.listPlatformCourses).toHaveBeenCalledTimes(2);
  });

  it('filters catalog records by category', async () => {
    const user = userEvent.setup();
    vi.mocked(api.listPlatformCourses).mockResolvedValue([
      { ...ergonomics, categoryId: 'cat-food' },
      { ...fire, categoryId: 'cat-safe' },
    ]);
    render(<PlatformCoursesPage />);
    expect(await screen.findByRole('link', { name: 'Abrir Ergonomia' })).toBeVisible();
    expect(screen.getByRole('link', { name: 'Abrir Combate a incêndio' })).toBeVisible();

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Filtrar por categoria' }), 'cat-food');
    expect(screen.getByRole('link', { name: 'Abrir Ergonomia' })).toBeVisible();
    expect(screen.queryByRole('link', { name: 'Abrir Combate a incêndio' })).not.toBeInTheDocument();

    await user.selectOptions(screen.getByRole('combobox', { name: 'Filtrar por categoria' }), 'cat-safe');
    expect(screen.queryByRole('link', { name: 'Abrir Ergonomia' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Abrir Combate a incêndio' })).toBeVisible();
  });

  it('starts each tab with its own empty search', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />);
    await screen.findByRole('heading', { name: 'Ergonomia' });
    await user.type(screen.getByLabelText('Buscar treinamento'), 'Enc');

    await user.click(screen.getByRole('tab', { name: /Jogos e perguntas/ }));
    // what was typed for the trainings does not hide the games
    expect(screen.getByLabelText('Buscar jogo')).toHaveValue('');

    await user.click(screen.getByRole('tab', { name: /Treinamentos/ }));
    expect(screen.getByLabelText('Buscar treinamento')).toHaveValue('');
  });

  it('opens the library on the tab and filters it was left with, the search empty', async () => {
    const user = userEvent.setup();
    const first = render(<PlatformCoursesPage />);
    await screen.findByRole('heading', { name: 'Ergonomia' });
    await user.type(screen.getByLabelText('Buscar treinamento'), 'incêndio');
    await user.selectOptions(screen.getByLabelText('Filtrar por categoria'), 'cat-safe');
    first.unmount();

    render(<PlatformCoursesPage />);
    expect(await screen.findByLabelText('Buscar treinamento')).toHaveValue('');
    expect(screen.getByLabelText('Filtrar por categoria')).toHaveValue('cat-safe');
  });

  it('does not repeat in the header the numbers the tabs already show', async () => {
    render(<PlatformCoursesPage />);
    await screen.findByRole('heading', { name: 'Ergonomia' });
    expect(screen.queryByRole('list', { name: 'Resumo do acervo' })).not.toBeInTheDocument();
    expect(screen.getByRole('tab', { name: /Treinamentos/ })).toHaveTextContent('2');
  });

  it('filters courses by name and status', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />);

    await screen.findByRole('heading', { name: 'Ergonomia' });
    await user.type(screen.getByLabelText('Buscar treinamento'), 'incêndio');
    expect(screen.queryByRole('heading', { name: 'Ergonomia' })).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Combate a incêndio' })).toBeInTheDocument();

    await user.clear(screen.getByLabelText('Buscar treinamento'));
    await user.selectOptions(screen.getByLabelText('Fase'), 'published');
    expect(screen.getByRole('heading', { name: 'Ergonomia' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Combate a incêndio' })).not.toBeInTheDocument();
  });

  it('shows existing courses directly without opening a popup', async () => {
    render(<PlatformCoursesPage />);
    expect(await screen.findByRole('heading', { name: 'Conteúdos', level: 1 })).toBeVisible();
    expect(screen.queryByRole('tab', { name: /Vídeos/ })).not.toBeInTheDocument();
    expect(screen.getByText('2 treinamentos, entre templates e os das empresas')).toBeVisible();
    expect(await screen.findByRole('link', { name: 'Abrir Ergonomia' })).toBeVisible();
    expect(screen.getByRole('link', { name: 'Abrir Combate a incêndio' })).toBeVisible();
    expect(screen.getByText('2 vídeos · 3 min')).toBeVisible();
    expect(screen.queryByText('Postura')).not.toBeInTheDocument();
    expect(await screen.findByRole('combobox', { name: 'Filtrar por categoria' })).toHaveValue('all');
    expect(screen.queryByRole('region', { name: 'Como deseja começar?' })).not.toBeInTheDocument();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('does not show empty choices while loading', () => {
    vi.mocked(api.listPlatformCourses).mockReturnValue(new Promise(() => {}));
    render(<PlatformCoursesPage />);
    expect(screen.getByRole('status')).toHaveTextContent('Carregando catálogo');
    expect(screen.queryByRole('region', { name: 'Como deseja começar?' })).not.toBeInTheDocument();
  });

  it('distinguishes a filtered empty result from an empty catalog', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />);
    await user.type(await screen.findByLabelText('Buscar treinamento'), 'inexistente');
    expect(screen.getByText('Nenhum treinamento corresponde aos filtros.')).toBeVisible();
    expect(screen.queryByRole('region', { name: 'Como deseja começar?' })).not.toBeInTheDocument();
    await user.clear(screen.getByLabelText('Buscar treinamento'));
    expect(screen.getByRole('link', { name: 'Abrir Ergonomia' })).toBeVisible();
  });

  it('shows missing course rather than the empty catalog', async () => {
    render(<PlatformCoursesPage />, '/platform/courses/missing/edit');
    expect(await screen.findByText('Treinamento não encontrado.')).toBeVisible();
    expect(screen.queryByRole('region', { name: 'Como deseja começar?' })).not.toBeInTheDocument();
  });
});
