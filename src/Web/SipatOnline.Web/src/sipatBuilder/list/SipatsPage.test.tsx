import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { UnitScopeProvider } from '@/trainings/audience/unitScope';
import { PlanProvider } from '@/plans/PlanContext';
import SipatsPage from './SipatsPage';

vi.mock('@/api', async (importOriginal) => ({ ...(await importOriginal<typeof import('@/api')>()), listSipatEvents: vi.fn(), listSipatPlans: vi.fn(), reactivateSipatEvent: vi.fn(), createSipatEvent: vi.fn(), copySipatPlan: vi.fn(), launchSipat: vi.fn(), countAudience: vi.fn(), listAudiencePeople: vi.fn(), getCompanyRegistry: vi.fn().mockRejectedValue(new Error('sem cadastro')) }));
afterEach(() => { cleanup(); vi.useRealTimers(); });

const minas = { units: [{ id: 'minas', name: 'Minas Gerais', isActive: true, peopleCount: 300 }], sectors: [] };
const Address = () => { const { pathname, search } = useLocation(); return <p>{pathname}{search}</p>; };

const event = (id: string, title: string, startsAt: string, status: 'Draft' | 'Published' | 'Cancelled') =>
  ({ id, tenantId: 't', title, description: null, startsAt, endsAt: new Date(new Date(startsAt).getTime() + 5 * 86_400_000).toISOString(), status, createdAt: startsAt });
/** A day inside the week of the trainings that start on 2026-11-09: they are in progress, which is what the list opens on. */
const duringTheWeek = () => { vi.useFakeTimers({ toFake: ['Date'] }); vi.setSystemTime(new Date('2026-11-11T12:00:00Z')); };

describe('SIPATs of a company', () => {
  it('lists them by year, newest first, with status and the days built', async () => {
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(new Date('2026-11-11T12:00:00Z'));
    vi.mocked(api.listSipatEvents).mockResolvedValue({
      offset: 0, limit: 100, totalCount: 3,
      items: [
        event('a', 'SIPAT 2025', '2025-11-10T00:00:00Z', 'Cancelled'),
        event('b', 'SIPAT 2026', '2026-11-09T00:00:00Z', 'Published'),
        event('c', 'SIPAT 2027', '2027-03-01T00:00:00Z', 'Draft'),
      ],
    });
    vi.mocked(api.listSipatPlans).mockResolvedValue([{ sipatEventId: 'b', days: 5, videos: 18 }]);
    render(<MemoryRouter><SipatsPage basePath="/admin/sipats" /></MemoryRouter>);

    // the list opens on all of them, so a new draft shows up right away
    expect(await screen.findByRole('link', { name: 'Abrir SIPAT 2026' })).toBeVisible();

    const first = await screen.findByRole('region', { name: 'Treinamentos de 2027' });
    const second = screen.getByRole('region', { name: 'Treinamentos de 2026' });
    const third = screen.getByRole('region', { name: 'Treinamentos de 2025' });
    expect(first.compareDocumentPosition(second) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(second.compareDocumentPosition(third) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(within(second).getByText('Em andamento')).toBeVisible();
    expect(within(second).getByText('5 dias · 18 vídeos')).toBeVisible();
    expect(within(first).getByText('Rascunho')).toBeVisible();
    expect(within(first).getByText('Dias ainda não montados')).toBeVisible();
    expect(screen.getByRole('link', { name: 'Abrir SIPAT 2026' })).toHaveAttribute('href', '/admin/sipats/b');
    expect(screen.getByRole('link', { name: 'Novo treinamento' })).toHaveAttribute('href', '/admin/sipats/nova');
  });

  it('says on the card who the training is for, the whole company too', async () => {
    duringTheWeek();
    vi.mocked(api.listSipatEvents).mockResolvedValue({
      offset: 0, limit: 100, totalCount: 2,
      items: [event('a', 'LGPD', '2026-11-09T00:00:00Z', 'Published'), event('b', 'SIPAT geral', '2026-11-09T00:00:00Z', 'Published')],
    });
    vi.mocked(api.listSipatPlans).mockResolvedValue([
      { sipatEventId: 'a', days: 1, videos: 2, targets: [{ unitId: 'minas', sectorId: 'hr' }, { unitId: 'sp', sectorId: 'it' }] },
      { sipatEventId: 'b', days: 1, videos: 2, targets: [] },
    ]);
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({
      units: [{ id: 'minas', name: 'Minas Gerais', isActive: true, peopleCount: 3 }, { id: 'sp', name: 'São Paulo', isActive: true, peopleCount: 2 }],
      sectors: [{ id: 'hr', name: 'RH', isActive: true, peopleCount: 1 }, { id: 'it', name: 'TI', isActive: true, peopleCount: 1 }],
    });
    render(<MemoryRouter><SipatsPage basePath="/admin/treinamentos" /></MemoryRouter>);

    expect(await screen.findByText('Minas Gerais › RH · São Paulo › TI')).toBeVisible();
    expect(screen.getByText('Empresa inteira')).toBeVisible();
  });

  it('says nothing about who it is for in a company without units', async () => {
    duringTheWeek();
    vi.mocked(api.listSipatEvents).mockResolvedValue({ offset: 0, limit: 100, totalCount: 1, items: [event('b', 'SIPAT geral', '2026-11-09T00:00:00Z', 'Published')] });
    vi.mocked(api.listSipatPlans).mockResolvedValue([{ sipatEventId: 'b', days: 1, videos: 2, targets: [] }]);
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ units: [], sectors: [] });
    render(<MemoryRouter><SipatsPage basePath="/admin/treinamentos" /></MemoryRouter>);
    expect(await screen.findByRole('link', { name: 'Abrir SIPAT geral' })).toBeVisible();
    expect(screen.queryByText('Empresa inteira')).not.toBeInTheDocument();
  });

  it('a copy is for the same people, asked of the server, and opens its "Para quem"', async () => {
    const user = userEvent.setup();
    duringTheWeek();
    vi.mocked(api.listSipatEvents).mockResolvedValue({ offset: 0, limit: 100, totalCount: 1, items: [event('a', 'SIPAT Minas', '2026-11-09T00:00:00Z', 'Published')] });
    vi.mocked(api.listSipatPlans).mockResolvedValue([{ sipatEventId: 'a', days: 1, videos: 2, targets: [{ unitId: 'minas', sectorId: null }] }]);
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(minas);
    vi.mocked(api.createSipatEvent).mockResolvedValue(event('copia', 'SIPAT Minas (cópia)', '2026-11-11T00:00:00Z', 'Draft'));
    vi.mocked(api.copySipatPlan).mockResolvedValue([]);
    render(<MemoryRouter initialEntries={['/admin/treinamentos']}><Routes>
      <Route element={<SipatsPage basePath="/admin/treinamentos" />} path="/admin/treinamentos" />
      <Route element={<Address />} path="/admin/treinamentos/:sipatId" />
    </Routes></MemoryRouter>);

    await user.click(await screen.findByRole('button', { name: 'Duplicar SIPAT Minas' }));
    expect(await screen.findByText('/admin/treinamentos/copia?para-quem=1')).toBeVisible();
    expect(vi.mocked(api.createSipatEvent).mock.calls[0][0]).toMatchObject({ title: 'SIPAT Minas (cópia)', audienceFrom: 'a' });
    expect(api.copySipatPlan).toHaveBeenCalledWith('copia', 'a');
  });

  it('publishing says to whom and to how many before it goes', async () => {
    const user = userEvent.setup();
    duringTheWeek();
    vi.mocked(api.listSipatEvents).mockResolvedValue({ offset: 0, limit: 100, totalCount: 1, items: [event('a', 'SIPAT Minas', '2026-11-09T00:00:00Z', 'Draft')] });
    vi.mocked(api.listSipatPlans).mockResolvedValue([{ sipatEventId: 'a', days: 1, videos: 2, targets: [{ unitId: 'minas', sectorId: null }] }]);
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(minas);
    vi.mocked(api.countAudience).mockResolvedValue({ receiving: 300, leftOutUnplaced: 0 });
    vi.mocked(api.launchSipat).mockResolvedValue({ days: 1, created: 300, updated: 0, kept: 0, over: false } as never);
    render(<MemoryRouter><SipatsPage basePath="/admin/treinamentos" /></MemoryRouter>);

    await user.click(await screen.findByRole('button', { name: 'Mais ações de SIPAT Minas' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Publicar' }));
    const dialog = await screen.findByRole('dialog', { name: 'Publicar "SIPAT Minas"?' });
    await waitFor(() => expect(dialog).toHaveTextContent('Publicar para Minas Gerais: 300 pessoas recebem agora.'));
    // who they are opens over the question, and closing it is not an answer
    vi.mocked(api.listAudiencePeople).mockResolvedValue({ totalCount: 300, items: [{ id: 'ana', person: 'Ana Lima', login: 'ana', unit: 'Minas Gerais', sector: null }] });
    await user.click(within(dialog).getByRole('button', { name: '300 pessoas' }));
    expect(await within(await screen.findByRole('dialog', { name: 'Quem vai receber' })).findByRole('button', { name: /^Ana Lima/ })).toBeVisible();
    expect(api.listAudiencePeople).toHaveBeenCalledWith([{ unitId: 'minas', sectorId: null }], false, expect.anything());
    await user.keyboard('{Escape}');
    expect(api.launchSipat).not.toHaveBeenCalled();
    await user.click(within(screen.getByRole('dialog', { name: 'Publicar "SIPAT Minas"?' })).getByRole('button', { name: 'Publicar agora' }));
    await waitFor(() => expect(api.launchSipat).toHaveBeenCalledWith('a'));
  });

  it('with a unit chosen at the top, shows its trainings and the ones of the whole company', async () => {
    duringTheWeek();
    localStorage.setItem('sipat:unit:acme', 'sp');
    vi.mocked(api.listSipatEvents).mockResolvedValue({
      offset: 0, limit: 100, totalCount: 3,
      items: [event('a', 'SIPAT Minas', '2026-11-09T00:00:00Z', 'Published'), event('b', 'SIPAT geral', '2026-11-09T00:00:00Z', 'Published'), event('c', 'SIPAT São Paulo', '2026-11-09T00:00:00Z', 'Published')],
    });
    vi.mocked(api.listSipatPlans).mockResolvedValue([
      { sipatEventId: 'a', days: 1, videos: 2, targets: [{ unitId: 'minas', sectorId: null }] },
      { sipatEventId: 'b', days: 1, videos: 2, targets: [] },
      { sipatEventId: 'c', days: 1, videos: 2, targets: [{ unitId: 'sp', sectorId: 'it' }] },
    ]);
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({
      units: [{ id: 'minas', name: 'Minas Gerais', isActive: true, peopleCount: 3 }, { id: 'sp', name: 'São Paulo', isActive: true, peopleCount: 2 }],
      sectors: [{ id: 'it', name: 'TI', isActive: true, peopleCount: 1 }],
    });
    render(<MemoryRouter><UnitScopeProvider enabled scopeKey="acme"><SipatsPage basePath="/admin/treinamentos" /></UnitScopeProvider></MemoryRouter>);

    expect(await screen.findByRole('link', { name: 'Abrir SIPAT geral' })).toBeVisible();
    await waitFor(() => expect(screen.queryByRole('link', { name: 'Abrir SIPAT Minas' })).not.toBeInTheDocument());
    expect(screen.getByRole('link', { name: 'Abrir SIPAT São Paulo' })).toBeVisible();
    localStorage.clear();
  });

  it('shows a cancelled SIPAT disabled, with a way to bring it back as a draft', async () => {
    const user = userEvent.setup();
    vi.mocked(api.listSipatEvents).mockResolvedValue({
      offset: 0, limit: 100, totalCount: 1, items: [event('a', 'SIPAT 2026', '2026-11-09T00:00:00Z', 'Cancelled')],
    });
    vi.mocked(api.listSipatPlans).mockResolvedValue([]);
    vi.mocked(api.reactivateSipatEvent).mockResolvedValue(event('a', 'SIPAT 2026', '2026-11-09T00:00:00Z', 'Draft'));
    render(<MemoryRouter><SipatsPage basePath="/admin/sipats" /></MemoryRouter>);

    // the list opens on every training: an ended one is there, with its actions
    expect(await screen.findByRole('link', { name: 'Abrir SIPAT 2026' })).toHaveAttribute('href', '/admin/sipats/a');

    await user.click(screen.getByRole('button', { name: 'Mais ações de SIPAT 2026' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Reativar' }));
    expect(api.reactivateSipatEvent).toHaveBeenCalledWith('a');
    expect(await screen.findByRole('status')).toHaveTextContent('voltou como rascunho');
  });
});

describe('SIPATs of a company with a term', () => {
  const caps = (closed: boolean): api.CompanyCapabilities => ({ customizeGrid: true, customBranding: true, customCertificate: true, quizzes: true, internalVideos: true, plan: 'Diamante', accessUntil: '2027-01-15', closed });
  const open = (operator = false, closed = false) => render(<MemoryRouter><PlanProvider capabilities={caps(closed)} companyName="Aurora" operator={operator} settled>
    <SipatsPage basePath="/admin/treinamentos" /></PlanProvider></MemoryRouter>);
  const ended = () => {
    vi.mocked(api.reactivateSipatEvent).mockReset();
    vi.useFakeTimers({ toFake: ['Date'] }); vi.setSystemTime(new Date('2027-01-10T12:00:00Z'));
    vi.mocked(api.listSipatEvents).mockResolvedValue({ offset: 0, limit: 100, totalCount: 1, items: [event('a', 'SIPAT Aurora', '2026-11-09T00:00:00Z', 'Cancelled')] });
    vi.mocked(api.listSipatPlans).mockResolvedValue([{ sipatEventId: 'a', days: 1, videos: 2, targets: [] }]);
  };

  it('ended training: edit, reactivate and delete locked, duplicate free', async () => {
    const user = userEvent.setup();
    ended();
    open();
    expect(await screen.findByRole('link', { name: 'Abrir SIPAT Aurora' })).toBeVisible();
    // the pencil explains instead of opening the editor
    await user.click(screen.getByRole('button', { name: /Editar treinamento: SIPAT Aurora/ }));
    expect(await screen.findByRole('dialog')).toHaveTextContent('Este treinamento já terminou');
    await user.keyboard('{Escape}');
    await user.click(screen.getByRole('button', { name: 'Mais ações de SIPAT Aurora' }));
    await user.click(await screen.findByRole('menuitem', { name: /Reativar/ }));
    expect(api.reactivateSipatEvent).not.toHaveBeenCalled();
    expect(await screen.findByRole('dialog')).toHaveTextContent('Este treinamento já terminou');
    await user.keyboard('{Escape}');
    // the copy is free
    expect(screen.getByRole('button', { name: 'Duplicar SIPAT Aurora' })).not.toBeDisabled();
    expect(screen.queryByRole('button', { name: /Duplicar SIPAT Aurora.*Prata/ })).not.toBeInTheDocument();
  });

  it('the operator inside an ended company has no locks', async () => {
    const user = userEvent.setup();
    ended();
    vi.mocked(api.reactivateSipatEvent).mockResolvedValue(event('a', 'SIPAT Aurora', '2026-11-09T00:00:00Z', 'Draft'));
    open(true, true);
    await screen.findByRole('link', { name: 'Abrir SIPAT Aurora' });
    await user.click(screen.getByRole('button', { name: 'Mais ações de SIPAT Aurora' }));
    await user.click(await screen.findByRole('menuitem', { name: /Reativar/ }));
    expect(api.reactivateSipatEvent).toHaveBeenCalledWith('a');
  });

  it('a closed company: new training is a padlock that explains', async () => {
    const user = userEvent.setup();
    ended();
    open(false, true);
    await screen.findByRole('link', { name: 'Abrir SIPAT Aurora' });
    expect(screen.queryByRole('link', { name: 'Novo treinamento' })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: /Novo treinamento/ }));
    expect(await screen.findByRole('dialog')).toHaveTextContent('A SIPAT da Aurora terminou em 15/01/2027.');
  });

  // its last day is 13/11: the panel saved the end as 14/11 00:00 UTC, which is 21:00 of the 13th in Brasília
  it.each([
    ['23:59 of its last day in Brasília', '2026-11-14T02:59:00Z', 'Editar treinamento'],
    ['the Brasília midnight after it', '2026-11-14T03:00:00Z', 'Editar treinamento (a SIPAT terminou)'],
  ])('a training is frozen only from the Brasília midnight after its last day: %s', async (_, now, title) => {
    vi.useFakeTimers({ toFake: ['Date'] }); vi.setSystemTime(new Date(now));
    vi.mocked(api.listSipatEvents).mockResolvedValue({ offset: 0, limit: 100, totalCount: 1, items: [event('a', 'SIPAT Aurora', '2026-11-09T00:00:00Z', 'Published')] });
    vi.mocked(api.listSipatPlans).mockResolvedValue([{ sipatEventId: 'a', days: 1, videos: 2, targets: [] }]);
    open();
    await screen.findByRole('link', { name: 'Abrir SIPAT Aurora' });
    expect(screen.getByRole('button', { name: /Editar treinamento: SIPAT Aurora/ })).toHaveAttribute('title', title);
  });
});
