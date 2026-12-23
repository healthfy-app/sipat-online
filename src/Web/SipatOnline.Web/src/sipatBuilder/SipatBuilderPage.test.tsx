import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { PlanProvider } from '@/plans/PlanContext';
import { UnitScopeProvider } from '@/trainings/unitScope';
import { findIssues } from './builderIssues';
import SipatBuilderPage from './SipatBuilderPage';

vi.mock('@/api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSipatCatalog: vi.fn(), listSipatEvents: vi.fn(), listSipatPlans: vi.fn(), getSipatPlan: vi.fn(), saveSipatPlan: vi.fn(), listReadyTrainings: vi.fn(), takeReadyTraining: vi.fn(), launchSipat: vi.fn(), cancelSipatEvent: vi.fn(), getCompanyCapabilities: vi.fn(),
  getCompanyRegistry: vi.fn(), createSipatEvent: vi.fn(), countAudience: vi.fn(),
}));
// the one of the address comes from the same trainings the list answers
vi.mock('./findSipatEvent', () => ({ findSipatEvent: async (id: string) => (await api.listSipatEvents(0, 100)).items.find(item => item.id === id) ?? null }));
afterEach(cleanup);

beforeEach(() => {
  vi.mocked(api.getSipatCatalog).mockResolvedValue({ courses: [], videos: [], games: [] });
  vi.mocked(api.listSipatEvents).mockResolvedValue({
    offset: 0, limit: 100, totalCount: 1,
    items: [{ id: 's1', tenantId: 't', title: 'SIPAT 2026', description: null, startsAt: '2026-11-09T00:00:00Z', endsAt: '2026-11-11T00:00:00Z', status: 'Draft', createdAt: '2026-10-01T00:00:00Z' }],
  });
  vi.mocked(api.listSipatPlans).mockResolvedValue([]);
  vi.mocked(api.getSipatPlan).mockResolvedValue([
    { id: 'd1', title: 'Abertura', date: '2026-11-09', subject: null, videoIds: ['v1'], gameIds: [] },
    { id: 'd2', title: '', date: '2026-11-10', subject: null, videoIds: [], gameIds: [] },
  ]);
  vi.mocked(api.saveSipatPlan).mockClear();
  vi.mocked(api.getCompanyRegistry).mockRejectedValue(new Error('sem cadastro'));
  vi.mocked(api.countAudience).mockRejectedValue(new Error('sem contagem'));
  vi.mocked(api.getCompanyCapabilities).mockResolvedValue({ customizeGrid: true, customBranding: true, customCertificate: true, quizzes: true, internalVideos: true, plan: 'Diamante' });
});

function renderBuilder() {
  render(<MemoryRouter initialEntries={['/admin/sipats/s1']}>
    <Routes>
      <Route element={<SipatBuilderPage basePath="/admin/sipats" />} path="/admin/sipats/:sipatId" />
      <Route element={<p>Lista de SIPATs</p>} path="/admin/sipats" />
    </Routes>
  </MemoryRouter>);
}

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

describe('SIPAT builder', () => {
  const bronze = { customizeGrid: false, customBranding: false, customCertificate: false, quizzes: false, internalVideos: false, chat: false, comments: false, plan: 'Bronze' as const };
  const onBronze = (address: string) => {
    vi.mocked(api.getCompanyCapabilities).mockResolvedValue(bronze);
    render(<MemoryRouter initialEntries={[address]}>
      <PlanProvider capabilities={bronze} companyName="Acme" settled>
        <Routes>
          <Route element={<SipatBuilderPage basePath="/admin/sipats" />} path="/admin/sipats/:sipatId" />
          <Route element={<p>Lista de SIPATs</p>} path="/admin/sipats" />
        </Routes>
      </PlanProvider>
    </MemoryRouter>);
  };

  it('on Bronze the training is the operation\'s: the company sees its grid, and what changes it offers the upgrade', async () => {
    onBronze('/admin/sipats/s1');
    expect(await screen.findByText(/Preparado pela SIPAT Online para a sua empresa/)).toBeVisible();
    expect(screen.getByText('Em preparação')).toBeVisible();
    for (const name of [/Publicar/, /Salvar/, /Usar este treinamento/]) expect(screen.queryByRole('button', { name })).not.toBeInTheDocument();
    expect(screen.queryByRole('textbox', { name: 'Título do dia 1' })).not.toBeInTheDocument();
    expect(screen.queryByRole('combobox', { name: 'Assunto do dia 1' })).not.toBeInTheDocument();
    expect(screen.queryByLabelText('Data do dia 1')).not.toBeInTheDocument();
    // everything is there, with a lock: the name and the date of the day, one day less or more, the sending of a video
    for (const [name, plan] of [[/^Abertura/, 'a partir do plano Prata'], [/^seg.* 09\/11/, 'a partir do plano Prata'], ['Remover o dia 1', 'a partir do plano Prata'],
      [/Adicionar dia/, 'a partir do plano Prata'], ['Mudar as datas do treinamento', 'a partir do plano Prata'], [/Enviar vídeo/, 'no plano Diamante']] as const) {
      await userEvent.click(screen.getAllByRole('button', { name })[0]);
      const dialog = await screen.findByRole('dialog');
      expect(dialog).toHaveTextContent(`Este conteúdo está disponível ${plan}`);
      expect(within(dialog).getByRole('link', { name: /Fazer upgrade para o/ })).toHaveAttribute('href', expect.stringContaining('api.whatsapp.com'));
      await userEvent.click(within(dialog).getByRole('button', { name: 'Fechar' }));
    }
    // building it is a demonstration: the whole board opens, and saving it offers the upgrade instead
    await userEvent.click(screen.getByRole('button', { name: 'Experimentar montar do meu jeito' }));
    expect(await screen.findByRole('textbox', { name: 'Título do dia 1' })).toBeEnabled();
    fireEvent.change(screen.getByRole('textbox', { name: 'Título do dia 1' }), { target: { value: 'Outro nome' } });
    await userEvent.click(screen.getByRole('button', { name: /Salvar rascunho/ }));
    expect(await screen.findByRole('dialog')).toHaveTextContent('Este conteúdo está disponível a partir do plano Prata');
    await userEvent.click(screen.getByRole('button', { name: 'Fechar' }));
    await userEvent.click(screen.getByRole('button', { name: /Sair da demonstração/ }));
    expect(await screen.findByRole('button', { name: /^Abertura/ })).toBeVisible();
    expect(api.saveSipatPlan).not.toHaveBeenCalled();
  });

  it('on Bronze a ready training of the operation is seen first, and used as it is', async () => {
    const video = (id: string, title: string) => ({ id, title, contentType: 'video/mp4', sizeBytes: 1, durationMilliseconds: 60_000, createdAt: '', fileUrl: '', status: 'Ready', processingError: null, hasSd480: false, checkpoints: [] });
    const videos = [video('v1', 'Postura'), video('v2', 'Sono')];
    vi.mocked(api.getSipatCatalog).mockResolvedValue({ courses: [], videos: videos.map(item => ({ video: item, courseCount: 1 })), games: [] } as never);
    vi.mocked(api.listReadyTrainings).mockResolvedValue([{ courseId: 'c1', title: 'SIPAT Essencial', coverUrl: null, videos: 2, durationMilliseconds: 120_000,
      days: [{ title: 'Boa postura', videoIds: ['v1'] }, { title: 'Sono e segurança', videoIds: ['v2'] }] }]);
    vi.mocked(api.takeReadyTraining).mockResolvedValue('s1');
    onBronze('/admin/sipats/nova?pronto=c1');
    expect(await screen.findByRole('heading', { name: 'SIPAT Essencial' })).toBeVisible();
    expect(screen.getByRole('button', { name: /^Boa postura/ })).toBeVisible();
    expect(screen.queryByLabelText('Data do dia 1')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Usar este treinamento' }));
    const dialog = await screen.findByRole('dialog');
    // a Friday: the second day is the Monday after it
    fireEvent.change(within(dialog).getByLabelText('Primeiro dia'), { target: { value: '2030-01-04' } });
    expect(dialog).toHaveTextContent(/07\/01/);
    await userEvent.click(within(dialog).getByRole('checkbox', { name: /Cada dia abre na sua data/ }));
    await userEvent.click(within(dialog).getByRole('button', { name: 'Publicar treinamento' }));
    expect(api.takeReadyTraining).toHaveBeenCalledWith({ courseId: 'c1', startsOn: '2030-01-04', endsOn: null, weekdaysOnly: true, opensByDay: true });
    expect(await screen.findByText(/Preparado pela SIPAT Online para a sua empresa/)).toBeVisible();
    expect(screen.getByText(/Treinamento publicado/)).toBeVisible();
  });

  it('on Bronze a new training is only a demonstration', async () => {
    onBronze('/admin/sipats/nova');
    expect(await screen.findByRole('region', { name: /Montar a própria SIPAT: demonstração/ })).toBeVisible();
    expect(await screen.findAllByRole('textbox', { name: /Título do dia/ })).toHaveLength(5);
    await userEvent.click(screen.getByRole('button', { name: /Sair da demonstração/ }));
    expect(await screen.findByText('Lista de SIPATs')).toBeVisible();
  });

  it('lists what is missing on each day, by position', () => {
    const issues = findIssues('', [
      { key: 'a', title: 'Abertura', date: '2026-11-09', subject: '', videos: ['v1'], games: [] },
      { key: 'b', title: ' ', date: '', subject: '', videos: [null], games: [] },
    ]);
    expect(issues.name).toBe('Dê um nome ao treinamento.');
    expect(issues.days).toEqual({ 1: ['Falta o slogan do dia.', 'Falta um assunto com vídeos.'] });
  });

  it('opens each day on its own date when asked to, says on each where it is, and asks for the date that is missing', async () => {
    const day = { id: 'd1', title: 'Abertura', date: '2020-01-06', subject: null, videoIds: ['v1'], gameIds: [] };
    vi.mocked(api.getSipatPlan).mockResolvedValue([day, { ...day, id: 'd2', title: 'Sono', date: '2099-01-07', videoIds: ['v2'] }]);
    vi.mocked(api.saveSipatPlan).mockImplementation(async (_, days) => days);
    renderBuilder();
    const choice = await screen.findByRole('group', { name: 'Liberação dos conteúdos' });
    expect(within(choice).getByRole('button', { name: 'Todos liberados' })).toHaveAttribute('aria-pressed', 'true');
    expect(screen.queryByText('Abre 07/01')).not.toBeInTheDocument();

    await userEvent.click(within(choice).getByRole('button', { name: 'Liberação progressiva' }));
    expect(screen.getByText('Aberto')).toBeVisible();
    expect(screen.getByText('Abre 07/01')).toBeVisible();
    fireEvent.change(screen.getByLabelText('Data do dia 2'), { target: { value: '' } });
    expect(screen.getByText('Sem data para abrir')).toBeVisible();
    expect(screen.getByText('Falta a data de 1 dia: cada um abre na sua.')).toBeVisible();
    await userEvent.click(screen.getByRole('button', { name: /Salvar rascunho/ }));
    expect(screen.getByText('Falta a data em que o dia abre.')).toBeVisible();
    expect(api.saveSipatPlan).not.toHaveBeenCalled();

    fireEvent.change(screen.getByLabelText('Data do dia 2'), { target: { value: '2099-01-08' } });
    await userEvent.click(screen.getByRole('button', { name: /Salvar rascunho/ }));
    await waitFor(() => expect(api.saveSipatPlan).toHaveBeenCalledWith('s1', expect.anything(), expect.anything(), true));
  });

  it('asks how the days open where a new training is set up, with all of them at once already chosen', async () => {
    render(<MemoryRouter initialEntries={['/admin/sipats/nova']}><Routes>
      <Route element={<SipatBuilderPage basePath="/admin/sipats" />} path="/admin/sipats/:sipatId" />
    </Routes></MemoryRouter>);
    const choice = await screen.findByRole('group', { name: 'Como os dias abrem para os participantes?' });
    expect(within(choice).getByRole('radio', { name: 'Todos liberados' })).toBeChecked();
    fireEvent.change(screen.getByLabelText('Data do primeiro dia'), { target: { value: '2099-12-07' } });
    await userEvent.click(within(choice).getByRole('radio', { name: 'Liberação progressiva' }));
    expect(choice).toHaveTextContent('O dia 1 abre em 07/12 e o dia 5 em 11/12, à meia-noite de Brasília. Todos ficam abertos até 11/12.');
    await userEvent.click(screen.getByRole('button', { name: 'Montar a grade' }));
    expect(screen.getByRole('button', { name: 'Liberação progressiva' })).toHaveAttribute('aria-pressed', 'true');
    expect(screen.getByText('Abre 11/12')).toBeVisible();
  });

  it('marks the incomplete day on the grid instead of saving', async () => {
    renderBuilder();
    await userEvent.click(await screen.findByRole('button', { name: /Publicar/ }));

    expect(screen.getByRole('alert')).toHaveTextContent('1 dia precisa de ajuste antes de salvar.');
    expect(screen.getByText('Falta o slogan do dia.')).toBeVisible();
    expect(screen.getByText('Falta um assunto com vídeos.')).toBeVisible();
    expect(screen.getByRole('textbox', { name: 'Título do dia 2' })).toHaveAttribute('aria-invalid', 'true');
    expect(api.saveSipatPlan).not.toHaveBeenCalled();
  });

  it('puts a removed day back with undo', async () => {
    renderBuilder();
    await userEvent.click(await screen.findByRole('button', { name: 'Remover o dia 1' }));
    expect(screen.queryByDisplayValue('Abertura')).not.toBeInTheDocument();

    const bar = screen.getAllByRole('status').find(item => item.textContent?.includes('"Abertura" removido.'));
    if (!bar) throw new Error('the undo bar is missing');
    await userEvent.click(within(bar).getByRole('button', { name: /Desfazer/ }));

    expect(screen.getByRole('textbox', { name: 'Título do dia 1' })).toHaveValue('Abertura');
  });

  it('keeps only save and publish in view; ending the SIPAT is in the menu and asks first', async () => {
    vi.mocked(api.cancelSipatEvent).mockResolvedValue({
      id: 's1', tenantId: 't', title: 'SIPAT 2026', description: null, startsAt: '2026-11-09T00:00:00Z', endsAt: '2026-11-11T00:00:00Z', status: 'Cancelled', createdAt: '2026-10-01T00:00:00Z',
    });
    renderBuilder();
    expect(await screen.findByRole('button', { name: /Salvar rascunho/ })).toBeVisible();
    expect(screen.queryByRole('button', { name: /Importar CSV/ })).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole('button', { name: 'Mais ações' }));
    await userEvent.click(await screen.findByRole('menuitem', { name: /Encerrar este treinamento/ }));
    expect(await screen.findByRole('dialog', { name: 'Encerrar "SIPAT 2026"?' })).toBeVisible();
    expect(api.cancelSipatEvent).not.toHaveBeenCalled();

    await userEvent.click(screen.getByRole('button', { name: /Encerrar treinamento/ }));
    expect(api.cancelSipatEvent).toHaveBeenCalledWith('s1');
    expect(await screen.findByText('Treinamento encerrado.')).toBeVisible();
  });

  it('calls the parts Módulo when no day has a date', async () => {
    vi.mocked(api.getSipatPlan).mockResolvedValue([{ id: 'd1', title: 'Abertura', date: null, subject: null, videoIds: ['v1'], gameIds: [] }]);
    renderBuilder();
    expect(await screen.findByRole('textbox', { name: 'Título do módulo 1' })).toBeVisible();
  });

  it('publishes beside another published training without warning', async () => {
    vi.mocked(api.listSipatEvents).mockResolvedValue({
      offset: 0, limit: 100, totalCount: 2,
      items: [
        { id: 's1', tenantId: 't', title: 'SIPAT 2026', description: null, startsAt: '2026-11-09T00:00:00Z', endsAt: '2026-11-11T00:00:00Z', status: 'Draft', createdAt: '2026-10-01T00:00:00Z' },
        { id: 's0', tenantId: 't', title: 'SIPAT 2025', description: null, startsAt: '2025-11-10T00:00:00Z', endsAt: '2025-11-15T00:00:00Z', status: 'Published', createdAt: '2025-10-01T00:00:00Z' },
      ],
    });
    vi.mocked(api.getSipatPlan).mockResolvedValue([{ id: 'd1', title: 'Abertura', date: '2026-11-09', subject: null, videoIds: ['v1'], gameIds: [] }]);
    renderBuilder();
    await userEvent.click(await screen.findByRole('button', { name: /Publicar/ }));
    // who gets it is said when it can be read, and publishing does not depend on it
    const dialog = await screen.findByRole('dialog', { name: 'Publicar "SIPAT 2026"?' });
    expect(dialog).toHaveTextContent('Cada dia é entregue a quem recebe.');
    expect(within(dialog).getByRole('button', { name: 'Publicar agora' })).toBeEnabled();
    expect(dialog).not.toHaveTextContent('deixa de aparecer');
  });

  it('asks before leaving through a link with unsaved changes', async () => {
    renderBuilder();
    await userEvent.type(await screen.findByRole('textbox', { name: 'Título do dia 2' }), 'Mãos seguras');
    await userEvent.click(screen.getByRole('link', { name: /Todos os treinamentos/ }));

    expect(await screen.findByRole('dialog', { name: 'Sair sem salvar?' })).toBeVisible();
    await userEvent.click(screen.getByRole('button', { name: 'Continuar editando' }));
    expect(screen.queryByText('Lista de SIPATs')).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole('link', { name: /Todos os treinamentos/ }));
    await userEvent.click(await screen.findByRole('button', { name: 'Sair sem salvar' }));
    expect(await screen.findByText('Lista de SIPATs')).toBeVisible();
  });

  describe('a published training', () => {
    const day = { id: 'd1', title: 'Abertura', date: '2026-11-09', subject: null, videoIds: ['v1'], gameIds: [] };
    const calls: string[] = [];
    function Editor() { return <p>Editor {JSON.stringify(useLocation().state)}</p>; }
    const open = async (days = [day]) => {
      vi.mocked(api.getSipatPlan).mockResolvedValue(days);
      const user = userEvent.setup();
      render(<MemoryRouter initialEntries={['/admin/sipats/s1']}><Routes>
        <Route element={<SipatBuilderPage basePath="/admin/sipats" />} path="/admin/sipats/:sipatId" />
        <Route element={<Editor />} path="/admin/sipats/:sipatId/editar" />
        <Route element={<p>Lista de SIPATs</p>} path="/admin/sipats" />
      </Routes></MemoryRouter>);
      await screen.findByRole('textbox', { name: 'Título do dia 1' });
      return user;
    };
    const button = () => screen.getByRole('button', { name: 'Salvar e atualizar participantes' });

    beforeEach(() => {
      calls.length = 0;
      vi.mocked(api.listSipatEvents).mockResolvedValue({
        offset: 0, limit: 100, totalCount: 1,
        items: [{ id: 's1', tenantId: 't', title: 'SIPAT 2026', description: null, startsAt: '2026-11-09T00:00:00Z', endsAt: '2026-11-11T00:00:00Z', status: 'Published', createdAt: '2026-10-01T00:00:00Z' }],
      });
      vi.mocked(api.saveSipatPlan).mockImplementation(async (_, days) => { calls.push('saved'); return days; });
      vi.mocked(api.launchSipat).mockReset().mockImplementation(async () => { calls.push('delivered'); return { days: 1, created: 0, updated: 1, kept: 0, over: false }; });
    });

    it('has one button, with one name, that saves the screen and then updates the participants', async () => {
      const user = await open();
      expect(button()).toBeEnabled();
      await user.type(screen.getByRole('textbox', { name: 'Título do dia 1' }), '!');
      await user.click(button());
      expect(await screen.findByText('Salvo e atualizado para os participantes.')).toBeVisible();
      expect(calls).toEqual(['saved', 'delivered']);
      expect(vi.mocked(api.saveSipatPlan).mock.lastCall?.[1][0]).toMatchObject({ title: 'Abertura!' });
      // with nothing to save it does the very same
      await user.click(button());
      await waitFor(() => expect(calls).toEqual(['saved', 'delivered', 'saved', 'delivered']));
    });

    it('says that it is saved when the participants could not be updated, and leaves only with both done', async () => {
      vi.mocked(api.launchSipat).mockRejectedValueOnce(new Error('O dia "Abertura" não tem vídeos.'));
      const user = await open();
      await user.type(screen.getByRole('textbox', { name: 'Título do dia 1' }), '!');
      await user.click(screen.getByRole('link', { name: /Todos os treinamentos/ }));
      expect(await screen.findByText(/nem chegaram aos participantes/)).toBeVisible();
      await user.click(screen.getByRole('button', { name: 'Salvar, atualizar e sair' }));
      expect(await screen.findByText('As alterações estão salvas, mas os participantes não foram atualizados: O dia "Abertura" não tem vídeos.')).toBeVisible();
      expect(screen.queryByText('Lista de SIPATs')).not.toBeInTheDocument();
      expect(screen.getByText('Participantes ainda não atualizados')).toBeVisible();

      // saved, and still it does not let go without saying what is missing
      await user.click(screen.getByRole('link', { name: /Todos os treinamentos/ }));
      expect(await screen.findByRole('dialog', { name: 'Sair sem atualizar os participantes?' })).toBeVisible();
      await user.click(screen.getByRole('button', { name: 'Atualizar e sair' }));
      expect(await screen.findByText('Lista de SIPATs')).toBeVisible();
      expect(calls).toEqual(['saved', 'saved', 'delivered']);
    });

    it('does the same when the pencil saves, and lets the editor deliver what could not go', async () => {
      let user = await open();
      await user.type(screen.getByRole('textbox', { name: 'Título do dia 1' }), '!');
      await user.click(screen.getByRole('button', { name: 'Mais opções' }));
      expect(await screen.findByText('Editor {"undelivered":false}')).toBeVisible();
      expect(calls).toEqual(['saved', 'delivered']);
      cleanup();

      calls.length = 0;
      user = await open([day, { ...day, id: 'd2', title: 'Sem vídeo ainda', date: '2026-11-10', videoIds: [] }]);
      await user.type(screen.getByRole('textbox', { name: 'Título do dia 1' }), '!');
      await user.click(screen.getByRole('button', { name: 'Mais opções' }));
      expect(await screen.findByText('Editor {"undelivered":true}')).toBeVisible();
      expect(calls).toEqual(['saved']);
    });
  });

  describe('extras', () => {
    const house = (id: string, ms = 60000) => ({
      courseCount: 1,
      video: {
        id, title: `Vídeo ${id}`, contentType: 'video/mp4', sizeBytes: 1, durationMilliseconds: ms, createdAt: '2026-11-10T12:00:00Z',
        fileUrl: `/videos/${id}`, checkpoints: [], status: 'Ready' as const, processingError: null, hasSd480: true,
      },
    });
    const extra = {
      courseCount: 1,
      video: { ...house('x1').video, title: 'Dicas do canal', provider: 'YouTube' as const, externalId: 'dQw4w9WgXcQ', fileUrl: '', durationMilliseconds: 0 },
    };

    it('keeps a day with 5 house videos and 1 extra valid and saves all 6 ids in order', async () => {
      const library = [house('a'), house('b'), house('c'), house('d'), house('e'), extra];
      vi.mocked(api.getSipatCatalog).mockResolvedValue({ courses: [], videos: library, games: [] });
      const ids = ['a', 'b', 'c', 'd', 'e', 'x1'];
      const plan = [{ id: 'd1', title: 'Abertura', date: '2026-11-09', subject: null, videoIds: ids, gameIds: [] }];
      vi.mocked(api.getSipatPlan).mockResolvedValue(plan);
      vi.mocked(api.saveSipatPlan).mockResolvedValue(plan);
      renderBuilder();

      const content = await screen.findByRole('group', { name: 'Conteúdo do dia 1' });
      expect(within(content).getAllByText('Extra')).toHaveLength(1);
      expect(within(content).getByText('YouTube')).toBeVisible();
      expect(screen.getByText('5 vídeos + 1 extra')).toBeVisible();
      expect(screen.getByText('0:05:00')).toBeVisible();

      await userEvent.type(screen.getByRole('textbox', { name: 'Título do dia 1' }), '!');
      await userEvent.click(screen.getByRole('button', { name: /Salvar rascunho/ }));
      await waitFor(() => expect(api.saveSipatPlan).toHaveBeenCalledWith('s1', [expect.objectContaining({ videoIds: ids })], expect.anything(), false));
    });
  });
});
