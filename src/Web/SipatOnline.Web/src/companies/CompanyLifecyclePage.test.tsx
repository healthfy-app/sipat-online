import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import CompanyLifecyclePage from './CompanyLifecyclePage';
import { entryPageOf } from '@/test/entryPage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()), getPlatformDashboard: vi.fn(), listEntries: vi.fn(), getCompanyRenewals: vi.fn(),
}));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

const show = () => render(<MemoryRouter initialEntries={['/platform/companies/a1/ciclo-de-vida']}>
  <Routes><Route element={<CompanyLifecyclePage />} path="/platform/companies/:companyId/ciclo-de-vida" /></Routes>
</MemoryRouter>);

describe('the lifecycle page of a company', () => {
  it('shows the lifecycle of the company of the address, alone', async () => {
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([
      { id: 'b1', key: 'boreal', name: 'Boreal', isActive: true, employeeCount: 1, administratorCount: 1, totalUserCount: 2, accessUntil: null },
      { id: 'a1', key: 'aurora', name: 'Aurora', isActive: true, employeeCount: 1, administratorCount: 1, totalUserCount: 2, accessUntil: null, renewals: 1 },
    ] as never);
    vi.mocked(api.listEntries).mockImplementation(async asked => entryPageOf([], asked));
    vi.mocked(api.getCompanyRenewals).mockResolvedValue({ renewals: [], changes: [] });
    show();

    expect(screen.getByRole('heading', { name: 'Ciclo de vida', level: 1 })).toBeVisible();
    const section = await screen.findByRole('region', { name: 'Aurora' });
    expect(await within(section).findByRole('list', { name: 'Caminho da empresa' })).toBeVisible();
    expect(within(section).getByRole('region', { name: 'Renovações: 1' })).toBeVisible();
    // the renewals are read once the company is shown, a moment later
    await waitFor(() => expect(api.getCompanyRenewals).toHaveBeenCalledWith('a1'));
  });

  it('says so when the company is not found', async () => {
    vi.mocked(api.getPlatformDashboard).mockResolvedValue([] as never);
    show();
    expect(await screen.findByRole('alert')).toHaveTextContent('Empresa não encontrada.');
  });
});
