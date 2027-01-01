import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { ReactElement } from 'react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { getLearningParticipantReport, getParticipantOutcomes } from '@/api';
import { getPartnerPanel, getPartnerPeople, getPartnerTrainings, listPartnerTrainingPeople, type PartnerTrainingLine } from './api';
import PartnerPeoplePage from './PartnerPeoplePage';
import PartnerTrainingsPage from './PartnerTrainingsPage';

vi.mock('./api', () => ({ getPartnerPanel: vi.fn(), getPartnerPeople: vi.fn(), getPartnerTrainings: vi.fn(), listPartnerTrainingPeople: vi.fn() }));
vi.mock('@/api', async original => ({
  ...(await original<typeof import('@/api')>()), getLearningParticipantReport: vi.fn(() => new Promise(() => {})), getParticipantOutcomes: vi.fn(() => new Promise(() => {})),
}));
afterEach(() => { cleanup(); vi.clearAllMocks(); });

const show = (page: ReactElement, address = '/') => render(<MemoryRouter initialEntries={[address]}>{page}</MemoryRouter>);
const line = (over: Partial<PartnerTrainingLine>): PartnerTrainingLine => ({
  companyId: 'c1', companyName: 'Dônima', logoReference: null, trainingId: 't1', title: 'SIPAT 2027', startsAt: '2027-01-11T03:00:00Z', endsAt: '2027-01-16T03:00:00Z', received: 31, finished: 12, ...over,
});

describe("what is behind the numbers of the partner's pages", () => {
  it('opens who finished a training and everyone who received it, and what one of them made of it', async () => {
    vi.mocked(getPartnerTrainings).mockResolvedValue([line({}), line({ trainingId: 't2', title: 'NR-35', companyId: 'c2', companyName: 'Triwatt', finished: 0 })]);
    vi.mocked(listPartnerTrainingPeople).mockResolvedValue({ totalCount: 2, items: [
      { id: 'u1', personId: 'u1', person: 'Ana Lima', login: 'ana', unit: 'Matriz', finishedAt: '2027-01-15T18:30:00Z' },
      { id: 'u2', personId: 'u2', person: 'Bruno Sá', login: 'bruno', unit: null, finishedAt: null },
    ] });
    const user = userEvent.setup();
    show(<PartnerTrainingsPage />);

    const [, sipat, nr35] = await screen.findAllByRole('row');
    // nobody finished it, so there is nobody to open
    expect(within(nr35).queryByRole('button', { name: '0' })).toBeNull();
    await user.click(within(sipat).getByRole('button', { name: 'de 31' }));
    const received = await screen.findByRole('dialog', { name: 'Receberam' });
    expect(received).toHaveAccessibleDescription('SIPAT 2027 · Dônima');
    expect(listPartnerTrainingPeople).toHaveBeenLastCalledWith('t1', false, expect.objectContaining({ sort: 'finishedAt', descending: false }));
    expect((await within(received).findAllByRole('row')).slice(1).map(row => row.textContent)).toEqual([expect.stringMatching(/Ana Lima.*15\/01/), expect.stringMatching(/Bruno Sá.*Ainda não$/)]);
    await user.keyboard('{Escape}');

    await user.click(within(sipat).getByRole('button', { name: '12' }));
    const finished = await screen.findByRole('dialog', { name: 'Concluíram' });
    expect(listPartnerTrainingPeople).toHaveBeenLastCalledWith('t1', true, expect.objectContaining({ sort: 'finishedAt', descending: true }));
    await user.click(await within(finished).findByRole('button', { name: /^Ana Lima/ }));
    // asked in the person's own company, and only of the training they were found in
    expect(getLearningParticipantReport).toHaveBeenCalledWith('u1', 'c1');
    expect(getParticipantOutcomes).toHaveBeenCalledWith('u1', 'c1');
  });

  it('lists the trainings of the company in the address', async () => {
    vi.mocked(getPartnerTrainings).mockResolvedValue([line({}), line({ trainingId: 't2', title: 'NR-35', companyId: 'c2', companyName: 'Triwatt' })]);
    show(<PartnerTrainingsPage />, '/?empresa=c2');

    expect((await screen.findAllByRole('row')).slice(1).map(row => row.textContent)).toEqual([expect.stringMatching(/^NR-35/)]);
    expect(screen.getByLabelText('Empresa')).toHaveValue('c2');
  });

  it('opens a person of a company with what they did there', async () => {
    vi.mocked(getPartnerPanel).mockResolvedValue({ partnerId: 'p1', name: 'Revenda Sul', companies: 1, people: 1, cards: [
      { id: 'c1', key: 'donima', name: 'Dônima', logoReference: null, plan: 'Ouro', people: 1, maxPeople: null, currentTraining: null, currentTrainingStartsAt: null, currentTrainingEndsAt: null, isActive: true }] });
    vi.mocked(getPartnerPeople).mockResolvedValue({ total: 1, page: 1, pageSize: 100, items: [
      { id: 'u1', name: 'Ana Lima', login: 'ana', companyId: 'c1', companyName: 'Dônima', unit: 'Matriz', administrator: false, isActive: true }] });
    const user = userEvent.setup();
    show(<PartnerPeoplePage />);

    await user.click(await screen.findByRole('button', { name: /Dônima/ }));
    await user.click(await screen.findByRole('button', { name: /^Ana Lima/ }));
    expect(await screen.findByRole('dialog', { name: 'Ana Lima' })).toBeVisible();
    expect(getLearningParticipantReport).toHaveBeenCalledWith('u1', 'c1');
  });
});
