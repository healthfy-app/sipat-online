import { describe, expect, it, vi } from 'vitest';
import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PlatformCoursesPage from './PlatformCoursesPage';
import * as api from '../api';
import { render, fire, preparePlatformCoursesTests } from '@/test/platformCoursesScene';

vi.mock('../api', async importOriginal => (await import('@/test/platformCoursesApiDouble')).platformCoursesApi(importOriginal));

preparePlatformCoursesTests();

describe('Platform course catalog', () => {
  it('opens the details popup, traps keyboard focus and restores the trigger on Escape', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />);
    const trigger = screen.getByRole('button', { name: 'Criar treinamento' });
    await user.click(trigger);

    const dialog = screen.getByRole('dialog', { name: 'Detalhes do treinamento' });
    expect(within(dialog).getByLabelText('Título (obrigatório)')).toHaveFocus();
    within(dialog).getByRole('button', { name: 'Fechar detalhes do treinamento' }).focus();
    await user.tab({ shift: true });
    expect(within(dialog).getByRole('button', { name: 'Criar' })).toHaveFocus();
    await user.tab();
    expect(within(dialog).getByRole('button', { name: 'Fechar detalhes do treinamento' })).toHaveFocus();
    await user.keyboard('{Escape}');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(trigger).toHaveFocus();
    expect(api.createPlatformCourse).not.toHaveBeenCalled();
  });

  it('cancels course creation without saving a draft', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />);
    await user.click(screen.getByRole('button', { name: 'Criar treinamento' }));
    await user.type(screen.getByLabelText('Título (obrigatório)'), 'Treinamento não salvo');
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(api.createPlatformCourse).not.toHaveBeenCalled();
    expect(screen.getByRole('button', { name: 'Criar treinamento' })).toHaveFocus();
  });

  it('prevents closing the popup while course creation is pending', async () => {
    const user = userEvent.setup();
    let finish!: (course: api.PlatformCourse) => void;
    vi.mocked(api.createPlatformCourse).mockReturnValue(new Promise(resolve => { finish = resolve; }));
    render(<PlatformCoursesPage />);
    await user.click(screen.getByRole('button', { name: 'Criar treinamento' }));
    await user.type(screen.getByLabelText('Título (obrigatório)'), 'Combate a incêndio');
    await user.click(screen.getByRole('button', { name: 'Criar' }));

    expect(screen.getByRole('button', { name: 'Cancelar' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Fechar detalhes do treinamento' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Salvando...' })).toBeDisabled();
    await user.keyboard('{Escape}');
    expect(screen.getByRole('dialog')).toBeVisible();
    finish(fire);
    // a new template opens on its days
    expect(await screen.findByText('Tela de dias aberta')).toBeVisible();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('creates a course with its cover and opens the focused content editor', async () => {
    const user = userEvent.setup();
    vi.mocked(api.createPlatformCourse).mockResolvedValue(fire);
    vi.mocked(api.setPlatformCourseCover).mockResolvedValue({ ...fire, coverUrl: '/new-cover.png' });
    render(<PlatformCoursesPage />);
    await user.click(screen.getByRole('button', { name: 'Criar treinamento' }));
    const photo = new File(['cover'], 'capa.png', { type: 'image/png' });
    await user.upload(screen.getByLabelText('Adicionar capa'), photo);
    expect(await screen.findByAltText('Prévia da capa do treinamento')).toHaveAttribute('src', 'blob:course-cover');
    await user.type(screen.getByLabelText('Título (obrigatório)'), 'Combate a incêndio');
    await user.type(screen.getByLabelText('Descrição'), 'Treinamento inicial');
    await user.click(screen.getByRole('button', { name: 'Criar' }));

    expect(api.createPlatformCourse).toHaveBeenCalledWith({
      title: 'Combate a incêndio', description: 'Treinamento inicial', gamificationEnabled: false,
    });

    expect(api.setPlatformCourseCover).toHaveBeenCalledWith('c-2', photo);
    expect(await screen.findByText('Tela de dias aberta')).toBeVisible();
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(screen.queryByLabelText('Nome do treinamento')).not.toBeInTheDocument();
    expect(screen.queryByLabelText('Título do vídeo')).not.toBeInTheDocument();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:course-cover');
  });

  it('shows creation errors inside the popup and preserves the entered title', async () => {
    const user = userEvent.setup();
    vi.mocked(api.createPlatformCourse).mockRejectedValue(new Error('Não foi possível criar o treinamento.'));
    render(<PlatformCoursesPage />);
    await user.click(screen.getByRole('button', { name: 'Criar treinamento' }));
    await user.type(screen.getByLabelText('Título (obrigatório)'), 'Segurança');
    await user.click(screen.getByRole('button', { name: 'Criar' }));

    const dialog = screen.getByRole('dialog', { name: 'Detalhes do treinamento' });
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('Não foi possível criar o treinamento.');
    expect(within(dialog).getByLabelText('Título (obrigatório)')).toHaveValue('Segurança');
    expect(within(dialog).getByRole('button', { name: 'Criar' })).toBeEnabled();
  });

  it('retries a failed cover upload without creating a duplicate course', async () => {
    const user = userEvent.setup();
    vi.mocked(api.createPlatformCourse).mockResolvedValue(fire);
    vi.mocked(api.setPlatformCourseCover)
      .mockRejectedValueOnce(new Error('Falha no envio.'))
      .mockResolvedValueOnce({ ...fire, coverUrl: '/cover.png' });
    render(<PlatformCoursesPage />);
    await user.click(screen.getByRole('button', { name: 'Criar treinamento' }));
    await user.upload(screen.getByLabelText('Adicionar capa'), new File(['cover'], 'capa.png', { type: 'image/png' }));
    await user.type(screen.getByLabelText('Título (obrigatório)'), 'Combate a incêndio');
    await user.click(screen.getByRole('button', { name: 'Criar' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('O treinamento foi criado, mas não foi possível salvar a capa.');
    await user.click(screen.getByRole('button', { name: 'Tentar salvar capa' }));

    expect(await screen.findByText('Tela de dias aberta')).toBeVisible();
    expect(api.createPlatformCourse).toHaveBeenCalledOnce();
    expect(api.setPlatformCourseCover).toHaveBeenCalledTimes(2);
  });

  it('rejects a cover larger than two megabytes before uploading', async () => {
    const user = userEvent.setup();
    render(<PlatformCoursesPage />);
    await user.click(screen.getByRole('button', { name: 'Criar treinamento' }));
    await user.upload(screen.getByLabelText('Adicionar capa'),
      new File([new Uint8Array(2 * 1024 * 1024 + 1)], 'grande.png', { type: 'image/png' }));

    expect(screen.getByRole('alert')).toHaveTextContent('Escolha uma imagem PNG, JPEG ou WebP de até 2 MB.');
    expect(screen.queryByAltText('Prévia da capa do treinamento')).not.toBeInTheDocument();
    expect(api.setPlatformCourseCover).not.toHaveBeenCalled();
  });

  it('can enable gamification during course creation', async () => {
    const user = userEvent.setup();
    vi.mocked(api.createPlatformCourse).mockResolvedValue(fire);
    render(<PlatformCoursesPage />);
    await user.click(screen.getByRole('button', { name: 'Criar treinamento' }));
    await user.type(screen.getByLabelText('Título (obrigatório)'), 'Novo treinamento');
    await user.click(screen.getByLabelText('Gamificação após os vídeos'));
    await user.click(screen.getByRole('button', { name: 'Criar' }));
    expect(api.createPlatformCourse).toHaveBeenCalledWith({
      title: 'Novo treinamento', description: null, gamificationEnabled: true,
    });
  });
});
