import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import CompanyNav from './CompanyNav';

vi.mock('@/api', async (importOriginal) => ({ ...(await importOriginal<typeof import('@/api')>()), getPlatformDashboard: vi.fn() }));
afterEach(cleanup);

describe('company sidebar', () => {
  it('shows only what belongs to the company and a way back to all companies', async () => {
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([{ id: 'c-1', name: 'Acme', key: 'acme', isActive: true, employeeCount: 1, administratorCount: 1, totalUserCount: 2 }] as never);
    render(<MemoryRouter initialEntries={['/platform/companies/c-1/treinamentos/nova']}><CompanyNav companyId="c-1" /></MemoryRouter>);

    expect(await screen.findByText('Acme')).toBeVisible();
    expect(screen.getByRole('link', { name: /Todas as empresas/ })).toHaveAttribute('href', '/platform');
    expect(screen.getByRole('link', { name: 'Conteúdos' })).toHaveAttribute('data-lit');
    expect(screen.getByRole('link', { name: 'Colaboradores' })).toHaveAttribute('href', '/platform/companies/c-1/colaboradores');
    expect(screen.getByRole('link', { name: 'Administração' })).toHaveAttribute('href', '/platform/companies/c-1/administracao');
    expect(screen.getByRole('link', { name: 'Ciclo de vida' })).toHaveAttribute('href', '/platform/companies/c-1/ciclo-de-vida');
  });

  it('breaks a long company name at its dash, in lines of even length, and keeps it whole in the tooltip', async () => {
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([{ id: 'c-1', name: 'Damare - Laticínios Resende', key: 'damare', isActive: true, employeeCount: 1, administratorCount: 1, totalUserCount: 2 }] as never);
    render(<MemoryRouter initialEntries={['/platform/companies/c-1/treinamentos']}><CompanyNav companyId="c-1" /></MemoryRouter>);

    const name = await screen.findByTitle('Damare - Laticínios Resende');
    // the dash stays with the word before it, so the line can only break after it: "Damare -" / "Laticínios Resende"
    expect(name.textContent).toBe('Damare - Laticínios Resende');
    expect(name).toHaveClass('text-balance');
  });

  it('shows the plan and the term together, as one quiet line under the company name', async () => {
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([{ id: 'c-1', name: 'Microsoft', key: 'ms', isActive: true, plan: 'Bronze', accessUntil: null, employeeCount: 1, administratorCount: 1, totalUserCount: 2 }] as never);
    render(<MemoryRouter initialEntries={['/platform/companies/c-1/treinamentos']}><CompanyNav companyId="c-1" /></MemoryRouter>);

    const name = await screen.findByTitle('Microsoft');
    const plan = await screen.findByRole('button', { name: /Plano da empresa: Bronze/ });
    const term = screen.getByRole('button', { name: /Prazo de uso da empresa: Sem prazo/ });
    expect(plan.parentElement).toBe(term.parentElement);
    expect(plan.parentElement).toHaveClass('flex', 'flex-wrap');
    expect(name.nextElementSibling).toBe(plan.parentElement);
  });

  it('links to the video quality of the company', async () => {
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([] as never);
    render(<MemoryRouter initialEntries={['/platform/companies/c1/treinamentos']}><CompanyNav companyId="c1" /></MemoryRouter>);

    expect(await screen.findByRole('link', { name: 'Monitor de Desempenho' })).toHaveAttribute('href', '/platform/companies/c1/qualidade');
  });

  it('has the likes and the comments of the company under one item', async () => {
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([] as never);
    render(<MemoryRouter initialEntries={['/platform/companies/c1/comentarios']}><CompanyNav companyId="c1" /></MemoryRouter>);

    const likes = await screen.findByRole('link', { name: /Curtidas e comentários/ });
    expect(likes).toHaveAttribute('href', '/platform/companies/c1/curtidas');
    expect(likes).toHaveAttribute('data-lit');
  });
});
