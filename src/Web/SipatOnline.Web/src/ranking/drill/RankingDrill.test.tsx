import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import CompanyRankingPage from '../CompanyRankingPage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getCompanyRanking: vi.fn(), getCompanyGameMetrics: vi.fn(), getRankingSettings: vi.fn(), getCompanyRegistry: vi.fn(),
  listRankingPeople: vi.fn(), listGamePlayers: vi.fn(), getLearningParticipantReport: vi.fn(), getParticipantOutcomes: vi.fn(),
}));

const north = { position: 1, unitId: 'u-1', sectorId: null, name: 'Norte', within: null, members: 20, players: 11, points: 900, average: 45 };
const loose = { ...north, unitId: null, sectorId: 's-1', name: 'Solda', members: 4, players: 0 };
const ranking: api.CompanyRanking = {
  participants: 50, players: 31, ranked: 28, games: 90, stars: 200, points: 5000, found: 28,
  people: [{ position: 1, id: 'ana', name: 'Ana Lima', unit: 'Norte', sector: null, games: 3, stars: 9, points: 300 }], units: [north], sectors: [loose],
};
const everyone = { sectorId: null, period: 'all', place: null };

function open(address = '/admin/ranking') {
  render(<MemoryRouter initialEntries={[address]}><CompanyRankingPage /></MemoryRouter>);
  return userEvent.setup();
}

beforeEach(() => {
  vi.mocked(api.getCompanyRanking).mockResolvedValue(ranking);
  vi.mocked(api.getCompanyRegistry).mockResolvedValue({ units: [], sectors: [], unitSectors: [], people: 50, unplaced: 0 } as unknown as api.CompanyRegistry);
  vi.mocked(api.getRankingSettings).mockResolvedValue({ visible: true, showGroups: true, firstNameOnly: false, prize: null });
  vi.mocked(api.getCompanyGameMetrics).mockResolvedValue([{
    id: 'g-1', title: 'Caça aos riscos', gameType: 'Quiz' as api.GameMetric['gameType'], countsForRanking: true, players: 12, averageStars: 2, averagePoints: 80, likes: 3, dislikes: 0,
    questions: [{ index: 0, text: 'E o capacete?', answered: 12, correct: 9, options: [{ text: 'Sim', count: 9, correct: true }, { text: 'Não', count: 3, correct: false }] }],
  }]);
  vi.mocked(api.listRankingPeople).mockResolvedValue({ items: [{ id: 'bia', person: 'Bia Souza', unit: 'Norte', sector: 'Solda', games: 2, stars: 4, points: 150 }], totalCount: 31 });
  vi.mocked(api.listGamePlayers).mockResolvedValue({ totalCount: 2, items: [
    { id: 'bia', person: 'Bia Souza', login: 'bia', unit: 'Norte', sector: null, stars: 3, points: 90, playedAt: '2026-12-08T15:00:00Z' },
    { id: 'saiu', person: null, login: null, unit: null, sector: null, stars: 1, points: 10, playedAt: '2026-12-08T15:00:00Z' },
  ] });
  vi.mocked(api.getLearningParticipantReport).mockResolvedValue({ participantId: 'bia', displayName: 'Bia Souza', loginIdentifier: 'bia', tracks: [] });
  vi.mocked(api.getParticipantOutcomes).mockResolvedValue({ games: [], certificates: [] } as never);
});
afterEach(() => { cleanup(); vi.resetAllMocks(); });

describe('who is behind the numbers of the ranking', () => {
  it('opens each number of the top by the column that explains it, and goes on to the person', async () => {
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Jogos concluídos' }));
    const played = within(await screen.findByRole('dialog', { name: 'Jogos concluídos' }));
    expect(await played.findByText('Bia Souza')).toBeInTheDocument();
    expect(api.listRankingPeople).toHaveBeenLastCalledWith(everyone, 'players', expect.objectContaining({ sort: 'games', descending: true }));
    await user.click(played.getByRole('button', { name: 'Bia Souza' }));
    expect(await screen.findByRole('dialog', { name: 'Bia Souza' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: /^Fechar/ }));

    await user.click(screen.getByRole('button', { name: 'Pontos por pessoa' }));
    await screen.findByRole('dialog', { name: 'Pontos por pessoa' });
    expect(api.listRankingPeople).toHaveBeenLastCalledWith(everyone, undefined, expect.objectContaining({ sort: 'points', descending: true }));
  });

  it('opens who has no point yet, and the person of a line of the list', async () => {
    const user = open();
    await user.click(await screen.findByRole('button', { name: '22 colaboradores ainda sem pontos' }));
    const pointless = within(await screen.findByRole('dialog', { name: 'Ainda sem pontos' }));
    expect(api.listRankingPeople).toHaveBeenLastCalledWith(everyone, 'pointless', expect.objectContaining({ sort: 'name' }));
    expect((await pointless.findAllByRole('columnheader')).map(title => title.textContent)).toEqual(['Colaborador', 'Unidade', 'Setor', 'Jogos', 'Estrelas']);
    await user.click(screen.getByRole('button', { name: /^Fechar/ }));

    await user.click(screen.getByRole('button', { name: 'Ana Lima' }));
    await screen.findByRole('dialog', { name: 'Bia Souza' });
    expect(api.getLearningParticipantReport).toHaveBeenCalledWith('ana', undefined);
  });

  it('opens who is in a unit and who of a sector has no unit, and nobody where nobody played', async () => {
    const user = open();
    await user.click(await screen.findByRole('tab', { name: /^Unidades/ }));
    await user.click(screen.getByRole('button', { name: '11' }));
    const unit = within(await screen.findByRole('dialog', { name: 'Norte' }));
    expect(api.listRankingPeople).toHaveBeenLastCalledWith({ place: 'u-1', sectorId: null, period: 'all' }, 'players', expect.anything());
    expect((await unit.findAllByRole('columnheader')).map(title => title.textContent)).toEqual(['Colaborador', 'Setor', 'Jogos', 'Estrelas', 'Pontos']);
    await user.click(screen.getByRole('button', { name: /^Fechar/ }));

    await user.click(screen.getByRole('tab', { name: /^Setores/ }));
    expect(screen.queryByRole('button', { name: '0' })).toBeNull();
    await user.click(screen.getByRole('button', { name: '4' }));
    await screen.findByRole('dialog', { name: 'Solda' });
    expect(api.listRankingPeople).toHaveBeenLastCalledWith({ place: api.NO_UNIT, sectorId: 's-1', period: 'all' }, undefined, expect.anything());
  });

  it('opens who played a game apart from its questions', async () => {
    const user = open();
    await screen.findByRole('tab', { name: /^Jogos e perguntas/ });
    expect(api.getCompanyGameMetrics).not.toHaveBeenCalled();
    await user.click(screen.getByRole('tab', { name: /^Jogos e perguntas/ }));
    await user.click(await screen.findByRole('button', { name: '12 pessoas jogaram' }));
    expect(screen.queryByText('E o capacete?')).toBeNull();
    const players = within(await screen.findByRole('dialog', { name: 'Caça aos riscos' }));
    expect(await players.findByRole('button', { name: /Bia Souza/ })).toBeInTheDocument();
    expect(players.getByText('Pessoa removida')).toBeInTheDocument();
    expect(api.listGamePlayers).toHaveBeenLastCalledWith('g-1', { place: null, sectorId: null }, expect.objectContaining({ sort: 'points', descending: true }));
    await user.click(screen.getByRole('button', { name: /^Fechar/ }));

    const title = screen.getByRole('button', { name: 'Caça aos riscos' });
    await user.click(title);
    expect(title).toHaveAttribute('aria-expanded', 'true');
    expect(screen.getByText('E o capacete?')).toBeVisible();
  });

  it('has nothing to show for a number or a unit the page does not have', async () => {
    open('/admin/ranking?detalhe=ranking_jogaram_outra');
    await screen.findByRole('button', { name: 'Ana Lima' });
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    expect(api.listRankingPeople).not.toHaveBeenCalled();
  });
});
