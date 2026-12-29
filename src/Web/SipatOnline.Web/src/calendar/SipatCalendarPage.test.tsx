import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { calendarCompany as company, calendarTraining as training, sipatCalendar } from '@/test/calendarSample';
import SipatCalendarPage from './SipatCalendarPage';

vi.mock('@/api', async importOriginal => ({ ...(await importOriginal<typeof import('@/api')>()), getSipatCalendar: vi.fn() }));

/** Aurora had its week and stays open into January; Boreal has a draft of two days in the same week. */
const december = () => sipatCalendar(
  [company('aurora', { name: 'Aurora', openUntil: '2027-01-06' }), company('boreal', { name: 'Boreal', arrival: 1 })],
  [
    training('sipat', 'aurora', '2026-12-07', '2026-12-11', { title: 'SIPAT 2026', companyOpenUntil: '2027-01-06', days: [{ date: '2026-12-07', title: 'Abertura' }] }),
    training('nr', 'boreal', '2026-12-08', '2026-12-09', { title: 'Trabalho em altura', isOut: false }),
  ],
);

const monday = 'segunda-feira, 07/12: 1 treinamento';
const tuesday = 'terça-feira, 08/12: 2 treinamentos';
const saturday = 'sábado, 12/12: 1 empresa ainda aberta';

function Address() {
  return <output data-testid="address">{useLocation().search}</output>;
}
const show = (query = '?mes=2026-12') => render(<MemoryRouter initialEntries={[`/platform/calendario${query}`]}><SipatCalendarPage /><Address /></MemoryRouter>);
const day = (name: string) => screen.findByRole('button', { name });

beforeEach(() => { vi.mocked(api.getSipatCalendar).mockResolvedValue(december()); });
afterEach(() => { cleanup(); vi.clearAllMocks(); });

describe('the operation\'s calendar of trainings', () => {
  it('draws the months asked for, and says each day to who does not see the lines', async () => {
    show();
    expect(await day(monday)).toBeInTheDocument();
    expect(await day(tuesday)).toBeInTheDocument();
    // after its week the company is only open: said on the day, with no line
    expect(await day(saturday)).toBeInTheDocument();
    expect(screen.getAllByRole('grid').map(grid => grid.getAttribute('aria-label'))).toEqual(['dezembro de 2026', 'janeiro de 2027', 'fevereiro de 2027']);
    expect(api.getSipatCalendar).toHaveBeenCalledWith(3, '2026-12');
  });

  it('opens a day with what the lines only hint at, and the doors to the company and the training', async () => {
    const user = userEvent.setup();
    show();
    await user.click(await day(monday));
    const sheet = within(await screen.findByRole('dialog', { name: 'segunda-feira, 07/12/2026' }));
    expect(sheet.getByText('Aurora')).toBeInTheDocument();
    expect(sheet.getByText('07/12/2026 a 11/12/2026')).toBeInTheDocument();
    expect(sheet.getByText('06/01/2027')).toBeInTheDocument();
    expect(sheet.getByRole('link', { name: /Abrir treinamento/ })).toHaveAttribute('href', '/platform/companies/aurora/treinamentos/sipat');
    expect(sheet.getByRole('link', { name: 'Abrir empresa' })).toHaveAttribute('href', '/platform/companies/aurora');
  });

  it('opens a day that has no training with the companies that are still open on it', async () => {
    const user = userEvent.setup();
    show();
    await user.click(await day(saturday));
    const sheet = within(await screen.findByRole('dialog', { name: 'sábado, 12/12/2026' }));
    expect(sheet.getByText('Empresas ainda abertas')).toBeInTheDocument();
    expect(sheet.getByText('Aberta até 06/01/2027')).toBeInTheDocument();
  });

  it('goes from day to day with the arrows, and brings the next month in when they leave the ones shown', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12&meses=1');
    (await day(monday)).focus();
    await user.keyboard('{ArrowRight}');
    expect(await day(tuesday)).toHaveFocus();
    await user.keyboard('{ArrowDown}');
    expect(document.activeElement).toHaveAttribute('data-day', '2026-12-15');

    await user.keyboard('{PageDown}');
    await waitFor(() => expect(document.activeElement).toHaveAttribute('data-day', '2027-01-15'));
    expect(screen.getByTestId('address')).toHaveTextContent('?mes=2027-01&meses=1');
    expect(api.getSipatCalendar).toHaveBeenLastCalledWith(1, '2027-01');
  });

  it('leaves only the company that was chosen, and shows every one again', async () => {
    const user = userEvent.setup();
    show();
    await user.click(await screen.findByRole('button', { name: 'Boreal' }));
    // Aurora's week is gone: Monday has nothing, Tuesday only the draft
    expect(await day('segunda-feira, 07/12')).toBeInTheDocument();
    expect(await day('terça-feira, 08/12: 1 treinamento')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Mostrar todas' }));
    expect(await day(tuesday)).toBeInTheDocument();
  });

  it('shows the same trainings as a list, one per line, with where each one stands', async () => {
    show('?mes=2026-12&ver=lista');
    const table = within(await screen.findByRole('table', { name: 'Treinamentos do calendário' }));
    const [aurora, boreal, ...others] = table.getAllByRole('row').slice(1);
    expect(others).toHaveLength(0);
    for (const text of ['Aurora', 'SIPAT 2026', 'Encerrado', '07/12/2026', '11/12/2026', '06/01/2027']) expect(aurora).toHaveTextContent(text);
    for (const text of ['Boreal', 'Trabalho em altura', 'Rascunho', 'Sem prazo']) expect(boreal).toHaveTextContent(text);
    expect(within(aurora).getByRole('link', { name: 'SIPAT 2026' })).toHaveAttribute('href', '/platform/companies/aurora/treinamentos/sipat');
  });

  it('says that the months are empty', async () => {
    vi.mocked(api.getSipatCalendar).mockResolvedValue(sipatCalendar([], []));
    show();
    expect(await screen.findByText('Nenhum treinamento nestes meses.')).toBeInTheDocument();
  });

  it('says why when the calendar does not come, and reads it again when asked', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getSipatCalendar).mockRejectedValueOnce(new Error('O calendário não respondeu.'));
    show();
    expect(await screen.findByRole('alert')).toHaveTextContent('O calendário não respondeu.');
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    expect(await day(monday)).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
