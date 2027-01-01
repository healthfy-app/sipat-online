import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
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
const panel = (cards: PartnerCompanyCard[]): PartnerPanel => ({ partnerId: 'p1', name: 'Revenda Sul', companies: cards.length, people: 31, cards });

/** What page the panel went to, and with which company. */
const Elsewhere = () => { const { pathname, search } = useLocation(); return <output>{pathname + search}</output>; };
const show = (seeAs?: string) => render(
  <MemoryRouter initialEntries={['/parceiro']}><Routes>
    <Route element={<PartnerHomePage seeAs={seeAs} />} path="/parceiro" />
    <Route element={<Elsewhere />} path="/parceiro/*" />
  </Routes></MemoryRouter>,
);

describe('partner panel', () => {
  it('shows one card per company, with its people, its training and the way in', async () => {
    vi.mocked(getPartnerPanel).mockResolvedValue(panel([card({})]));
    show();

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
    show('p1');

    await screen.findByRole('article', { name: 'Dônima' });
    expect(getPartnerPanel).toHaveBeenCalledWith('p1');
    expect(screen.queryByRole('button', { name: /Entrar/ })).not.toBeInTheDocument();
  });

  it('a partner without companies is told where the first one comes from', async () => {
    vi.mocked(getPartnerPanel).mockResolvedValue(panel([]));
    show();

    expect(await screen.findByText('Sua primeira empresa começa aqui')).toBeInTheDocument();
  });

  it('lists from its number only the companies with a training running, and goes back to all of them', async () => {
    vi.mocked(getPartnerPanel).mockResolvedValue(panel([card({}), card({ id: 'c2', name: 'Triwatt', currentTrainingEndsAt: past })]));
    const user = userEvent.setup();
    show();
    const listed = () => screen.getAllByRole('article').map(company => company.getAttribute('aria-label'));

    const running = await screen.findByRole('button', { name: 'Treinamentos em andamento' });
    expect(running.parentElement).toHaveTextContent('1');
    expect(listed()).toEqual(['Dônima', 'Triwatt']);
    await user.click(running);
    expect(listed()).toEqual(['Dônima']);
    expect(running).toHaveAttribute('aria-pressed', 'true');
    await user.click(screen.getByRole('button', { name: 'Empresas' }));
    expect(listed()).toEqual(['Dônima', 'Triwatt']);
  });

  it('opens the pages of the people and of the trainings, already in the company of the card', async () => {
    vi.mocked(getPartnerPanel).mockResolvedValue(panel([card({})]));
    const user = userEvent.setup();
    for (const [name, page] of [['Pessoas', '/parceiro/colaboradores'], ['31 de 50 pessoas', '/parceiro/colaboradores?empresa=c1'], ['SIPAT 2027', '/parceiro/conteudos?empresa=c1']]) {
      show();
      await user.click(await screen.findByRole('button', { name }));
      expect(screen.getByRole('status')).toHaveTextContent(page);
      cleanup();
    }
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
