import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { ChatWidget } from './ChatWidget';

vi.mock('@/api', async importOriginal => {
  const actual = await importOriginal<typeof import('@/api')>();
  return Object.fromEntries(Object.entries(actual).map(([name, value]) => [name, typeof value === 'function' ? vi.fn() : value]));
});

const state = (over: Partial<api.ChatState> = {}, help: Partial<api.ChatHelp> = {}): api.ChatState => ({
  available: false, accepted: false, muted: false, moderates: false, operation: false, me: 'me', myName: 'Ana Souza', myPicture: null, noticeVersion: 2, reports: 0, groups: [],
  help: { asks: true, answers: false, waiting: 0, unread: 0, open: 0, ...help }, ...over,
});
const message = (id: number, body: string, over: Partial<api.HelpMessage> = {}): api.HelpMessage => ({
  id, side: 'requester', author: 'Ana Souza', picture: null, mine: true, body, sentAt: '2026-11-30T20:00:00Z', by: null, ...over,
});
const thread = (over: Partial<api.HelpThread> = {}): api.HelpThread => ({
  id: 7, subject: 'video', status: 'waiting', toOperation: false, asking: true, canAnswer: false, openedAt: '2026-11-30T20:00:00Z', waitingSince: '2026-11-30T20:00:00Z',
  requester: 'Ana Souza', picture: null, unit: 'Fábrica', sector: null, company: null, companyId: 'c', page: null, device: null, origin: null, support: null, articleId: null,
  messages: [message(1, 'O vídeo não abre')], ...over,
});
const row = (over: Partial<api.HelpRow> = {}): api.HelpRow => ({
  id: 7, subject: 'video', status: 'waiting', excerpt: 'O vídeo não abre', requester: 'Ana Souza', picture: null, unit: 'Fábrica', company: null, companyId: 'c', toOperation: false,
  openedAt: '2026-11-30T20:00:00Z', lastMessageAt: '2026-11-30T20:00:00Z', waitingSince: '2026-11-30T20:00:00Z', unread: false, ...over,
});
const faq: api.HelpArticle[] = [
  { id: 'a', question: 'O vídeo trava. E agora?', answer: 'Use o wi-fi.', subject: 'video' },
  { id: 'b', question: 'Onde vejo meu certificado?', answer: 'Em Meus certificados.', subject: 'certificado' },
];

const show = (at = '/learning/tracks/t1') => render(<MemoryRouter initialEntries={[at]}><ChatWidget /></MemoryRouter>);
const open = async () => {
  const user = userEvent.setup();
  await user.click(await screen.findByRole('button', { name: /^Abrir/ }));
  return user;
};

beforeEach(() => {
  vi.mocked(api.getHelp).mockResolvedValue({ faq: [], requests: [] });
  vi.mocked(api.getHelpRequest).mockResolvedValue(thread());
  vi.mocked(api.readHelpRequest).mockResolvedValue(undefined);
  vi.mocked(api.readCompanySupport).mockResolvedValue(undefined);
});
afterEach(() => { cleanup(); vi.clearAllMocks(); });

describe('the help inside the chat, for a person of the company', () => {
  it('is there also where the groups of the chat are off, and opens straight on it', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(state());
    vi.mocked(api.getHelp).mockResolvedValue({ faq, requests: [] });
    vi.mocked(api.askForHelp).mockResolvedValue(thread());
    show();
    const user = await open();

    // the subject first, and what may already answer it before anything is written
    await user.click(await screen.findByRole('button', { name: /^Vídeo/ }));
    expect(screen.getByRole('button', { name: 'O vídeo trava. E agora?' })).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Onde vejo meu certificado?' })).not.toBeInTheDocument();
    await user.type(screen.getByLabelText('Conte o que aconteceu'), 'O vídeo não abre');
    await user.click(screen.getByRole('button', { name: 'Enviar pedido' }));

    expect(api.askForHelp).toHaveBeenCalledWith(expect.objectContaining({ subject: 'video', text: 'O vídeo não abre', page: '/learning/tracks/t1', device: expect.stringContaining('tela') }));
    expect(await screen.findByText('O vídeo não abre')).toBeVisible();
    expect(screen.getByText('Esperando resposta')).toBeVisible();
    expect(screen.getByText(/Pedido enviado/)).toBeVisible();
    expect(screen.queryByText('Geral')).not.toBeInTheDocument();
  });

  it('is a channel above the groups, and does not wait for the notice they ask for', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(state({ available: true, groups: [{ id: 'geral', name: 'Geral', unread: 0, lastId: 0 }] }));
    show();
    const user = await open();

    const rows = within(screen.getByRole('dialog', { name: 'Chat da empresa' })).getAllByRole('listitem');
    expect(rows[0]).toHaveTextContent('Pedir ajuda');
    expect(rows[1]).toHaveTextContent('Geral');
    await user.click(screen.getByRole('button', { name: /Pedir ajuda/ }));
    expect(await screen.findByText('Com o que você precisa de ajuda?')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Voltar' }));
    await user.click(screen.getByRole('button', { name: /Geral/ }));
    expect(screen.getByRole('button', { name: 'Li e quero usar o chat' })).toBeVisible();
  });

  it('says there is an answer, and it is read when the conversation opens', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(state({}, { unread: 1, open: 1 }));
    vi.mocked(api.getHelp).mockResolvedValue({ faq: [], requests: [row({ status: 'answered', unread: true })] });
    vi.mocked(api.getHelpRequest).mockResolvedValue(thread({
      status: 'answered', messages: [message(1, 'O vídeo não abre'), message(2, 'Abra de novo', { side: 'company', author: 'Rita do RH', mine: false })],
    }));
    vi.mocked(api.writeHelpRequest).mockResolvedValue(thread({ messages: [message(1, 'O vídeo não abre'), message(3, 'Abriu, obrigada')] }));
    vi.mocked(api.closeHelpRequest).mockResolvedValue(thread({ status: 'closed', waitingSince: null }));
    show();
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: 'Abrir o chat, 1 novidade' }));
    await user.click(await screen.findByRole('button', { name: /O vídeo não abre.*Respondido/ }));

    expect(await screen.findByText('Abra de novo')).toBeVisible();
    expect(screen.getByText('Rita do RH')).toBeVisible();
    await waitFor(() => expect(api.readHelpRequest).toHaveBeenCalledWith(7, 2));
    await user.type(screen.getByLabelText('Mensagem'), 'Abriu, obrigada');
    await user.click(screen.getByRole('button', { name: 'Enviar' }));
    expect(api.writeHelpRequest).toHaveBeenCalledWith(7, 'Abriu, obrigada');
    expect(await screen.findByText('Abriu, obrigada')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Já resolvi' }));
    expect(await screen.findByText(/Este pedido foi encerrado/)).toBeVisible();
  });

  it('keeps what was written when it could not be sent', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(state());
    vi.mocked(api.askForHelp).mockRejectedValue(new Error('Você já tem pedidos esperando resposta.'));
    show();
    const user = await open();
    await user.click(await screen.findByRole('button', { name: /^Outro assunto/ }));
    await user.type(screen.getByLabelText('Conte o que aconteceu'), 'Preciso de ajuda');
    await user.click(screen.getByRole('button', { name: 'Enviar pedido' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Você já tem pedidos esperando resposta.');
    expect(screen.getByLabelText('Conte o que aconteceu')).toHaveValue('Preciso de ajuda');
  });

  it('keeps what was being written when the chat is closed and opened again', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(state());
    vi.mocked(api.askForHelp).mockResolvedValue(thread());
    show();
    const user = await open();
    await user.click(await screen.findByRole('button', { name: /^Jogos/ }));
    await user.type(screen.getByLabelText('Conte o que aconteceu'), 'Meus pontos sumiram');
    await user.keyboard('{Escape}');
    await user.click(screen.getByRole('button', { name: 'Abrir o chat' }));
    expect(screen.getByLabelText('Conte o que aconteceu')).toHaveValue('Meus pontos sumiram');
    // sent, it is not waiting there any more
    await user.click(screen.getByRole('button', { name: 'Enviar pedido' }));
    await user.click(await screen.findByRole('button', { name: 'Voltar' }));
    await user.click(await screen.findByRole('button', { name: /^Jogos/ }));
    expect(screen.getByLabelText('Conte o que aconteceu')).toHaveValue('');
  });

  it('shows nothing, and breaks nothing, while the server does not know the help yet', async () => {
    vi.mocked(api.getChatState).mockResolvedValue({ ...state(), help: undefined } as unknown as api.ChatState);
    const { container } = show();
    await waitFor(() => expect(api.getChatState).toHaveBeenCalled());
    expect(container).toBeEmptyDOMElement();
  });

  it('shows nothing where neither the help nor the groups are on', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(state({}, { asks: false }));
    const { container } = show();
    await waitFor(() => expect(api.getChatState).toHaveBeenCalled());
    expect(container).toBeEmptyDOMElement();
  });
});

describe('the chat, for who coordinates a unit', () => {
  const coordinator = (over: Partial<api.ChatState> = {}, help: Partial<api.ChatHelp> = {}) =>
    state({ moderates: true, audits: false, myName: 'Cida', ...over }, { asks: true, answers: true, support: false, ...help });

  it('answers the people of the unit and asks the administrator; the support of the operation is not theirs', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(coordinator({}, { waiting: 1, unread: 1 }));
    vi.mocked(api.listHelpDesk).mockResolvedValue({ operation: false, counts: { waiting: 1, answered: 0, closed: 0 }, items: [row()], more: false });
    vi.mocked(api.getHelpDeskRequest).mockResolvedValue(thread({ asking: false, canAnswer: true, messages: [message(1, 'O vídeo não abre', { mine: false })] }));
    show('/admin/dashboard');
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: 'Abrir o chat, 2 novidades' }));
    expect(screen.getByRole('button', { name: /^Pedir ajuda/ })).toHaveTextContent('Ao administrador da sua empresa1 resposta nova');
    expect(screen.queryByRole('button', { name: /Suporte SIPAT Online/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: /Pedidos de ajuda/ }));
    await user.click(await screen.findByRole('button', { name: /O vídeo não abre/ }));
    expect(await screen.findByText('O vídeo não abre')).toBeVisible();
    expect(screen.queryByRole('button', { name: /Pedir suporte/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Voltar' }));
    await user.click(screen.getByRole('button', { name: 'Voltar' }));
    await user.click(screen.getByRole('button', { name: /^Pedir ajuda/ }));
    await user.click(await screen.findByRole('button', { name: /^Vídeo/ }));
    // who coordinates with them does not read what they ask
    expect(screen.getByText(/Só os administradores da sua empresa/)).toBeVisible();
  });

  it('moderates, in the general group, only what the people of the unit wrote', async () => {
    const said = (id: number, author: string, over: Partial<api.ChatMessage>): api.ChatMessage =>
      ({ id, authorId: author, author, picture: null, mine: false, fromOperation: false, body: `Mensagem de ${author}`, sentAt: '2026-11-30T20:00:00Z', removed: false, mayModerate: false, mayMute: false, ...over });
    vi.mocked(api.getChatState).mockResolvedValue(coordinator({ available: true, accepted: true, reports: 1, groups: [{ id: 'geral', name: 'Geral', unread: 0, lastId: 0 }] }));
    vi.mocked(api.getChatMessages).mockResolvedValue({ messages: [said(1, 'Da unidade', { mayModerate: true, mayMute: true }), said(2, 'De outra', {}), said(3, 'Outra coordenadora', { mayModerate: true })], removed: [], more: false });
    vi.mocked(api.markChatRead).mockResolvedValue(undefined as never);
    vi.mocked(api.listChatReports).mockResolvedValue([{ id: 'r', messageId: 1, group: 'Geral', author: 'Outra coordenadora', authorId: 'x', body: 'Texto', category: 'outro', reason: null, createdAt: '2026-11-30T20:00:00Z', removed: false, hidden: false, mine: false, mayMute: false }]);
    show('/admin/dashboard');
    const user = await open();
    await user.click(screen.getByRole('button', { name: /Geral/ }));
    const options = async (author: string) => { await user.click(await screen.findByRole('button', { name: `Opções da mensagem de ${author}` })); };
    await options('Da unidade');
    expect(screen.getByRole('button', { name: 'Remover' })).toBeVisible();
    expect(screen.getByRole('button', { name: 'Silenciar' })).toBeVisible();
    await options('Outra coordenadora');
    expect(screen.getByRole('button', { name: 'Remover' })).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Silenciar' })).not.toBeInTheDocument();
    // of another unit they are a participant like any other: they report
    await options('De outra');
    expect(screen.queryByRole('button', { name: 'Remover' })).not.toBeInTheDocument();
    expect(screen.getByText('Denunciar por:')).toBeVisible();

    await user.click(screen.getByRole('button', { name: 'Voltar' }));
    await user.click(screen.getByRole('button', { name: /Moderação/ }));
    expect(screen.getAllByRole('tab').map(tab => tab.textContent)).toEqual(['Denúncias', 'Silenciados']);
    expect(await screen.findByRole('button', { name: 'Manter' })).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Silenciar autor' })).not.toBeInTheDocument();
  });
});

describe('the help inside the chat, for the administration of the company', () => {
  const administration = (over: Partial<api.ChatHelp> = {}) => state({ moderates: true, myName: 'Rita do RH' }, { asks: false, answers: true, ...over });

  it('has the people to answer and the support of the operation, with what is new in each', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(administration({ waiting: 2, unread: 1 }));
    show('/admin/dashboard');
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: 'Abrir o chat, 3 novidades' }));
    expect(screen.getByRole('button', { name: /Pedidos de ajuda/ })).toHaveTextContent('2 esperando');
    expect(screen.getByRole('button', { name: /Suporte SIPAT Online/ })).toHaveTextContent('1 resposta nova');
  });

  it('answers a person, and asks the operation about what they asked', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(administration({ waiting: 1 }));
    vi.mocked(api.listHelpDesk).mockResolvedValue({ operation: false, counts: { waiting: 1, answered: 0, closed: 0 }, items: [row()], more: false });
    const desk = thread({ asking: false, canAnswer: true, page: 'SIPAT › Dia 2', device: 'Chrome 142, Android 14', messages: [message(1, 'O vídeo não abre', { mine: false })] });
    vi.mocked(api.getHelpDeskRequest).mockResolvedValue(desk);
    vi.mocked(api.answerHelpDesk).mockResolvedValue({ ...desk, status: 'answered', waitingSince: null, messages: [...desk.messages, message(2, 'Vou ver', { side: 'company', author: 'Rita do RH' })] });
    vi.mocked(api.listCompanySupport).mockResolvedValue({ operation: false, faq: [], items: [], more: false });
    const support = thread({ id: 8, subject: 'conteudo', toOperation: true, requester: 'Rita do RH', origin: { id: 7, requester: 'Ana Souza', subject: 'video', excerpt: 'O vídeo não abre', status: 'answered' } });
    vi.mocked(api.askForSupport).mockResolvedValue(support);
    vi.mocked(api.getCompanySupport).mockResolvedValue(support);
    show('/admin/dashboard');
    const user = await open();

    await user.click(screen.getByRole('button', { name: /Pedidos de ajuda/ }));
    expect(api.listHelpDesk).toHaveBeenCalledWith(expect.objectContaining({ view: 'waiting' }));
    await user.click(await screen.findByRole('button', { name: /O vídeo não abre/ }));
    expect(await screen.findByText('SIPAT › Dia 2')).toBeVisible();
    await user.type(screen.getByLabelText('Mensagem'), 'Vou ver');
    await user.click(screen.getByRole('button', { name: 'Enviar' }));
    expect(api.answerHelpDesk).toHaveBeenCalledWith(7, 'Vou ver');
    expect(await screen.findByText('Vou ver')).toBeVisible();

    await user.click(screen.getByRole('button', { name: 'Pedir suporte à SIPAT Online' }));
    expect(await screen.findByLabelText('Conte o que aconteceu')).toHaveValue('Pedido de Ana Souza: “O vídeo não abre”\n\n');
    await user.type(screen.getByLabelText('Conte o que aconteceu'), 'Já troquei de celular.');
    await user.click(screen.getByRole('button', { name: 'Enviar pedido' }));
    expect(api.askForSupport).toHaveBeenCalledWith(expect.objectContaining({ subject: 'conteudo', originId: 7, text: 'Pedido de Ana Souza: “O vídeo não abre”\n\nJá troquei de celular.' }));
    expect(await screen.findByText('Sobre o pedido de Ana Souza')).toBeVisible();
    // what was sent took the place of where it was written: back is the person's request
    await user.click(screen.getByRole('button', { name: 'Voltar' }));
    expect(await screen.findByText('SIPAT › Dia 2')).toBeVisible();
  });

  it('answers the person with what the operation said, without writing it again', async () => {
    vi.mocked(api.getChatState).mockResolvedValue(administration({ unread: 1, open: 1 }));
    vi.mocked(api.listCompanySupport).mockResolvedValue({ operation: false, faq: [], items: [row({ id: 8, subject: 'conteudo', toOperation: true, status: 'answered', unread: true })], more: false });
    vi.mocked(api.getCompanySupport).mockResolvedValue(thread({
      id: 8, subject: 'conteudo', toOperation: true, status: 'answered', origin: { id: 7, requester: 'Ana Souza', subject: 'video', excerpt: 'O vídeo não abre', status: 'waiting' },
      messages: [message(1, 'Pedido de Ana'), message(2, 'Peça para atualizar a página.', { side: 'operation', author: 'Equipe SIPAT Online', mine: false })],
    }));
    vi.mocked(api.getHelpDeskRequest).mockResolvedValue(thread({ asking: false, canAnswer: true }));
    show('/admin/dashboard');
    const user = await open();

    await user.click(screen.getByRole('button', { name: /Suporte SIPAT Online/ }));
    await user.click(await screen.findByRole('button', { name: /Respondido/ }));
    await user.click(await screen.findByRole('button', { name: 'Responder a Ana Souza com este texto' }));
    expect(await screen.findByLabelText('Mensagem')).toHaveValue('Peça para atualizar a página.');
    expect(api.getHelpDeskRequest).toHaveBeenCalledWith(7);
  });
});
