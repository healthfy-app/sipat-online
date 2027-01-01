import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { calendarCompany as company, calendarPeriods, calendarTraining as training, calendarYear, sipatCalendar } from '@/test/calendarSample';
import SipatCalendarPage from './SipatCalendarPage';

vi.mock('@/access/dates', async importOriginal => ({ ...(await importOriginal<typeof import('@/access/dates')>()), brasiliaToday: () => '2026-12-28' }));
vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSipatCalendar: vi.fn(), getCalendarYear: vi.fn(), getCalendarDay: vi.fn(), getCalendarCompany: vi.fn(), getCalendarPeriods: vi.fn(),
}));

const aurora = company('aurora', { name: 'Aurora' });
const boreal = company('boreal', { name: 'Boreal' });
const sipat = training('sipat', 'aurora', '2026-12-07', '2026-12-08', { title: 'SIPAT 2026' });
const heights = training('nr', 'boreal', '2026-12-08', '2026-12-08', { title: 'Trabalho em altura', isOut: false });

const Address = () => <output data-testid="address">{useLocation().search}</output>;
const show = (query = '?mes=2026-12') => render(<MemoryRouter initialEntries={[`/platform/calendario${query}`]}><SipatCalendarPage /><Address /></MemoryRouter>);
const button = (name: string | RegExp) => screen.findByRole('button', { name });

beforeEach(() => {
  vi.mocked(api.getCalendarYear).mockResolvedValue(calendarYear({ '2026-12-07': 1, '2026-12-08': 2 }));
  vi.mocked(api.getCalendarDay).mockImplementation(async day => ({ day, companies: [], trainings: [], onlyOpen: [aurora] }));
  vi.mocked(api.getCalendarCompany).mockResolvedValue({ company: aurora, trainings: [sipat] });
  vi.mocked(api.getSipatCalendar).mockResolvedValue(sipatCalendar([aurora, boreal], [sipat, heights]));
  vi.mocked(api.getCalendarPeriods).mockImplementation(async month => calendarPeriods(month, []));
});
afterEach(() => { cleanup(); vi.clearAllMocks(); });

describe('what is behind the numbers of the calendar', () => {
  it('names the companies that only have a training open on the day', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12&dia=2026-12-01');
    await user.click(await button('1 empresa com treinamento ainda aberto'));
    await user.click(await button(/^Aurora/));
    await waitFor(() => expect(screen.getByTestId('address')).toHaveTextContent('empresa=aurora'));
  });

  it('opens the companies and the trainings behind the numbers of the year', async () => {
    const user = userEvent.setup();
    show();
    const year = within(await screen.findByRole('list', { name: 'Resumo do calendário' }));
    await user.click(year.getByRole('button', { name: /treinamento/ }));
    expect(await screen.findByRole('dialog', { name: 'Treinamentos' })).toHaveTextContent('Trabalho em altura · rascunho');
    expect(api.getSipatCalendar).toHaveBeenLastCalledWith(12, '2026-01');
    await user.click(screen.getByRole('button', { name: /^Fechar/ }));
    await user.click(year.getByRole('button', { name: /empresa/ }));
    await user.click(await screen.findByRole('button', { name: /^Boreal/ }));
    await waitFor(() => expect(screen.getByTestId('address')).toHaveTextContent('empresa='));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });
});
