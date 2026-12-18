import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { getPlatformDashboard, type PlatformCompanyOverview } from '@/api';
import { listPartners } from './api';
import PlatformPartnersPage from './PlatformPartnersPage';

vi.mock('./api', () => ({ listPartners: vi.fn(), linkCompanyToPartner: vi.fn() }));
vi.mock('@/api', async original => ({ ...(await original<typeof import('@/api')>()), getPlatformDashboard: vi.fn() }));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

const company = (id: string, name: string, partnerId: string | null) =>
  ({ id, key: id, name, createdAt: '', isActive: true, employeeCount: 0, administratorCount: 0, totalUserCount: 0, partnerId }) as PlatformCompanyOverview;

describe('the operation\'s partners', () => {
  it('shows each partner with its CNPJ, its companies and the way to see its panel', async () => {
    vi.mocked(listPartners).mockResolvedValue([{ id: 'p1', key: 'revenda-sul', name: 'Revenda Sul', cnpj: '98765432000198', logoReference: null,
      isActive: true, companies: 1, people: 31, managers: 2, createdAt: '' }]);
    vi.mocked(getPlatformDashboard).mockResolvedValue([company('c1', 'Dônima', 'p1'), company('c2', 'Damare', null)]);
    render(<MemoryRouter><PlatformPartnersPage /></MemoryRouter>);

    const partner = await screen.findByRole('article', { name: 'Revenda Sul' });
    expect(within(partner).getByText(/98\.765\.432\/0001-98/)).toBeInTheDocument();
    expect(within(partner).getByRole('list', { name: 'Empresas da Revenda Sul' })).toHaveTextContent('Dônima');
    expect(within(partner).queryByText('Damare')).not.toBeInTheDocument();
    expect(within(partner).getByRole('link', { name: /Ver como o parceiro/ })).toHaveAttribute('href', '/platform/parceiros/p1/ver');
  });
});
