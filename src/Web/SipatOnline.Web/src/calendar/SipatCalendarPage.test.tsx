import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { calendarCompany as company, calendarTraining as training, calendarYear, sipatCalendar } from '@/test/calendarSample';
import SipatCalendarPage from './SipatCalendarPage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSipatCalendar: vi.fn(), getCalendarYear: vi.fn(), getCalendarDay: vi.fn(), getCalendarCompany: vi.fn(), findCalendarCompanies: vi.fn(),
}));

const aurora = company('aurora', { name: 'Aurora', openUntil: '2027-01-06' });
const boreal = company('boreal', { name: 'Boreal' });
/** Aurora has two trainings in the week, one a day longer; Boreal has a draft that starts on the Tuesday. */
const sipat = training('sipat', 'aurora', '2026-12-07', '2026-12-18', { title: 'SIPAT 2026', heldOn: ['2026-12-07', '2026-12-08', '2026-12-09'] });
const branch = training('branch', 'aurora', '2026-12-07', '2026-12-08', { title: 'SIPAT da filial', heldOn: ['2026-12-07', '2026-12-08'] });
const heights = training('nr', 'boreal', '2026-12-08', '2026-12-08', { title: 'Trabalho em altura', isOut: false });

const monday = 'segunda-feira, 07/12: 1 empresa em treinamento';
const tuesday = 'terça-feira, 08/12: 2 empresas em treinamento';

function Address() {
  return <output data-testid="address">{useLocation().search}</output>;
}
const show = (query = '?mes=2026-12') => render(<MemoryRouter initialEntries={[`/platform/calendario${query}`]}><SipatCalendarPage /><Address /></MemoryRouter>);
const button = (name: string | RegExp) => screen.findByRole('button', { name });

beforeEach(() => {
  vi.mocked(api.getCalendarYear).mockImplementation(async year => (year === 2026 ? calendarYear({ '2026-12-07': 1, '2026-12-08': 2, '2026-12-09': 1 }) : calendarYear({}, { year, companies: 0, trainings: 0 })));
  vi.mocked(api.getCalendarDay).mockImplementation(async day => (day === '2026-12-08'
    ? { day, companies: [aurora, boreal], trainings: [sipat, branch, heights], onlyOpen: 0 }
    : { day, companies: [], trainings: [], onlyOpen: 1 }));
  vi.mocked(api.getCalendarCompany).mockResolvedValue({ company: aurora, trainings: [sipat, branch] });
  vi.mocked(api.findCalendarCompanies).mockResolvedValue({ companies: [aurora], total: 1 });
  vi.mocked(api.getSipatCalendar).mockResolvedValue(sipatCalendar([aurora, boreal], [sipat, heights]));
});
afterEach(() => { cleanup(); vi.clearAllMocks(); });

describe('the operation\'s calendar of trainings', () => {
  it('says how many companies are in training on each day, and who they are on the day chosen', async () => {
    const user = userEvent.setup();
    show();
    expect(await button(monday)).toBeInTheDocument();
    await user.click(await button(tuesday));

    expect(screen.getByTestId('address')).toHaveTextContent('dia=2026-12-08');
    const [starts, middle] = [await screen.findByRole('heading', { name: /Começam/ }), await screen.findByRole('heading', { name: /No meio/ })].map(title => within(title.parentElement!));
    // two trainings of a company on the day are one line of it
    expect(middle.getByRole('button')).toHaveTextContent('Aurora2 treinamentosaté 09/12');
    expect(starts.getByRole('button')).toHaveTextContent('BorealTrabalho em altura · rascunhosó neste dia');
  });

  it('opens a day with nobody in training with the way to the next one that has', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12&dia=2026-12-01');
    expect(await screen.findByText('Nenhuma empresa em treinamento')).toBeInTheDocument();
    expect(screen.getByText('1 empresa com treinamento ainda aberto')).toBeInTheDocument();
    await user.click(await button(/Próximo dia com treinamento: 07\/12/));
    expect(screen.getByTestId('address')).toHaveTextContent('dia=2026-12-07');
  });

  it('leaves alone on the calendar the company that was searched, in the month it has training, and shows every one again', async () => {
    const user = userEvent.setup();
    show('?mes=2026-03');
    await user.type(await screen.findByRole('searchbox', { name: 'Buscar empresa' }), 'auro');
    await user.click(await button(/^Aurora/));

    expect(await button('segunda-feira, 07/12: Dia de treinamento')).toBeInTheDocument();
    expect(await button('quinta-feira, 10/12: Treinamento aberto')).toBeInTheDocument();
    expect(screen.getByText('Empresa aberta até 06/01/2027')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'SIPAT 2026' })).toHaveAttribute('href', '/platform/companies/aurora/treinamentos/sipat');

    await user.click(await button('Mostrar todas'));
    expect(await button(tuesday)).toBeInTheDocument();
  });

  it('keeps the companies of a day on the screen while another day is read, under the date and the number of the new one', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12&dia=2026-12-08');
    expect(await button(/^Boreal/)).toBeInTheDocument();

    let answer: (detail: api.CalendarDayDetail) => void = () => undefined;
    vi.mocked(api.getCalendarDay).mockImplementationOnce(() => new Promise(resolve => { answer = resolve; }));
    await user.click(await button(monday));

    // the year already says how many companies the day has: only their names wait for the server
    expect(screen.getByRole('heading', { name: 'segunda-feira, 07/12/2026' })).toBeInTheDocument();
    expect(screen.getByText('1 empresa em treinamento')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /^Boreal/ })).toBeInTheDocument();

    answer({ day: '2026-12-07', companies: [aurora], trainings: [sipat], onlyOpen: 0 });
    await waitFor(() => expect(screen.queryByRole('button', { name: /^Boreal/ })).not.toBeInTheDocument());
    expect(await button(/^Aurora/)).toHaveTextContent('AuroraSIPAT 2026até 09/12');
  });

  it('goes from the panel to the day with training before and to the one after, over the days with nobody', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12&dia=2026-12-20');
    await user.click(await button('Dia anterior com treinamento, 09/12'));
    expect(screen.getByTestId('address')).toHaveTextContent('dia=2026-12-09');
    await user.click(await button('Dia anterior com treinamento, 08/12'));
    await user.click(await button('Dia seguinte com treinamento, 09/12'));
    expect(screen.getByTestId('address')).toHaveTextContent('dia=2026-12-09');
    expect(await button('Dia seguinte com treinamento')).toBeDisabled();
  });

  it('chooses the first company found with Enter, and holds its name where the search was', async () => {
    const user = userEvent.setup();
    show('?mes=2026-03');
    await user.type(await screen.findByRole('searchbox', { name: 'Buscar empresa' }), 'auro{Enter}');

    expect(await button('Aurora: buscar outra empresa')).toBeInTheDocument();
    // the calendar went from March to the month in which the company has training
    expect(screen.getByTestId('address')).toHaveTextContent('empresa=aurora');
    expect(screen.getByRole('grid', { name: 'dezembro de 2026' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Mostrar todas as empresas' }));
    expect(await screen.findByRole('searchbox', { name: 'Buscar empresa' })).toBeInTheDocument();
    expect(screen.getByTestId('address')).not.toHaveTextContent('empresa');
  });

  it('opens a month from the bars of the year', async () => {
    const user = userEvent.setup();
    show('?mes=2026-03');
    await user.click(await button('dezembro de 2026: 2 empresas'));
    expect(await screen.findByRole('grid', { name: 'dezembro de 2026' })).toBeInTheDocument();
  });

  it('goes from day to day with the arrows, and to another month when they leave this one', async () => {
    const user = userEvent.setup();
    show();
    (await button(monday)).focus();
    await user.keyboard('{ArrowRight}');
    expect(await button(tuesday)).toHaveFocus();
    await user.keyboard('{PageDown}');
    await waitFor(() => expect(document.activeElement).toHaveAttribute('data-day', '2027-01-08'));
    expect(screen.getByTestId('address')).toHaveTextContent('?mes=2027-01');
  });

  it('reads the names of the month only for the list, and searches in it', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12&ver=lista');
    const table = await screen.findByRole('table', { name: 'Treinamentos do calendário' });
    for (const text of ['Aurora', 'SIPAT 2026', 'Boreal', 'Rascunho', 'Sem prazo']) expect(table).toHaveTextContent(text);
    await user.type(screen.getByRole('searchbox', { name: 'Buscar empresa' }), 'boreal');
    await waitFor(() => expect(screen.getByRole('table', { name: 'Treinamentos do calendário' })).not.toHaveTextContent('Aurora'));
    cleanup();
    vi.clearAllMocks();
    show();
    await button(monday);
    expect(api.getSipatCalendar).not.toHaveBeenCalled();
  });

  it('says why when the calendar does not come, and reads it again when asked', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCalendarYear).mockRejectedValueOnce(new Error('O calendário não respondeu.'));
    show();
    expect(await screen.findByRole('alert')).toHaveTextContent('O calendário não respondeu.');
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    expect(await button(monday)).toBeInTheDocument();
  });
});
