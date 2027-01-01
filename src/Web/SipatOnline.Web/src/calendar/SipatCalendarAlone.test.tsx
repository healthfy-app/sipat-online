import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { calendarCompany as company, calendarPeriod as period, calendarPeriods, calendarTraining as training, calendarYear } from '@/test/calendarSample';
import SipatCalendarPage from './SipatCalendarPage';

// the day the samples were read on: the current month is the plain address, whatever the day the tests run on
vi.mock('@/access/dates', async importOriginal => ({ ...(await importOriginal<typeof import('@/access/dates')>()), brasiliaToday: () => '2026-12-28' }));
vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSipatCalendar: vi.fn(), getCalendarYear: vi.fn(), getCalendarDay: vi.fn(), getCalendarCompany: vi.fn(), findCalendarCompanies: vi.fn(), getCalendarPeriods: vi.fn(),
}));

const aurora = company('aurora', { name: 'Aurora', openUntil: '2027-01-06' });
const boreal = company('boreal', { name: 'Boreal' });
/** Aurora alone, as the server says it: the last training it has out carries the day the company closes. */
const sipat = training('sipat', 'aurora', '2026-12-07', '2026-12-18', { title: 'SIPAT 2026', heldOn: ['2026-12-07', '2026-12-08', '2026-12-09'], companyOpenUntil: '2027-01-06' });
const branch = training('branch', 'aurora', '2026-12-07', '2026-12-08', { title: 'SIPAT da filial', heldOn: ['2026-12-07', '2026-12-08'] });
const heights = training('nr', 'boreal', '2026-12-08', '2026-12-08', { title: 'Trabalho em altura' });
const details: Record<string, api.CalendarCompanyDetail> = { aurora: { company: aurora, trainings: [sipat, branch] }, boreal: { company: boreal, trainings: [heights] } };
const lines = [period(aurora, ['2026-12-07', '2026-12-08', '2026-12-09'], '2027-01-06', { trainings: 2 }), period(boreal, ['2026-12-08'], '2026-12-08')];
const everything = { drafts: true, demos: false };

const show = (query: string) => render(<MemoryRouter initialEntries={[`/platform/calendario${query}`]}><SipatCalendarPage /></MemoryRouter>);
const button = (name: string | RegExp) => screen.findByRole('button', { name });
/** What is still to be done, done: an answer that came is followed to its end. */
const settled = () => new Promise(resolve => { window.setTimeout(resolve, 0); });

beforeEach(() => {
  vi.mocked(api.getCalendarYear).mockImplementation(async year => (year === 2026 ? calendarYear({ '2026-12-07': 1, '2026-12-08': 2, '2026-12-09': 1 }) : calendarYear({}, { year })));
  vi.mocked(api.getCalendarDay).mockImplementation(async day => ({ day, companies: [], trainings: [], onlyOpen: [] }));
  vi.mocked(api.getCalendarCompany).mockImplementation(async id => details[id]);
  vi.mocked(api.findCalendarCompanies).mockResolvedValue({ companies: [aurora], total: 1 });
  vi.mocked(api.getCalendarPeriods).mockImplementation(async month => calendarPeriods(month, month === '2026-12' ? lines : []));
});
afterEach(() => { cleanup(); vi.clearAllMocks(); });

describe('a company alone on the calendar of trainings', () => {
  it('stays on the timeline of a month it is only open in, as its line there says', async () => {
    show('?mes=2027-01&empresa=aurora&ver=linha');
    expect(await screen.findByRole('heading', { name: 'Aurora' })).toBeInTheDocument();
    expect((await screen.findByRole('link', { name: 'SIPAT 2026' })).closest('li')).toHaveAttribute('title', 'Sem dia de treinamento neste mês, no calendário até 06/01/2027');
    // the training that ended in December is not of January, and nothing says the company has nothing there
    expect(screen.queryByRole('link', { name: 'SIPAT da filial' })).not.toBeInTheDocument();
    expect(screen.queryByText(/Nada desta empresa/)).not.toBeInTheDocument();
  });

  it('gives its place on the timeline to what a name written in the search finds, once that has come', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12&empresa=aurora&ver=linha');
    expect(await screen.findByRole('heading', { name: 'Aurora' })).toBeInTheDocument();
    // alone, nothing draws the lines of the month: they are not asked for
    expect(api.getCalendarPeriods).not.toHaveBeenCalled();

    let answer: (found: api.CalendarPeriods) => void = () => undefined;
    vi.mocked(api.getCalendarPeriods).mockImplementationOnce(() => new Promise(resolve => { answer = resolve; }));
    await user.click(await button('Aurora: buscar outra empresa'));
    await user.type(await screen.findByRole('searchbox', { name: 'Buscar empresa' }), 'bor');
    await waitFor(() => expect(api.getCalendarPeriods).toHaveBeenCalledWith('2026-12', everything, { offset: 0, limit: 100, search: 'bor' }));
    // the company stays until what the name finds comes: nothing is emptied on the way
    expect(screen.getByRole('heading', { name: 'Aurora' })).toBeInTheDocument();

    answer(calendarPeriods('2026-12', [lines[1]]));
    await user.click(await button(/^Boreal/));
    expect(await screen.findByRole('heading', { name: 'Boreal' })).toBeInTheDocument();
    expect(await button('Boreal: buscar outra empresa')).toBeInTheDocument();
  });

  it('leaves the lines of the month whole when it is left, after the pointer chose it in their key', async () => {
    const user = userEvent.setup();
    show('?mes=2026-12');
    const chip = within(await screen.findByRole('list', { name: 'Empresas do mês' })).getByRole('button', { name: 'Aurora' });
    await user.hover(chip);
    // the pointer on a name leaves its line alone in sight: the other one steps back
    expect(document.querySelectorAll('.opacity-20').length).toBeGreaterThan(0);

    await user.click(chip);
    await user.click(await button('Mostrar todas'));
    expect(await screen.findByRole('list', { name: 'Empresas do mês' })).toBeInTheDocument();
    expect(document.querySelectorAll('.opacity-20')).toHaveLength(0);
  });

  it('is not taken away by what Enter was still looking for when it was chosen', async () => {
    const user = userEvent.setup();
    let answer: (found: api.CalendarPeriods) => void = () => undefined;
    // the first line of a name, which Enter asks for, takes its time; the lines on the screen come at once
    vi.mocked(api.getCalendarPeriods).mockImplementation((month, _choice, page) => (page.limit === 1
      ? new Promise(resolve => { answer = resolve; })
      : Promise.resolve(calendarPeriods(month, lines))));
    show('?mes=2026-12&ver=linha');
    await button(/^Boreal/);
    await user.type(screen.getByRole('searchbox', { name: 'Buscar empresa' }), 'aur{Enter}');
    await user.click(await button(/^Boreal/));
    expect(await screen.findByRole('heading', { name: 'Boreal' })).toBeInTheDocument();

    answer(calendarPeriods('2026-12', [lines[0]]));
    await settled();
    expect(api.getCalendarCompany).not.toHaveBeenCalledWith('aurora', everything);
    expect(screen.getByRole('heading', { name: 'Boreal' })).toBeInTheDocument();
  });

  it('gives the place of a page past the end of the lines, which got fewer, to the last page there is', async () => {
    const user = userEvent.setup();
    let total = 120;
    vi.mocked(api.getCalendarPeriods).mockImplementation(async (month, _choice, page) => calendarPeriods(month, page.offset < total ? lines : [], { total, offset: page.offset }));
    show('?mes=2026-12&ver=linha');
    expect(await screen.findByText('Mostrando 1–100 de 120')).toBeInTheDocument();

    total = 80;
    await user.click(await button('Próxima página'));
    expect(await screen.findByText('Mostrando 1–80 de 80')).toBeInTheDocument();
  });
});
