import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { PlanProvider } from '@/plans/PlanContext';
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

describe('SIPAT builder on the Bronze plan', () => {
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
});
