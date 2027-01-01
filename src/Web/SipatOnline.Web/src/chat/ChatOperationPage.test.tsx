import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { leftInPortuguese } from '@/test/spanish';
import ChatOperationPage from './ChatOperationPage';

vi.mock('@/api', async importOriginal => {
  const actual = await importOriginal<typeof import('@/api')>();
  return Object.fromEntries(Object.entries(actual).map(([name, value]) => [name, typeof value === 'function' ? vi.fn() : value]));
});

const row = (over: Partial<api.HelpRow> = {}): api.HelpRow => ({
  id: 8, subject: 'certificado', status: 'waiting', excerpt: 'O certificado saiu sem nome', requester: 'Rita do RH', picture: null, unit: null, company: 'Damare', companyId: 'c1', toOperation: true,
  openedAt: '2026-11-30T20:00:00Z', lastMessageAt: '2026-11-30T20:00:00Z', waitingSince: '2026-11-30T20:00:00Z', unread: false, ...over,
});
const message = (id: number, body: string, over: Partial<api.HelpMessage> = {}): api.HelpMessage => ({
  id, side: 'requester', author: 'Rita do RH', picture: null, mine: false, body, sentAt: '2026-11-30T20:00:00Z', by: null, ...over,
});
const thread = (over: Partial<api.HelpThread> = {}): api.HelpThread => ({
  id: 8, subject: 'certificado', status: 'waiting', toOperation: true, asking: false, canAnswer: true, openedAt: '2026-11-30T20:00:00Z', waitingSince: '2026-11-30T20:00:00Z',
  requester: 'Rita do RH', picture: null, unit: null, sector: null, company: 'Damare', companyId: 'c1', page: 'Identidade visual', device: 'Chrome 142, Windows', origin: null, support: null,
  articleId: null, messages: [message(1, 'O certificado saiu sem nome')], ...over,
});
const desk = (over: Partial<api.SupportDesk> = {}): api.SupportDesk => ({
  counts: { waiting: 1, answered: 0, closed: 0, participants: 3 }, companies: [{ id: 'c1', name: 'Damare' }, { id: 'c2', name: 'Acme' }], items: [row()], more: false, ...over,
});
const article = (over: Partial<api.HelpArticleRow> = {}): api.HelpArticleRow => ({
  id: 'a', question: 'O vídeo trava. E agora?', answer: 'Use o wi-fi.', subject: 'video', audience: 'everyone', published: true, updatedAt: '2026-11-30T20:00:00Z', ...over,
});

const show = () => render(<MemoryRouter><ChatOperationPage /></MemoryRouter>);

beforeEach(() => {
  vi.mocked(api.listChatCompanies).mockResolvedValue([{ id: 'c1', name: 'Damare', plan: 'Bronze', inPlan: false, enabled: false, help: true, units: [] }]);
  vi.mocked(api.listChatWords).mockResolvedValue([]);
  vi.mocked(api.listSupportDesk).mockResolvedValue(desk());
  vi.mocked(api.getSupportRequest).mockResolvedValue(thread());
  vi.mocked(api.getFaqDesk).mockResolvedValue({ items: [], demand: [], days: 90 });
});
afterEach(() => { cleanup(); vi.clearAllMocks(); vi.restoreAllMocks(); });

describe('the companies in the chat of the operation', () => {
  it('says which plan has the groups, in Spanish too', async () => {
    show();
    await userEvent.setup().click(await screen.findByRole('tab', { name: /^Empresas/ }));
    expect(leftInPortuguese(await screen.findByText(/^Os grupos do chat fazem parte do plano/))).toEqual([]);
  });
});

describe('the support in the chat of the operation', () => {
  it('answers a company, and makes a frequent question out of what it asked', async () => {
    const answered = thread({ status: 'answered', waitingSince: null, messages: [message(1, 'O certificado saiu sem nome'), message(2, 'Corrigido. Baixe de novo.', { side: 'operation', author: 'Equipe SIPAT Online', mine: true })] });
    vi.mocked(api.answerSupport).mockResolvedValue(answered);
    vi.mocked(api.saveFaq).mockResolvedValue(article());
    show();
    const user = userEvent.setup();

    expect(await screen.findByRole('tab', { name: /^Suporte/ })).toHaveAttribute('aria-selected', 'true');
    await user.click(await screen.findByRole('button', { name: /O certificado saiu sem nome/ }));
    expect(await screen.findByText('Identidade visual')).toBeVisible();
    await user.type(screen.getByLabelText('Mensagem'), 'Corrigido. Baixe de novo.');
    await user.click(screen.getByRole('button', { name: 'Enviar' }));
    expect(api.answerSupport).toHaveBeenCalledWith(8, 'Corrigido. Baixe de novo.');
    expect(await screen.findByText('Corrigido. Baixe de novo.')).toBeVisible();

    await user.click(screen.getByRole('button', { name: 'Virar pergunta frequente' }));
    const dialog = screen.getByRole('dialog', { name: 'Nova pergunta frequente' });
    expect(within(dialog).getByLabelText('Pergunta')).toHaveValue('O certificado saiu sem nome');
    expect(within(dialog).getByLabelText('Resposta')).toHaveValue('Corrigido. Baixe de novo.');
    expect(within(dialog).getByLabelText('Para quem')).toHaveValue('administration');
    await user.clear(within(dialog).getByLabelText('Pergunta'));
    await user.type(within(dialog).getByLabelText('Pergunta'), 'O certificado saiu sem nome. O que faço?');
    await user.click(within(dialog).getByRole('button', { name: 'Publicar' }));
    expect(api.saveFaq).toHaveBeenCalledWith(null, {
      question: 'O certificado saiu sem nome. O que faço?', answer: 'Corrigido. Baixe de novo.', subject: 'certificado', audience: 'administration', published: true, sourceRequestId: 8,
    });
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  });

  it('starts the question from the words of the person, when the support was about what they asked', async () => {
    vi.mocked(api.getSupportRequest).mockResolvedValue(thread({
      subject: 'conteudo', origin: { id: 7, requester: 'Ana Souza', subject: 'video', excerpt: 'O vídeo não abre', status: 'answered' },
      messages: [message(1, 'Pedido de Ana Souza: “O vídeo não abre”'), message(2, 'Atualize a página.', { side: 'operation', author: 'Equipe SIPAT Online', mine: true })],
    }));
    show();
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: /O certificado saiu sem nome/ }));
    await user.click(await screen.findByRole('button', { name: 'Virar pergunta frequente' }));
    const dialog = screen.getByRole('dialog', { name: 'Nova pergunta frequente' });
    expect(within(dialog).getByLabelText('Pergunta')).toHaveValue('O vídeo não abre');
    expect(within(dialog).getByLabelText('Resposta')).toHaveValue('Atualize a página.');
    expect(within(dialog).getByLabelText('Assunto')).toHaveValue('video');
    expect(within(dialog).getByLabelText('Para quem')).toHaveValue('participants');
  });

  it('only reads what the people asked their administration, and leads to the company', async () => {
    vi.mocked(api.listSupportDesk).mockImplementation(query => Promise.resolve(desk({ items: query.view === 'participants' ? [row({ id: 7, requester: 'Ana Souza', excerpt: 'Meus pontos sumiram', toOperation: false })] : [] })));
    vi.mocked(api.getSupportRequest).mockResolvedValue(thread({ id: 7, toOperation: false, canAnswer: false, requester: 'Ana Souza', messages: [message(1, 'Meus pontos sumiram', { author: 'Ana Souza' })] }));
    show();
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: /Dos participantes/ }));
    expect(api.listSupportDesk).toHaveBeenLastCalledWith(expect.objectContaining({ view: 'participants' }));
    // all of them together, each one says how it is going
    await user.click(await screen.findByRole('button', { name: /Meus pontos sumiram.*Esperando resposta/ }));
    expect(await screen.findByText(/Quem responde é a administração da empresa/)).toBeVisible();
    expect(screen.queryByLabelText('Mensagem')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Encerrar' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Abrir a empresa' })).toHaveAttribute('href', '/platform/companies/c1');
  });

  it('filters by company, and by what was said', async () => {
    show();
    const user = userEvent.setup();
    await user.selectOptions(await screen.findByLabelText('Empresa'), 'c2');
    await waitFor(() => expect(api.listSupportDesk).toHaveBeenLastCalledWith(expect.objectContaining({ companyId: 'c2' })));
    await user.type(screen.getByLabelText('Buscar nos pedidos'), 'limite');
    await waitFor(() => expect(api.listSupportDesk).toHaveBeenLastCalledWith(expect.objectContaining({ companyId: 'c2', q: 'limite' })));
  });
});

describe('the frequent questions in the chat of the operation', () => {
  const open = async () => {
    show();
    const user = userEvent.setup();
    await user.click(await screen.findByRole('tab', { name: 'Perguntas frequentes' }));
    return user;
  };

  it('shows what is asked the most, and what has no question yet', async () => {
    vi.mocked(api.getFaqDesk).mockResolvedValue({
      items: [article()], days: 90,
      demand: [{ subject: 'video', requests: 12, fromPeople: 12, fromCompanies: 0, articles: 1 }, { subject: 'cadastro', requests: 5, fromPeople: 5, fromCompanies: 0, articles: 0 }],
    });
    vi.mocked(api.saveFaq).mockResolvedValue(article());
    const user = await open();
    const demand = await screen.findByRole('region', { name: /O que mais pedem/ });
    await user.click(within(demand).getByRole('button', { name: '12 pedidos' }));
    const panel = await screen.findByRole('dialog', { name: 'Vídeo' });
    expect(api.listSupportDesk).toHaveBeenLastCalledWith({ view: 'lately', subject: 'video', offset: 0 });
    await user.click(within(panel).getByRole('button', { name: /^Fechar/ }));
    await user.click(within(demand).getByRole('button', { name: 'Escrever pergunta sobre Meu cadastro' }));
    expect(within(screen.getByRole('dialog')).getByLabelText('Assunto')).toHaveValue('cadastro');
  });

  it('puts them in order, corrects and takes them out', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    vi.mocked(api.getFaqDesk).mockResolvedValue({ items: [article(), article({ id: 'b', question: 'Onde vejo meu certificado?', published: false, audience: 'participants', subject: 'certificado' })], demand: [], days: 90 });
    vi.mocked(api.orderFaq).mockResolvedValue(undefined);
    vi.mocked(api.removeFaq).mockResolvedValue(undefined);
    vi.mocked(api.saveFaq).mockResolvedValue(article({ id: 'b' }));
    const user = await open();

    const items = within(await screen.findByRole('list', { name: 'Perguntas frequentes' })).getAllByRole('listitem');
    expect(items[1]).toHaveTextContent('Rascunho');
    await user.click(within(items[1]).getByRole('button', { name: 'Subir: Onde vejo meu certificado?' }));
    expect(api.orderFaq).toHaveBeenCalledWith(['b', 'a']);
    await user.click(screen.getByRole('button', { name: 'Editar: Onde vejo meu certificado?' }));
    const dialog = screen.getByRole('dialog', { name: 'Editar pergunta frequente' });
    await user.click(within(dialog).getByRole('button', { name: 'Publicar' }));
    expect(api.saveFaq).toHaveBeenCalledWith('b', expect.objectContaining({ question: 'Onde vejo meu certificado?', published: true, audience: 'participants' }));
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    await user.click(screen.getByRole('button', { name: 'Apagar: O vídeo trava. E agora?' }));
    expect(api.removeFaq).toHaveBeenCalledWith('a');
  });
});

describe('where the chat is on', () => {
  it('turns the requests for help of a company off, whatever its plan', async () => {
    vi.mocked(api.setChatHelp).mockResolvedValue(undefined);
    show();
    const user = userEvent.setup();
    await user.click(await screen.findByRole('tab', { name: 'Empresas e unidades' }));
    expect(await screen.findByRole('switch', { name: 'Grupos do chat da empresa Damare' })).toBeDisabled();
    await user.click(screen.getByRole('switch', { name: 'Pedidos de ajuda da empresa Damare' }));
    expect(api.setChatHelp).toHaveBeenCalledWith('c1', false);
  });
});
