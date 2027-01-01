import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import DrawEditor from '../editor/DrawEditor';
import DrawPage from '../DrawPage';

vi.mock('@/api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  listDrawTrainings: vi.fn(), getDraw: vi.fn(), listDrawUrn: vi.fn(), listUrnAhead: vi.fn(), previewDraw: vi.fn(),
  getLearningParticipantReport: vi.fn(), getParticipantOutcomes: vi.fn(),
}));

const training = { id: 't', title: 'SIPAT 2026', startsAt: '2026-12-07T03:00:00Z', endsAt: '2026-12-11T03:00:00Z' };
const someone = (id: string, person: string, chances: number, isActive = true) => ({ id, person, unit: isActive ? 'Matriz' : null, sector: null, daysDone: chances, chances, isActive });
const running = {
  id: 'd1', sipatEventId: 't', trainingTitle: 'SIPAT 2026', mode: 'Company', rule: 'Completed', chances: 'PerDay', prizes: 2, status: 'Running', createdAt: '2026-12-11T18:00:00Z',
  publishedAt: null, unitNames: [], people: 3, chancesTotal: 6, currentRound: 1, prizeList: [], urnCode: 'CODE', urnIntact: true, unitIds: [],
  rounds: [
    { index: 0, prize: 1, prizeName: null, unitId: null, unitName: null, left: 2, leftChances: 3, winner: { personId: 'ana', name: 'Ana Lima', unitName: 'Matriz', sectorName: null, daysDone: 3, prize: 1, prizeName: null }, skipped: false, absent: [] },
    { index: 1, prize: 2, prizeName: null, unitId: null, unitName: null, left: 2, leftChances: 3, winner: null, skipped: false, absent: [] },
  ],
} as unknown as api.Draw;

const Address = () => <output>{useLocation().search}</output>;
const panel = async (name: string) => within(await screen.findByRole('dialog', { name }));

beforeEach(() => {
  vi.mocked(api.listDrawTrainings).mockResolvedValue([{ ...training, draws: [{ id: 'd1', status: 'Running', mode: 'Company', unitNames: [], people: 3, createdAt: running.createdAt, publishedAt: null }] }]);
  vi.mocked(api.getDraw).mockResolvedValue(running);
  vi.mocked(api.listDrawUrn).mockImplementation(async (_, round) => {
    const items = [someone('ana', 'Ana Lima', 3), someone('bia', 'Bia Reis', 2), someone('gone', 'Pessoa desativada', 1, false)].slice(round === null ? 0 : 1);
    return { items, totalCount: items.length };
  });
  vi.mocked(api.getLearningParticipantReport).mockResolvedValue({ participantId: 'ana', displayName: 'Ana Lima', loginIdentifier: 'ana', tracks: [] });
  vi.mocked(api.getParticipantOutcomes).mockResolvedValue({ games: [], certificates: [] } as never);
});
afterEach(cleanup);

describe('who is in the urn of a draw', () => {
  it('opens from the list of draws, down to the person; who is not active any more has nothing to open', async () => {
    const user = userEvent.setup();
    render(<MemoryRouter initialEntries={['/admin/sorteio']}><DrawPage /><Address /></MemoryRouter>);

    await user.click(await screen.findByRole('button', { name: '3 pessoas na urna' }));
    const urn = await panel('Na urna');
    expect(await urn.findByText('Pessoa desativada')).toBeVisible();
    expect(urn.queryByRole('button', { name: 'Pessoa desativada' })).toBeNull();
    await user.click(urn.getByRole('button', { name: 'Ana Lima' }));
    expect((await panel('Ana Lima')).getByRole('button', { name: 'Voltar para Na urna' })).toBeVisible();
    expect(screen.getByRole('status', { hidden: true })).toHaveTextContent('?detalhe=urna_d1.pessoa_ana');
  });

  it('says, during the draw, who can still win the round and what each winner did', async () => {
    const user = userEvent.setup();
    render(<MemoryRouter initialEntries={['/admin/sorteio']}><DrawPage /></MemoryRouter>);
    await user.click(await screen.findByRole('button', { name: 'Continuar o sorteio' }));

    await user.click(await screen.findByRole('button', { name: '2 pessoas na urna' }));
    expect(await (await panel('Ainda na urna')).findByRole('button', { name: 'Bia Reis' })).toBeVisible();
    expect(api.listDrawUrn).toHaveBeenLastCalledWith('d1', 1, expect.anything());
    await user.keyboard('{Escape}');
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());

    await user.click(screen.getByRole('button', { name: 'Ana Lima' }));
    expect(await screen.findByRole('dialog', { name: 'Ana Lima' })).toBeVisible();
  });

  it('says, before the draw, who is in it with what was chosen so far, and leaves the choices as they were', async () => {
    vi.mocked(api.previewDraw).mockResolvedValue({
      wholeCompany: true, days: [{ id: 'dia-2', number: 2, title: 'Dia 2', date: '2099-12-08' }],
      units: [{ unitId: 'matriz', name: 'Matriz', people: 5, eligible: 3, chances: 3 }, { unitId: 'filial', name: 'Filial', people: 4, eligible: 2, chances: 2 }],
    });
    vi.mocked(api.listUrnAhead).mockResolvedValue({ items: [someone('bia', 'Bia Reis', 1)], totalCount: 1 });
    const user = userEvent.setup();
    render(<MemoryRouter><DrawEditor dayId="dia-2" onChanged={vi.fn()} onClose={vi.fn()} training={training} /></MemoryRouter>);
    await user.type(await screen.findByRole('textbox', { name: /Nome do sorteio/ }), 'Encerramento');
    await user.type(screen.getByRole('textbox', { name: 'Nome do 1º prêmio' }), 'Bicicleta');
    await user.click(screen.getByRole('button', { name: 'Continuar' }));
    await user.click(await screen.findByRole('checkbox', { name: /Filial/ }));
    await user.click(screen.getByRole('button', { name: 'Continuar' }));

    await user.click(await screen.findByRole('button', { name: '3 pessoas já estariam' }));
    expect(await (await panel('Na urna hoje')).findByRole('button', { name: 'Bia Reis' })).toBeVisible();
    expect(api.listUrnAhead).toHaveBeenLastCalledWith({ sipatEventId: 't', rule: 'Completed', chances: 'One', dayId: 'dia-2', unitIds: ['matriz'] }, expect.anything());
    await user.keyboard('{Escape}');
    expect(screen.getByRole('dialog', { name: 'Novo sorteio' })).toBeVisible();
    expect(screen.getByRole('button', { name: '3 pessoas já estariam' })).toBeVisible();
  });
});
