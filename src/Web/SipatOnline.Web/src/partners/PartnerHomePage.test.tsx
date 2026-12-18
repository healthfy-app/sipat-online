import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, within } from '@testing-library/react';
import { getPartnerPanel, type PartnerCompanyCard, type PartnerPanel } from './api';
import PartnerHomePage, { panelOrder } from './PartnerHomePage';

vi.mock('./api', () => ({ getPartnerPanel: vi.fn() }));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

const soon = new Date(Date.now() + 5 * 86_400_000).toISOString();
const past = new Date(Date.now() - 5 * 86_400_000).toISOString();
const card = (over: Partial<PartnerCompanyCard>): PartnerCompanyCard => ({
  id: 'c1', key: 'donima', name: 'Dônima', logoReference: null, plan: 'Ouro', people: 31, maxPeople: 50,
  currentTraining: 'SIPAT 2027', currentTrainingStartsAt: past, currentTrainingEndsAt: soon, isActive: true, ...over,
});
const panel = (cards: PartnerCompanyCard[]): PartnerPanel => ({ partnerId: 'p1', name: 'Revenda Sul', companies: cards.length, people: 31, trainingsRunning: 1, cards });

describe('partner panel', () => {
  it('shows one card per company, with its people, its training and the way in', async () => {
    vi.mocked(getPartnerPanel).mockResolvedValue(panel([card({})]));
    render(<PartnerHomePage />);

    const company = await screen.findByRole('article', { name: 'Dônima' });
    expect(within(company).getByText('de 50 pessoas')).toBeInTheDocument();
    expect(within(company).getByText('31')).toBeInTheDocument();
    expect(within(company).getByText('SIPAT 2027')).toBeInTheDocument();
    expect(within(company).getByText(/Em andamento até/)).toBeInTheDocument();
    expect(within(company).getByRole('button', { name: 'Entrar na Dônima' })).toBeEnabled();
    expect(screen.getByRole('heading', { name: 'Revenda Sul' })).toBeInTheDocument();
  });

  it('the operation seeing as the partner has no way into the companies', async () => {
    vi.mocked(getPartnerPanel).mockResolvedValue(panel([card({})]));
    render(<PartnerHomePage seeAs="p1" />);

    await screen.findByRole('article', { name: 'Dônima' });
    expect(getPartnerPanel).toHaveBeenCalledWith('p1');
    expect(screen.queryByRole('button', { name: /Entrar/ })).not.toBeInTheDocument();
  });

  it('a partner without companies is told where the first one comes from', async () => {
    vi.mocked(getPartnerPanel).mockResolvedValue(panel([]));
    render(<PartnerHomePage />);

    expect(await screen.findByText('Sua primeira empresa começa aqui')).toBeInTheDocument();
  });

  it('puts what runs now first and the inactive companies last', () => {
    const order = panelOrder([
      card({ id: 'a', name: 'Antiga', isActive: false }),
      card({ id: 'b', name: 'Bem depois', currentTrainingStartsAt: soon, currentTrainingEndsAt: soon }),
      card({ id: 'c', name: 'Corrente' }),
      card({ id: 'd', name: 'Durante', currentTraining: null }),
    ]);
    expect(order.map(item => item.name)).toEqual(['Corrente', 'Bem depois', 'Durante', 'Antiga']);
  });
});
