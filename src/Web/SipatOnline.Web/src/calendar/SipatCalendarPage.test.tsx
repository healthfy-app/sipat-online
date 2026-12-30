import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { calendarCompany as company, calendarPeriod as period, calendarPeriods, calendarTraining as training, calendarYear, sipatCalendar } from '@/test/calendarSample';
import SipatCalendarPage from './SipatCalendarPage';

// the day the samples were read on: the current month is the plain address, whatever the day the tests run on
vi.mock('@/access/dates', async importOriginal => ({ ...(await importOriginal<typeof import('@/access/dates')>()), brasiliaToday: () => '2026-12-28' }));
vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSipatCalendar: vi.fn(), getCalendarYear: vi.fn(), getCalendarDay: vi.fn(), getCalendarCompany: vi.fn(), findCalendarCompanies: vi.fn(), getCalendarPeriods: vi.fn(),
}));

const aurora = company('aurora', { name: 'Aurora', openUntil: '2027-01-06' });
const boreal = company('boreal', { name: 'Boreal' });
/** Aurora has two trainings in the week, one a day longer; Boreal has a draft that starts on the Tuesday. */
const sipat = training('sipat', 'aurora', '2026-12-07', '2026-12-18', { title: 'SIPAT 2026', heldOn: ['2026-12-07', '2026-12-08', '2026-12-09'] });
const branch = training('branch', 'aurora', '2026-12-07', '2026-12-08', { title: 'SIPAT da filial', heldOn: ['2026-12-07', '2026-12-08'] });
const heights = training('nr', 'boreal', '2026-12-08', '2026-12-08', { title: 'Trabalho em altura', isOut: false });
/** Aurora alone: the last training it has out carries the day the company closes, as the server says it. */
const alone = { company: aurora, trainings: [{ ...sipat, companyOpenUntil: aurora.openUntil }, branch] };

/** The same as lines of December: Aurora on the calendar until it closes, in January; Boreal, a draft of one day. */
const lines = [
  period(aurora, ['2026-12-07', '2026-12-08', '2026-12-09'], '2027-01-06', { trainings: 2 }),
  period(boreal, ['2026-12-08'], '2026-12-08', { isOut: false }),
];
const everything = { drafts: true, demos: false };

const monday = 'segunda-feira, 07/12: 1 empresa em treinamento';
const tuesday = 'terça-feira, 08/12: 2 empresas em treinamento';

function Address() {
  return <output data-testid="address">{useLocation().search}</output>;
}
/** The month in weeks, unless told: the plain address is the timeline. */
const show = (query = '?mes=2026-12&ver=mes') => render(<MemoryRouter initialEntries={[`/platform/calendario${query}`]}><SipatCalendarPage /><Address /></MemoryRouter>);
const button = (name: string | RegExp) => screen.findByRole('button', { name });
/** What is beside the month: the day chosen, with who is in training on it. */
const beside = (title: string) => within(screen.getByRole('heading', { name: title }).closest('section')!);

beforeEach(() => {
  vi.mocked(api.getCalendarYear).mockImplementation(async year => (year === 2026 ? calendarYear({ '2026-12-07': 1, '2026-12-08': 2, '2026-12-09': 1 }) : calendarYear({}, { year, companies: 0, trainings: 0 })));
  vi.mocked(api.getCalendarDay).mockImplementation(async day => (day === '2026-12-08'
    ? { day, companies: [aurora, boreal], trainings: [sipat, branch, heights], onlyOpen: 0 }
    : { day, companies: [], trainings: [], onlyOpen: 1 }));
  vi.mocked(api.getCalendarCompany).mockResolvedValue(alone);
  vi.mocked(api.findCalendarCompanies).mockResolvedValue({ companies: [aurora], total: 1 });
  vi.mocked(api.getSipatCalendar).mockResolvedValue(sipatCalendar([aurora, boreal], [sipat, heights]));
  vi.mocked(api.getCalendarPeriods).mockImplementation(async (month, _choice, page) => calendarPeriods(month, month === '2026-12' ? lines.filter(line => line.company.name.toLowerCase().includes(page.search ?? '')) : []));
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
    show('?mes=2026-03&ver=mes');
    await user.type(await screen.findByRole('searchbox', { name: 'Buscar empresa' }), 'auro');
    await user.click(await button(/^Aurora/));
    // the search looks among what the calendar shows
    expect(api.findCalendarCompanies).toHaveBeenCalledWith('auro', everything);

    expect(await button('segunda-feira, 07/12: Dia de treinamento')).toBeInTheDocument();
    expect(await button('quinta-feira, 10/12: Treinamento aberto')).toBeInTheDocument();
    expect(screen.getByText('Empresa aberta até 06/01/2027')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'SIPAT 2026' })).toHaveAttribute('href', '/platform/companies/aurora/treinamentos/sipat');
    // what choosing the company read is what the calendar draws: it is not asked for again
    expect(api.getCalendarCompany).toHaveBeenCalledTimes(1);
    expect(api.getCalendarCompany).toHaveBeenCalledWith('aurora', everything);

    await user.click(await button('Mostrar todas'));
    expect(await button(tuesday)).toBeInTheDocument();
  });

  it('keeps the companies of a day on the screen while another day is read, under the date and the number of the new one', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12&dia=2026-12-08');
    expect(await beside('terça-feira, 08/12/2026').findByRole('button', { name: /^Boreal/ })).toBeInTheDocument();

    let answer: (detail: api.CalendarDayDetail) => void = () => undefined;
    vi.mocked(api.getCalendarDay).mockImplementationOnce(() => new Promise(resolve => { answer = resolve; }));
    await user.click(await button(monday));

    // the year already says how many companies the day has: only their names wait for the server
    const day = beside('segunda-feira, 07/12/2026');
    expect(day.getByText('1 empresa em treinamento')).toBeInTheDocument();
    expect(day.getByRole('button', { name: /^Boreal/ })).toBeInTheDocument();

    answer({ day: '2026-12-07', companies: [aurora], trainings: [sipat], onlyOpen: 0 });
    await waitFor(() => expect(day.queryByRole('button', { name: /^Boreal/ })).not.toBeInTheDocument());
    expect(await day.findByRole('button', { name: /^Aurora/ })).toHaveTextContent('AuroraSIPAT 2026até 09/12');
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
    show('?mes=2026-03&ver=mes');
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
    show('?mes=2026-03&ver=mes');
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

  it('opens on the timeline: a line for each company, from the day it comes to the calendar to the day it leaves it', async () => {
    show('?mes=2026-12');
    const [first, second] = [await button(/^Aurora/), await button(/^Boreal/)].map(lead => lead.closest('li'));
    expect(first).toHaveTextContent('Auroraaté 06/01/2027');
    expect(first).toHaveAttribute('title', 'Treinamento de 07/12 a 09/12, no calendário até 06/01/2027, 2 treinamentos');
    // the period is only drawn: the line says it in words too, to who does not see it
    expect(within(first as HTMLElement).getByText('Treinamento de 07/12 a 09/12, no calendário até 06/01/2027, 2 treinamentos')).toHaveClass('sr-only');
    expect(within(first as HTMLElement).getByText('até 06/01/2027').parentElement).toHaveAttribute('aria-hidden', 'true');
    expect(second).toHaveTextContent('BorealRascunhoaté 08/12');
    expect(screen.getByText('Em treinamento')).toBeInTheDocument();
    expect(screen.getByText('Mostrando 1–2 de 2')).toBeInTheDocument();
    expect(api.getCalendarPeriods).toHaveBeenCalledWith('2026-12', everything, { offset: 0, limit: 100, search: '' });
    // the names come as lines, a page of them: nothing is read of a day, nor the whole month of trainings
    expect(api.getCalendarDay).not.toHaveBeenCalled();
    expect(api.getSipatCalendar).not.toHaveBeenCalled();
  });

  it('leaves alone on the timeline the company of the line that was clicked, with a line for each training it has in the month', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12');
    await user.click(await button(/^Aurora/));

    expect(await screen.findByRole('heading', { name: 'Aurora' })).toBeInTheDocument();
    // the timeline is the plain address
    expect(screen.getByTestId('address').textContent).toBe('?empresa=aurora');
    expect(screen.getByText('Empresa aberta até 06/01/2027')).toBeInTheDocument();
    // its line goes to the day the company closes, as the line of the company did
    expect(screen.getByRole('link', { name: 'SIPAT 2026' }).closest('li')).toHaveAttribute('title', 'Treinamento de 07/12 a 09/12, no calendário até 06/01/2027');
    expect(screen.getByRole('link', { name: 'SIPAT da filial' })).toHaveAttribute('href', '/platform/companies/aurora/treinamentos/branch');
    expect(api.getCalendarCompany).toHaveBeenCalledTimes(1);

    await user.click(await button('Mostrar todas'));
    expect(await button(/^Boreal/)).toBeInTheDocument();
  });

  it('keeps a company alone on the timeline of a month it is only open in, as its line there says', async () => {
    show('?mes=2027-01&empresa=aurora');
    expect(await screen.findByRole('heading', { name: 'Aurora' })).toBeInTheDocument();
    expect((await screen.findByRole('link', { name: 'SIPAT 2026' })).closest('li')).toHaveAttribute('title', 'Sem dia de treinamento neste mês, no calendário até 06/01/2027');
    // the training that ended in December is not of January, and nothing says the company has nothing there
    expect(screen.queryByRole('link', { name: 'SIPAT da filial' })).not.toBeInTheDocument();
    expect(screen.queryByText(/Nada desta empresa/)).not.toBeInTheDocument();
  });

  it('searches the lines of the month by name, and goes through them a page at a time', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCalendarPeriods).mockImplementation(async (month, _choice, page) => calendarPeriods(month, page.offset === 0 ? lines : [lines[1]], { total: 120, offset: page.offset }));
    show('?mes=2026-12');
    expect(await screen.findByText('Mostrando 1–100 de 120')).toBeInTheDocument();
    await user.click(await button('Próxima página'));
    await waitFor(() => expect(api.getCalendarPeriods).toHaveBeenLastCalledWith('2026-12', everything, { offset: 100, limit: 100, search: '' }));
    expect(await screen.findByText('Mostrando 101–120 de 120')).toBeInTheDocument();

    await user.type(screen.getByRole('searchbox', { name: 'Buscar empresa' }), 'bor');
    // a search starts from the first page again
    await waitFor(() => expect(api.getCalendarPeriods).toHaveBeenLastCalledWith('2026-12', everything, { offset: 0, limit: 100, search: 'bor' }));
  });

  it('chooses with Enter, on the timeline, the first line the name leaves in the month, and stays in it', async () => {
    const user = userEvent.setup();
    vi.mocked(api.getCalendarCompany).mockResolvedValue({ company: boreal, trainings: [heights] });
    show('?mes=2026-12');
    await user.type(await screen.findByRole('searchbox', { name: 'Buscar empresa' }), 'bor{Enter}');

    expect(await button('Boreal: buscar outra empresa')).toBeInTheDocument();
    expect(api.getCalendarCompany).toHaveBeenCalledWith('boreal', everything);
    // the company is the one of the line that was seen, not the first of that name in the whole calendar
    expect(api.findCalendarCompanies).not.toHaveBeenCalled();
    expect(screen.getByTestId('address').textContent).toBe('?empresa=boreal');
  });

  it('looks with Enter, on the timeline, in the other months when the month has no line of that name', async () => {
    const user = userEvent.setup();
    show('?mes=2026-03');
    await user.type(await screen.findByRole('searchbox', { name: 'Buscar empresa' }), 'auro{Enter}');

    expect(await screen.findByRole('heading', { name: 'Aurora' })).toBeInTheDocument();
    expect(api.findCalendarCompanies).toHaveBeenCalledWith('auro', everything);
    // the calendar went from March to the month in which the company has training, which is the current one
    expect(screen.getByTestId('address').textContent).toBe('?empresa=aurora');
  });

  it('says so when a month has no company, with the way to the nearest one that has', async () => {
    const user = userEvent.setup();
    show('?mes=2026-03');
    expect(await screen.findByText('Nenhuma empresa em março de 2026.')).toBeInTheDocument();
    await user.click(await button('Ir para dezembro de 2026'));
    expect(await button(/^Aurora/)).toBeInTheDocument();
  });

  it('draws in the weeks of a month of few companies a line for each one, which the key names', async () => {
    const user = userEvent.setup();
    show();
    const key = within(await screen.findByRole('list', { name: 'Empresas do mês' }));
    expect(key.getAllByRole('button').map(chip => chip.textContent)).toEqual(['Aurora', 'Boreal']);
    // the days still say how many are in training to who does not see the lines
    expect(await button(tuesday)).toBeInTheDocument();
    expect(screen.queryByText('Menos empresas')).not.toBeInTheDocument();

    await user.click(key.getByRole('button', { name: 'Aurora' }));
    expect(await button('segunda-feira, 07/12: Dia de treinamento')).toBeInTheDocument();
    expect(screen.getByTestId('address')).toHaveTextContent('empresa=aurora');
  });

  it('keeps the numbers in a month of more companies than there are lines to tell apart, and asks for no line', async () => {
    vi.mocked(api.getCalendarYear).mockResolvedValue(calendarYear({ '2026-12-07': 6, '2026-12-08': 2 }));
    show();
    expect(await button('segunda-feira, 07/12: 6 empresas em treinamento')).toHaveTextContent('76');
    expect(screen.getByText('Menos empresas')).toBeInTheDocument();
    expect(api.getCalendarPeriods).not.toHaveBeenCalled();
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
