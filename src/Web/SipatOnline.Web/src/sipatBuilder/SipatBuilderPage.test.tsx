import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { answerBuilder } from '@/test/builder';
import { findIssues } from './builderIssues';
import SipatBuilderPage from './SipatBuilderPage';

vi.mock('@/api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSipatCatalog: vi.fn(), listSipatEvents: vi.fn(),
  getSipatEvent: async (id: string) => (await api.listSipatEvents(0, 100)).items.find(item => item.id === id) ?? null,
  listSipatPlans: vi.fn(), getSipatPlan: vi.fn(), saveSipatPlan: vi.fn(), listReadyTrainings: vi.fn(), takeReadyTraining: vi.fn(), launchSipat: vi.fn(), cancelSipatEvent: vi.fn(), getCompanyCapabilities: vi.fn(),
  getCompanyRegistry: vi.fn(), createSipatEvent: vi.fn(), countAudience: vi.fn(),
}));
// the one of the address comes from the same trainings the list answers
afterEach(cleanup);
beforeEach(answerBuilder);

function renderBuilder() {
  render(<MemoryRouter initialEntries={['/admin/sipats/s1']}>
    <Routes>
      <Route element={<SipatBuilderPage basePath="/admin/sipats" />} path="/admin/sipats/:sipatId" />
      <Route element={<p>Lista de SIPATs</p>} path="/admin/sipats" />
    </Routes>
  </MemoryRouter>);
}

describe('SIPAT builder', () => {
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

  it('keeps what was edited while "Salvar" was going, still to be saved', async () => {
    const day = { id: 'd1', title: 'Abertura', date: '2099-01-06', subject: null, videoIds: ['v1'], gameIds: [] };
    vi.mocked(api.getSipatPlan).mockResolvedValue([day]);
    let answer: () => void = () => undefined;
    vi.mocked(api.saveSipatPlan).mockReset().mockImplementation((_, days) => new Promise(resolve => { answer = () => resolve(days); }));
    renderBuilder();
    const title = await screen.findByRole('textbox', { name: 'Título do dia 1' });
    fireEvent.change(title, { target: { value: 'Sono' } });
    await userEvent.click(screen.getByRole('button', { name: /Salvar rascunho/ }));
    fireEvent.change(screen.getByRole('textbox', { name: 'Título do dia 1' }), { target: { value: 'Sono e fadiga' } });
    answer();
    await screen.findByText('Rascunho salvo.');
    expect(screen.getByRole('textbox', { name: 'Título do dia 1' })).toHaveValue('Sono e fadiga');
    // what was left unsaved goes by itself
    await waitFor(() => expect(api.saveSipatPlan).toHaveBeenCalledTimes(2), { timeout: 5000 });
  }, 10_000);

  it('goes on from the training it created when its days do not save, instead of creating another', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    try {
      const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
      // it keeps the name it was sent, which has the year of the day it is created on
      vi.mocked(api.createSipatEvent).mockReset().mockImplementation(async ({ title }) => ({ id: 'n1', tenantId: 't', title, description: null, startsAt: '2099-12-07T00:00:00Z', endsAt: '2099-12-12T00:00:00Z', status: 'Draft', createdAt: '2026-10-01T00:00:00Z' }));
      vi.mocked(api.saveSipatPlan).mockReset().mockRejectedValue(new Error('A data limite passa do prazo da empresa.'));
      render(<MemoryRouter initialEntries={['/admin/sipats/nova']}><Routes>
        <Route element={<SipatBuilderPage basePath="/admin/sipats" />} path="/admin/sipats/:sipatId" />
      </Routes></MemoryRouter>);
      fireEvent.change(await screen.findByLabelText('Data do primeiro dia'), { target: { value: '2099-12-07' } });
      await user.click(screen.getByRole('button', { name: 'Montar a grade' }));
      const title = await screen.findByRole('textbox', { name: 'Título do dia 1' });
      fireEvent.change(title, { target: { value: 'Abertura' } });
      await vi.advanceTimersByTimeAsync(3500);
      await waitFor(() => expect(api.saveSipatPlan).toHaveBeenCalledTimes(1));
      fireEvent.change(title, { target: { value: 'Abertura da semana' } });
      await vi.advanceTimersByTimeAsync(3500);
      await waitFor(() => expect(api.saveSipatPlan).toHaveBeenCalledTimes(2));
      expect(vi.mocked(api.saveSipatPlan).mock.calls.map(call => call[0])).toEqual(['n1', 'n1']);
      expect(api.createSipatEvent).toHaveBeenCalledTimes(1);
      // a reload opens the one that was created
      expect(window.location.pathname).toBe('/admin/sipats/n1');
    } finally {
      vi.useRealTimers();
      window.history.replaceState(null, '', '/');
    }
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

  it('calls the parts Módulo when no day has a date', async () => {
    vi.mocked(api.getSipatPlan).mockResolvedValue([{ id: 'd1', title: 'Abertura', date: null, subject: null, videoIds: ['v1'], gameIds: [] }]);
    renderBuilder();
    expect(await screen.findByRole('textbox', { name: 'Título do módulo 1' })).toBeVisible();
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
