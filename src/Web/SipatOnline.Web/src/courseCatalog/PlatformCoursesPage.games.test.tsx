import { describe, expect, it, vi } from 'vitest';
import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PlatformCoursesPage from './PlatformCoursesPage';
import * as api from '../api';
import { render, memoryModule, ergonomics, fire, preparePlatformCoursesTests } from '@/test/platformCoursesScene';

vi.mock('../api', async importOriginal => (await import('@/test/platformCoursesApiDouble')).platformCoursesApi(importOriginal));

preparePlatformCoursesTests();

describe('Platform course catalog', () => {
  it('creates a game from the games tab dialog', async () => {
    const user = userEvent.setup();
    vi.mocked(api.createGameModule).mockResolvedValue(memoryModule);
    render(<PlatformCoursesPage />);

    await user.click(await screen.findByRole('tab', { name: /Jogos e perguntas/ }));
    await user.click(screen.getByRole('button', { name: 'Novo jogo' }));
    const dialog = screen.getByRole('dialog', { name: 'Novo jogo' });
    await user.click(within(dialog).getByRole('button', { name: 'Quiz' }));
    await user.type(within(dialog).getByLabelText('Nome do jogo'), 'Quiz de EPI');
    await user.type(within(dialog).getByLabelText('Texto da pergunta 1'), 'Qual EPI protege a cabeça?');
    await user.type(within(dialog).getByLabelText('Alternativas da pergunta 1'), 'Capacete{Enter}Luva');
    await user.click(within(dialog).getByRole('button', { name: 'Criar jogo' }));

    expect(api.createGameModule).toHaveBeenCalledWith({
      title: 'Quiz de EPI',
      gameType: 'Quiz',
      questions: [{ text: 'Qual EPI protege a cabeça?', options: ['Capacete', 'Luva'], correctIndex: 0 }],
      content: null,
      countsForRanking: false,
      difficulty: 'Medium',
    });
    expect(await screen.findByRole('status')).toHaveTextContent('O jogo "Quiz de EPI" foi criado.');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });

  it('asks before removing a game that courses use', async () => {
    const user = userEvent.setup();
    vi.mocked(api.listGameModules).mockResolvedValue([{ ...memoryModule, usageCount: 2 }]);
    vi.mocked(api.deleteGameModule).mockResolvedValue(undefined);
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    render(<PlatformCoursesPage />);

    await user.click(await screen.findByRole('tab', { name: /Jogos e perguntas/ }));
    await user.click(screen.getByRole('button', { name: /^Jogo da memória/ }));
    await user.click(screen.getByRole('button', { name: `Mais ações do jogo ${memoryModule.title}` }));
    await user.click(await screen.findByRole('menuitem', { name: `Remover jogo ${memoryModule.title}` }));
    expect(confirm).toHaveBeenCalledWith(expect.stringContaining('2 treinamentos'));
    expect(api.deleteGameModule).not.toHaveBeenCalled();

    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: `Mais ações do jogo ${memoryModule.title}` }));
    await user.click(await screen.findByRole('menuitem', { name: `Remover jogo ${memoryModule.title}` }));
    expect(api.deleteGameModule).toHaveBeenCalledWith('g-1');
    confirm.mockRestore();
  });

  it('opens the trainings a game is in and who played it, of every company', async () => {
    const user = userEvent.setup();
    vi.mocked(api.listGameModules).mockResolvedValue([{ ...memoryModule, usageCount: 2 }]);
    vi.mocked(api.getLibraryGameMetrics).mockResolvedValue([{ id: memoryModule.id, players: 1, averageStars: 3, likes: 0, dislikes: 0 }]);
    vi.mocked(api.listTrainingsWithGame).mockResolvedValue({ items: [{ id: 'c-1', title: 'SIPAT 2026', sipatEventId: null, companyId: null, company: null, startsAt: null, endsAt: null }], totalCount: 1 });
    vi.mocked(api.listLibraryGamePlayers).mockResolvedValue({
      items: [{ id: 'p-1', person: 'Ana Lima', login: 'ana', companyId: 'e-1', company: 'Aurora', stars: 3, points: 90, playedAt: '2026-12-08T12:00:00Z' }], totalCount: 1,
    });
    render(<PlatformCoursesPage />);
    await user.click(await screen.findByRole('tab', { name: /Jogos e perguntas/ }));
    await user.click(screen.getByRole('button', { name: /^Jogo da memória/ }));

    await user.click(screen.getByRole('button', { name: 'usado 2×' }));
    expect(await screen.findByText('SIPAT 2026')).toBeVisible();
    expect(screen.getByText('Modelo da operação')).toBeVisible();
    await user.click(screen.getByRole('button', { name: /^Fechar/ }));
    await user.click(await screen.findByRole('button', { name: '1 pessoa jogou' }));
    expect(await screen.findByRole('button', { name: /^Ana Lima/ })).toBeVisible();
    expect(screen.getByText(/Aurora/)).toBeVisible();
    expect(api.listLibraryGamePlayers).toHaveBeenLastCalledWith(memoryModule.id, expect.objectContaining({ sort: 'points', descending: true }));
  });

  it('adds a game at the end of a título, from beside "Novo vídeo"', async () => {
    const user = userEvent.setup();
    vi.mocked(api.listGameModules).mockResolvedValue([memoryModule]);
    vi.mocked(api.setPlatformCourseModules).mockResolvedValue(ergonomics);
    render(<PlatformCoursesPage />);
    await user.click(await screen.findByRole('button', { name: 'Editar treinamento: Ergonomia' }));

    // the kind comes first, then the game; it goes after the last video of the título, and the arrows take it from there
    await user.click(within(screen.getByRole('region', { name: 'Vídeos do treinamento' })).getByRole('button', { name: 'Novo jogo' }));
    const dialog = await screen.findByRole('dialog', { name: 'Adicionar jogo' });
    await user.click(within(dialog).getByRole('button', { name: /^Jogo da memória/ }));
    await user.click(within(dialog).getByRole('button', { name: `Adicionar ${memoryModule.title}` }));

    expect(api.setPlatformCourseModules).toHaveBeenCalledWith('c-1', [
      ...ergonomics.modules,
      { moduleId: memoryModule.id, afterVideoCount: 2 },
    ]);
  });

  it('creates a game right inside the activity dialog and puts it in the sequence', async () => {
    const user = userEvent.setup();
    const created = { ...memoryModule, id: 'm-new', title: 'Quiz de postura' };
    vi.mocked(api.createGameModule).mockResolvedValue(created);
    vi.mocked(api.setPlatformCourseModules).mockResolvedValue(ergonomics);
    render(<PlatformCoursesPage />);
    await user.click(await screen.findByRole('button', { name: 'Editar treinamento: Ergonomia' }));

    await user.click(within(screen.getByRole('region', { name: 'Vídeos do treinamento' })).getByRole('button', { name: 'Novo jogo' }));
    const picker = await screen.findByRole('dialog', { name: 'Adicionar jogo' });
    await user.click(within(picker).getByRole('button', { name: /^Quiz/ }));
    await user.click(within(picker).getByRole('button', { name: 'Criar Quiz' }));
    const form = await screen.findByRole('dialog', { name: 'Novo jogo' });
    await user.type(within(form).getByLabelText('Nome do jogo'), 'Quiz de postura');
    await user.type(within(form).getByLabelText('Texto da pergunta 1'), 'Qual a postura certa?');
    await user.type(within(form).getByLabelText('Alternativas da pergunta 1'), 'Reta{Enter}Curvada');
    await user.click(within(form).getByRole('button', { name: 'Criar jogo' }));

    expect(api.createGameModule).toHaveBeenCalled();
    expect(api.setPlatformCourseModules).toHaveBeenCalledWith('c-1', [
      ...ergonomics.modules,
      { moduleId: 'm-new', afterVideoCount: 2 },
    ]);
  });

  it('saves gamification and status changes of a course', async () => {
    const user = userEvent.setup();
    vi.mocked(api.updatePlatformCourse).mockResolvedValue({ ...fire, gamificationEnabled: true, gameType: 'Puzzle' });
    render(<PlatformCoursesPage />);

    await user.click(await screen.findByRole('button', { name: 'Editar treinamento: Combate a incêndio' }));
    await user.click(screen.getByRole('button', { name: 'Configurar' }));
    await user.click(screen.getByLabelText(/Gamificação após os vídeos/));
    await user.click(screen.getByLabelText(/Quebra-cabeça/));
    await user.click(screen.getByRole('button', { name: 'Salvar alterações' }));

    expect(api.updatePlatformCourse).toHaveBeenCalledWith('c-2', {
      title: 'Combate a incêndio',
      description: null,
      status: 'Draft',
      gamificationEnabled: true,
      gameType: 'Puzzle',
    });
  });
});
