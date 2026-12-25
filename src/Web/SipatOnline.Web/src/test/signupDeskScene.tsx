import { cleanup, render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, vi } from 'vitest';
import * as api from '@/api';
import SignupDeskPage from '@/signup/desk/SignupDeskPage';

export const link: api.SignupLink = {
  id: 'l-1', name: 'Fábrica, turno da manhã', key: '7K2M9-QXD4T-RB8WH', state: 'open', unitId: null, sectorId: null, rosterOnly: false, maxPeople: 600, usedCount: 12, waiting: 2,
  expiresAt: '2026-12-30T23:59:59Z', isOpen: true, registration: 'required', email: 'none', phone: 'none', picture: 'optional', createdAt: '2026-11-30T12:00:00Z', misses: 0, guarded: false, instant: false, direct: false,
};
export const door: api.SignupDoor = { id: 'd-1', isOpen: true, rosterOnly: false, askPlace: true, registration: 'required', email: 'none', phone: 'none', picture: 'optional', waiting: 0, usedCount: 0, full: false, direct: false };
export const desk: api.SignupDesk = { companyKey: 'acme', companyName: 'Acme Alimentos', logoReference: null, primaryColor: '#0067C0', links: [link], waiting: 2, rosterTotal: 0, rosterClaimed: 0, people: 40, maxPeople: 600, door };
export const person = (id: string, name: string, alerts: api.SignupAlert[] = []): api.SignupWaiting => ({
  id, name, registration: `1${id}`, email: null, phone: null, unitId: null, unit: 'Matriz', sectorId: null, sector: 'Produção', login: `1${id}`, link: link.name, createdAt: '2026-11-30T12:00:00Z', picture: null, alerts, listName: null, atLogin: false,
});
export const queue = { items: [person('1', 'Ana Ferreira'), person('2', 'Carlos Nunes', ['off_list'])], total: 2, clean: 1, listed: true };
export const clipboard = vi.fn();

export const open = (tab = '', changesDoor = false) => {
  const user = userEvent.setup();
  vi.spyOn(navigator.clipboard, 'writeText').mockImplementation(clipboard);
  render(<MemoryRouter initialEntries={[`/admin/autocadastro${tab}`]}><SignupDeskPage changesDoor={changesDoor} company="Acme Alimentos" logo={null} /></MemoryRouter>);
  return user;
};

/** The desk the server answers with, before each test. */
export function prepareSignupDeskTests() {
  beforeEach(() => {
    vi.mocked(api.getSignupDesk).mockResolvedValue(desk);
    vi.mocked(api.getSignupWaiting).mockResolvedValue({ waiting: 2, latest: '2026-11-30T12:00:00Z' });
    vi.mocked(api.listSignupRequests).mockResolvedValue(queue);
    vi.mocked(api.listCleanSignups).mockResolvedValue({ ids: ['1', '3'] });
    vi.mocked(api.approveSignups).mockImplementation(async ids => ({ done: ids.length, left: [] }));
    vi.mocked(api.refuseSignups).mockImplementation(async ids => ({ done: ids.length, left: [] }));
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ units: [], sectors: [] });
    vi.mocked(api.listSignupRoster).mockResolvedValue({ items: [], total: 0, claimed: 0 });
  });

  afterEach(() => { cleanup(); vi.restoreAllMocks(); vi.resetAllMocks(); });
}
