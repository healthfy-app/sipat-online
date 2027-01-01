import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { getPlatformDashboard, listCompanyPeople, type PlatformCompanyOverview } from '@/api';
import { listPartnerManagers, listPartners } from './api';
import PlatformPartnersPage from './PlatformPartnersPage';

vi.mock('./api', () => ({ listPartners: vi.fn(), listPartnerManagers: vi.fn(), linkCompanyToPartner: vi.fn() }));
vi.mock('@/api', async original => ({ ...(await original<typeof import('@/api')>()), getPlatformDashboard: vi.fn(), listCompanyPeople: vi.fn() }));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

const company = (id: string, name: string, partnerId: string | null, employeeCount = 0) =>
  ({ id, key: id, name, createdAt: '', isActive: true, employeeCount, administratorCount: 0, totalUserCount: 0, partnerId }) as PlatformCompanyOverview;

/** A partner with two companies, one of them without anybody, and a company that is of no partner. */
function show() {
  vi.mocked(listPartners).mockResolvedValue([{ id: 'p1', key: 'revenda-sul', name: 'Revenda Sul', cnpj: '98765432000198', logoReference: null,
    isActive: true, companies: 2, people: 31, managers: 2, createdAt: '' }]);
  vi.mocked(getPlatformDashboard).mockResolvedValue([company('c1', 'Dônima', 'p1', 31), company('c3', 'Triwatt', 'p1'), company('c2', 'Damare', null, 715)]);
  render(<MemoryRouter><PlatformPartnersPage /></MemoryRouter>);
}

describe('the operation\'s partners', () => {
  it('shows each partner with its CNPJ, its companies and the way to see its panel', async () => {
    show();

    const partner = await screen.findByRole('article', { name: 'Revenda Sul' });
    expect(within(partner).getByText(/98\.765\.432\/0001-98/)).toBeInTheDocument();
    expect(within(partner).getByRole('list', { name: 'Empresas da Revenda Sul' })).toHaveTextContent('Dônima');
    expect(within(partner).queryByText('Damare')).not.toBeInTheDocument();
    expect(within(partner).getByRole('link', { name: 'Dônima' })).toHaveAttribute('href', '/platform/companies/c1');
    expect(within(partner).getByRole('link', { name: /Ver como o parceiro/ })).toHaveAttribute('href', '/platform/parceiros/p1/ver');
  });

  it('opens its people by company, and its managers by name', async () => {
    vi.mocked(listCompanyPeople).mockResolvedValue({ items: [], totalCount: 0 } as never);
    vi.mocked(listPartnerManagers).mockResolvedValue([{ name: 'Gisele Prado', login: 'gisele', email: 'gisele@revenda.test' }, { name: 'Bruno Sá', login: 'bruno', email: null }]);
    const user = userEvent.setup();
    show();

    await user.click(await screen.findByRole('button', { name: '31 pessoas' }));
    const people = await screen.findByRole('dialog', { name: 'Pessoas' });
    expect(people).toHaveAccessibleDescription('Revenda Sul · Com acesso ativo');
    // only the partner's own companies, and one without anybody adds nothing to the number
    expect(within(people).getAllByRole('row').slice(1).map(row => row.textContent)).toEqual([expect.stringMatching(/Dônima31/)]);
    await user.click(within(people).getByRole('button', { name: /Dônima$/ }));
    await screen.findByRole('dialog', { name: 'Dônima' });
    expect(listCompanyPeople).toHaveBeenCalledWith('c1', expect.anything());
    await user.keyboard('{Escape}');

    await user.click(await screen.findByRole('button', { name: '2 gestores' }));
    const managers = await screen.findByRole('dialog', { name: 'Gestores' });
    await within(managers).findByText('Gisele Prado');
    expect(within(managers).getAllByRole('row').slice(1).map(row => row.textContent)).toEqual([expect.stringMatching(/Bruno Sá.*bruno.*—$/), expect.stringMatching(/Gisele Prado.*gisele@revenda\.test$/)]);
    expect(listPartnerManagers).toHaveBeenCalledWith('p1');
  });
});
