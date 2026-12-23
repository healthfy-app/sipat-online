import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { answerBuilder } from '@/test/builder';
import SipatBuilderPage from './SipatBuilderPage';

vi.mock('@/api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSipatCatalog: vi.fn(), listSipatEvents: vi.fn(), listSipatPlans: vi.fn(), getSipatPlan: vi.fn(), saveSipatPlan: vi.fn(), listReadyTrainings: vi.fn(), takeReadyTraining: vi.fn(), launchSipat: vi.fn(), cancelSipatEvent: vi.fn(), getCompanyCapabilities: vi.fn(),
  getCompanyRegistry: vi.fn(), createSipatEvent: vi.fn(), countAudience: vi.fn(),
}));
// the one of the address comes from the same trainings the list answers
vi.mock('./findSipatEvent', () => ({ findSipatEvent: async (id: string) => (await api.listSipatEvents(0, 100)).items.find(item => item.id === id) ?? null }));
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

describe('saving and publishing in the SIPAT builder', () => {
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
});
