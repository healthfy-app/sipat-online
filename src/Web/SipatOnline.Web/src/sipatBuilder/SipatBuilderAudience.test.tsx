import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { UnitScopeProvider } from '@/trainings/unitScope';
import { answerBuilder } from '@/test/builder';
import SipatBuilderPage from './SipatBuilderPage';

vi.mock('@/api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSipatCatalog: vi.fn(), listSipatEvents: vi.fn(), listSipatPlans: vi.fn(), getSipatPlan: vi.fn(), saveSipatPlan: vi.fn(), listReadyTrainings: vi.fn(), takeReadyTraining: vi.fn(), launchSipat: vi.fn(), cancelSipatEvent: vi.fn(), getCompanyCapabilities: vi.fn(),
  getCompanyRegistry: vi.fn(), createSipatEvent: vi.fn(), countAudience: vi.fn(),
}));
// the one of the address comes from the same trainings the list answers
vi.mock('./findSipatEvent', () => ({ findSipatEvent: async (id: string) => (await api.listSipatEvents(0, 100)).items.find(item => item.id === id) ?? null }));
afterEach(cleanup);
beforeEach(answerBuilder);

describe('who a new training is for', () => {
  const rules = { requireRegistration: false, requireEmail: false, requirePhone: false, requireUnit: false, requireSector: false };
  const units = [{ id: 'vv', name: 'Vila Velha', isActive: true, peopleCount: 300 }, { id: 'serra', name: 'Serra', isActive: true, peopleCount: 250 }];
  const mount = () => render(<MemoryRouter initialEntries={['/admin/sipats/nova']}>
    <UnitScopeProvider enabled scopeKey="acme"><Routes>
      <Route element={<SipatBuilderPage basePath="/admin/sipats" />} path="/admin/sipats/:sipatId" />
    </Routes></UnitScopeProvider>
  </MemoryRouter>);
  beforeEach(() => {
    localStorage.clear();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ units, sectors: [], rules, people: 550, unplaced: 0 });
    vi.mocked(api.countAudience).mockResolvedValue({ receiving: 300, leftOutUnplaced: 0 });
    vi.mocked(api.createSipatEvent).mockReset().mockResolvedValue({ id: 's9', tenantId: 't', title: 'SIPAT', description: null, startsAt: '2030-01-07T00:00:00Z', endsAt: '2030-01-08T00:00:00Z', status: 'Draft', createdAt: '2026-10-01T00:00:00Z' });
    vi.mocked(api.saveSipatPlan).mockResolvedValue([]);
  });
  afterEach(() => localStorage.clear());

  it('has to be chosen when the whole company is at the top, and goes with the training', async () => {
    mount();
    const start = await screen.findByRole('button', { name: 'Montar a grade' });
    fireEvent.change(screen.getByLabelText('Data do primeiro dia'), { target: { value: '2030-01-07' } });
    const everyone = await screen.findByRole('radio', { name: 'Empresa inteira' });
    expect(everyone).not.toBeChecked();
    expect(start).toBeDisabled();

    await userEvent.click(screen.getByRole('radio', { name: 'Escolher unidades e setores' }));
    expect(start).toBeDisabled();
    await userEvent.click(screen.getByRole('checkbox', { name: /Vila Velha/ }));
    await waitFor(() => expect(start).toBeEnabled());
    await userEvent.click(start);
    await userEvent.click(await screen.findByRole('button', { name: /Salvar rascunho/ }));
    // the days are not complete yet: what matters is what the training is created with
    await waitFor(() => expect(api.createSipatEvent).toHaveBeenCalled(), { timeout: 5000 });
    expect(vi.mocked(api.createSipatEvent).mock.calls[0][0].targets).toEqual([{ unitId: 'vv', sectorId: null }]);
  }, 12_000);

  it('comes marked with the unit at the top', async () => {
    localStorage.setItem('sipat:unit:acme', 'serra');
    mount();
    expect(await screen.findByRole('checkbox', { name: /Serra/ })).toBeChecked();
    expect(screen.getByRole('checkbox', { name: /Vila Velha/ })).not.toBeChecked();
  });

  it('is not asked in a company without units, where it is the whole company said out loud', async () => {
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ units: [], sectors: [], rules });
    mount();
    fireEvent.change(await screen.findByLabelText('Data do primeiro dia'), { target: { value: '2030-01-07' } });
    expect(screen.queryByRole('radiogroup', { name: 'Para quem' })).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Montar a grade' }));
    await waitFor(() => expect(api.createSipatEvent).toHaveBeenCalled(), { timeout: 5000 });
    expect(vi.mocked(api.createSipatEvent).mock.calls[0][0].targets).toEqual([]);
  }, 12_000);
});
