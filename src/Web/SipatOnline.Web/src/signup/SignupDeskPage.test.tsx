import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { UnitScopeProvider } from '@/trainings/unitScope';
import SignupDeskPage from './SignupDeskPage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSignupDesk: vi.fn(), getSignupWaiting: vi.fn(), listSignupRequests: vi.fn(), listCleanSignups: vi.fn(), approveSignups: vi.fn(), refuseSignups: vi.fn(), signupsNotMine: vi.fn(), getCompanyRegistry: vi.fn(),
  changeSignupDoor: vi.fn(), createSignupLink: vi.fn(), changeSignupLink: vi.fn(), changeSignupKey: vi.fn(), trustSignupLink: vi.fn(), listSignupRoster: vi.fn(), addSignupRoster: vi.fn(),
}));

const link: api.SignupLink = {
  id: 'l-1', name: 'Fábrica, turno da manhã', key: '7K2M9-QXD4T-RB8WH', state: 'open', unitId: null, sectorId: null, rosterOnly: false, maxPeople: 600, usedCount: 12, waiting: 2,
  expiresAt: '2026-12-30T23:59:59Z', isOpen: true, registration: 'required', email: 'none', phone: 'none', picture: 'optional', createdAt: '2026-11-30T12:00:00Z', misses: 0, guarded: false, instant: false, direct: false,
};
const door: api.SignupDoor = { id: 'd-1', isOpen: true, rosterOnly: false, askPlace: true, registration: 'required', email: 'none', phone: 'none', picture: 'optional', waiting: 0, usedCount: 0, full: false, direct: false };
const desk: api.SignupDesk = { companyKey: 'acme', companyName: 'Acme Alimentos', logoReference: null, primaryColor: '#0067C0', links: [link], waiting: 2, rosterTotal: 0, rosterClaimed: 0, people: 40, maxPeople: 600, door };
const person = (id: string, name: string, alerts: api.SignupAlert[] = []): api.SignupWaiting => ({
  id, name, registration: `1${id}`, email: null, phone: null, unitId: null, unit: 'Matriz', sectorId: null, sector: 'Produção', login: `1${id}`, link: link.name, createdAt: '2026-11-30T12:00:00Z', picture: null, alerts, listName: null, atLogin: false,
});
const queue = { items: [person('1', 'Ana Ferreira'), person('2', 'Carlos Nunes', ['off_list'])], total: 2, clean: 1, listed: true };
const clipboard = vi.fn();

beforeEach(() => {
  vi.mocked(api.getSignupDesk).mockResolvedValue(desk);
  vi.mocked(api.getSignupWaiting).mockResolvedValue({ waiting: 2, latest: '2026-11-30T12:00:00Z' });
  vi.mocked(api.listSignupRequests).mockResolvedValue(queue);
  vi.mocked(api.listCleanSignups).mockResolvedValue({ ids: ['1', '3'] });
  vi.mocked(api.approveSignups).mockImplementation(async ids => ({ done: ids.length, left: [] }));
  vi.mocked(api.refuseSignups).mockImplementation(async ids => ({ done: ids.length, left: [] }));
  vi.mocked(api.getCompanyRegistry).mockResolvedValue({ units: [], sectors: [], rules: { requireRegistration: false, requireEmail: false, requirePhone: false, requireUnit: false, requireSector: false } });
  vi.mocked(api.listSignupRoster).mockResolvedValue({ items: [], total: 0, claimed: 0 });
});
afterEach(() => { cleanup(); vi.restoreAllMocks(); vi.resetAllMocks(); });

const open = (tab = '', changesDoor = false) => {
  const user = userEvent.setup();
  vi.spyOn(navigator.clipboard, 'writeText').mockImplementation(clipboard);
  render(<MemoryRouter initialEntries={[`/admin/autocadastro${tab}`]}><SignupDeskPage changesDoor={changesDoor} company="Acme Alimentos" logo={null} /></MemoryRouter>);
  return user;
};

describe('who is waiting to be let in', () => {
  it('lets in with one button everyone with nothing against them, and nobody else', async () => {
    vi.mocked(api.listSignupRequests).mockResolvedValue({ ...queue, total: 3, clean: 2 });
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Liberar as 2 sem alerta' }));
    expect(confirm.mock.calls[0][0]).toContain('2 pessoas');
    await waitFor(() => expect(api.approveSignups).toHaveBeenCalledWith(['1', '3']));
    expect(await screen.findByText('2 pessoas liberadas.')).toBeVisible();
  });

  it('offers to let everybody in only when there is an HR list to check them against', async () => {
    vi.mocked(api.listSignupRequests).mockResolvedValue({ items: [person('1', 'Ana Ferreira'), person('2', 'Carlos Nunes')], total: 2, clean: 0, listed: false });
    const user = open();
    await screen.findByText('Ana Ferreira');
    expect(screen.queryByRole('button', { name: /Liberar todas/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Adicionar a lista do RH' }));
    expect(await screen.findByRole('dialog', { name: 'Adicionar à lista do RH' })).toBeVisible();
  });

  it('asks again before letting in someone with an alert, saying which', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open();
    expect(await screen.findByText('Não está na lista do RH')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Liberar Carlos Nunes' }));
    expect(confirm.mock.calls[0][0]).toContain('Não está na lista do RH');
    expect(api.approveSignups).not.toHaveBeenCalled();

    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: 'Liberar Carlos Nunes' }));
    await waitFor(() => expect(api.approveSignups).toHaveBeenCalledWith(['2'], false));
  });

  it('refuses only after a yes, because the data goes at once', async () => {
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Recusar Ana Ferreira' }));
    expect(confirm.mock.calls[0][0]).toContain('apagados na hora');
    expect(api.refuseSignups).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: 'Recusar Ana Ferreira' }));
    await waitFor(() => expect(api.refuseSignups).toHaveBeenCalledWith(['1']));
  });

  it('shows the badge, and seals it when the person is let in from there', async () => {
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Ver o crachá de Ana Ferreira' }));
    const dialog = await screen.findByRole('dialog', { name: 'Ana Ferreira' });
    expect(within(dialog).getByRole('img', { name: /Aguardando liberação/ })).toBeVisible();
    await user.click(within(dialog).getByRole('button', { name: 'Liberar' }));
    expect(await within(dialog).findByRole('img', { name: /Liberado/ })).toBeVisible();
    expect(within(dialog).getByText('Ana já pode entrar.')).toBeVisible();
  });

  it('tells what the server did not take, person by person', async () => {
    vi.mocked(api.approveSignups).mockResolvedValue({ done: 0, left: [{ id: '1', name: 'Ana Ferreira', reason: 'Essa matrícula já tem cadastro.' }] });
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Liberar Ana Ferreira' }));
    expect(await screen.findByText('Ana Ferreira: Essa matrícula já tem cadastro.')).toBeVisible();
  });
});

describe('for who coordinates a unit', () => {
  const unit = (id: string, name: string) => ({ id, name, isActive: true, peopleCount: 3 });
  const rules = { requireRegistration: false, requireEmail: false, requirePhone: false, requireUnit: false, requireSector: false };
  const openMine = async (tab = '', units = [unit('vila', 'Vila Velha')]) => {
    localStorage.clear();
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ units, sectors: [], rules });
    // the numbers of the company, the HR list and the login page are not theirs, and the server does not send them
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, links: [], people: 0, maxPeople: null, rosterTotal: 0, rosterClaimed: 0, door: null });
    const user = userEvent.setup();
    render(<MemoryRouter initialEntries={[`/admin/autocadastro${tab}`]}><UnitScopeProvider enabled mine scopeKey="acme"><SignupDeskPage company="Acme" logo={null} /></UnitScopeProvider></MemoryRouter>);
    await screen.findByRole('region', { name: 'Resumo do autocadastro' });
    return user;
  };

  it('has who waits for their unit, and nothing of the company', async () => {
    vi.mocked(api.listSignupRequests).mockResolvedValue({ ...queue, listed: false });
    await openMine();
    expect(screen.getByText('Gestão da unidade')).toBeVisible();
    expect(screen.getAllByRole('heading', { level: 2 }).map(column => column.textContent)).toEqual(['Links 0', 'Esperando 2']);
    expect(screen.queryByText('Com acesso ativo')).not.toBeInTheDocument();
    expect(screen.queryByText('Na lista do RH')).not.toBeInTheDocument();
    expect(await screen.findByText('Ana Ferreira')).toBeVisible();
    expect(api.listSignupRoster).not.toHaveBeenCalled();
    await waitFor(() => expect(api.listSignupRequests).toHaveBeenLastCalledWith(expect.objectContaining({ place: 'vila' })));
  });

  it('hands back to the administrator who is not of the unit, after a yes', async () => {
    vi.mocked(api.signupsNotMine).mockResolvedValue({ done: 1, left: [] });
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = await openMine();
    const choose = async () => {
      await user.click(await screen.findByRole('button', { name: 'Opções de Ana Ferreira' }));
      await user.click(await screen.findByRole('menuitem', { name: 'Não é da minha unidade' }));
    };
    await choose();
    expect(confirm.mock.calls[0][0]).toContain('quem decide é o administrador da empresa');
    expect(api.signupsNotMine).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await choose();
    await waitFor(() => expect(api.signupsNotMine).toHaveBeenCalledWith(['1']));
    expect(await screen.findByText('1 pessoa passada ao administrador.')).toBeVisible();
  });

  it('makes a link of their unit, that lets nobody in by itself', async () => {
    vi.mocked(api.createSignupLink).mockResolvedValue({ ...link, unitId: 'vila' });
    const user = await openMine('?aba=links');
    await user.click(await screen.findByRole('button', { name: 'Criar o primeiro link' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Novo link de cadastro' }));
    expect(dialog.queryByText('Quem entra')).not.toBeInTheDocument();
    expect(dialog.queryByText('Quem pode pedir')).not.toBeInTheDocument();
    expect(dialog.getByText(/esperam você ou o administrador liberar/)).toBeVisible();
    expect(await dialog.findByLabelText('Unidade')).toHaveDisplayValue('Vila Velha');
    await user.type(dialog.getByLabelText('Nome do link'), 'Turno da noite');
    await user.click(dialog.getByRole('button', { name: 'Criar link' }));
    await waitFor(() => expect(api.createSignupLink).toHaveBeenCalledWith(expect.objectContaining({ name: 'Turno da noite', unitId: 'vila', instant: false, rosterOnly: false })));
  });

  it('with two units, the link is of one of them, chosen', async () => {
    const user = await openMine('?aba=links', [unit('vila', 'Vila Velha'), unit('serra', 'Serra')]);
    await user.click(await screen.findByRole('button', { name: 'Criar o primeiro link' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Novo link de cadastro' }));
    const choose = await dialog.findByLabelText('Unidade');
    expect(choose).toHaveDisplayValue('Escolha a unidade');
    expect(choose).toBeRequired();
  });
});

describe('the page follows who signs up', () => {
  it('shows who has just signed up by itself, and at once when it comes back to the eyes', async () => {
    open();
    await screen.findByText('Ana Ferreira');
    await waitFor(() => expect(api.getSignupWaiting).toHaveBeenCalled());
    expect(screen.queryByText('Bia Ramos')).not.toBeInTheDocument();

    vi.mocked(api.getSignupWaiting).mockResolvedValue({ waiting: 3, latest: '2026-11-30T12:05:00Z' });
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, waiting: 3 });
    vi.mocked(api.listSignupRequests).mockResolvedValue({ ...queue, items: [...queue.items, person('3', 'Bia Ramos')], total: 3 });
    window.dispatchEvent(new Event('focus'));
    expect(await screen.findByText('Bia Ramos')).toBeVisible();
    expect(await screen.findByRole('heading', { name: 'Esperando 3' })).toBeVisible();
  });

  it('does not read everything again while nothing changes', async () => {
    open();
    await screen.findByText('Ana Ferreira');
    await waitFor(() => expect(api.getSignupWaiting).toHaveBeenCalled());
    const before = vi.mocked(api.listSignupRequests).mock.calls.length;
    for (let index = 0; index < 3; index++) window.dispatchEvent(new Event('focus'));
    await waitFor(() => expect(vi.mocked(api.getSignupWaiting).mock.calls.length).toBeGreaterThan(3));
    expect(vi.mocked(api.listSignupRequests).mock.calls.length).toBe(before);
  });
});

describe('the door of the login page', () => {
  const card = async () => within(await screen.findByRole('region', { name: 'Cadastro pela tela de login' }));

  it('is seen by the company as it is, and only the operation changes it', async () => {
    open('?aba=links');
    expect((await card()).getByText('Ligado')).toBeVisible();
    expect((await card()).getByText(/Quem muda isso é a SIPAT Online/)).toBeVisible();
    expect((await card()).queryAllByRole('button')).toHaveLength(0);
  });

  it('is there without anyone making it, and is turned off and on', async () => {
    vi.mocked(api.changeSignupDoor).mockResolvedValue({ ...door, isOpen: false });
    const user = open('?aba=links', true);
    expect((await card()).queryByText(/Quem muda isso é a SIPAT Online/)).not.toBeInTheDocument();
    expect((await card()).getByText('Ligado')).toBeVisible();
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, door: { ...door, isOpen: false } });
    await user.click((await card()).getByRole('button', { name: 'Desligar' }));
    await waitFor(() => expect(api.changeSignupDoor).toHaveBeenCalledWith({ isOpen: false, rosterOnly: false, askPlace: true, registration: 'required', email: 'none', phone: 'none', picture: 'optional', direct: false }));
    expect(await (await card()).findByText('Desligado')).toBeVisible();
    await user.click((await card()).getByRole('button', { name: 'Ligar' }));
    await waitFor(() => expect(api.changeSignupDoor).toHaveBeenLastCalledWith(expect.objectContaining({ isOpen: true })));
  });

  it('says what it asks, and can show nothing of the company', async () => {
    vi.mocked(api.changeSignupDoor).mockResolvedValue(door);
    const user = open('?aba=links', true);
    await user.click((await card()).getByRole('button', { name: 'O que pedir' }));
    const dialog = within(await screen.findByRole('dialog', { name: 'Cadastro pela tela de login' }));
    await user.selectOptions(dialog.getByLabelText('Celular'), 'Obrigatório');
    await user.selectOptions(dialog.getByLabelText('Login (matrícula)'), 'Não pedir');
    await user.click(dialog.getByRole('radio', { name: /Só quem está na lista do RH/ }));
    expect(dialog.getByLabelText('Login (matrícula)')).toBeDisabled();
    await user.click(dialog.getByLabelText(/Perguntar a unidade e o setor/));
    await user.click(dialog.getByRole('button', { name: 'Salvar' }));
    await waitFor(() => expect(api.changeSignupDoor).toHaveBeenCalledWith({ isOpen: true, rosterOnly: true, askPlace: false, registration: 'required', email: 'none', phone: 'required', picture: 'optional', direct: false }));
  });

  it('empties a line full of strangers only after a yes, page after page, and only its own', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, waiting: 3, door: { ...door, waiting: 3, full: true } });
    const pages = [[person('1', 'Robô Um'), person('2', 'Robô Dois')], [person('3', 'Robô Três')], []];
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open('?aba=links');
    expect((await card()).getByText(/A fila da tela de login está cheia/)).toBeVisible();
    await user.click((await card()).getByRole('button', { name: 'Recusar todos da tela de login' }));
    expect(confirm.mock.calls[0][0]).toContain('3 pessoas que esperam');
    expect(api.refuseSignups).not.toHaveBeenCalled();

    confirm.mockReturnValue(true);
    vi.mocked(api.listSignupRequests).mockImplementation(async () => { const items = pages.shift() ?? []; return { items, total: items.length, clean: 0, listed: false }; });
    await user.click((await card()).getByRole('button', { name: 'Recusar todos da tela de login' }));
    await waitFor(() => expect(api.refuseSignups).toHaveBeenCalledTimes(2));
    expect(vi.mocked(api.refuseSignups).mock.calls.map(([ids]) => ids)).toEqual([['1', '2'], ['3']]);
    expect(api.listSignupRequests).toHaveBeenCalledWith({ linkId: 'd-1' });
  });

  it('tells who asked there, and whose login already has an owner', async () => {
    vi.mocked(api.listSignupRequests).mockResolvedValue({ ...queue, items: [{ ...person('9', 'Carlos Estranho', ['taken']), atLogin: true, link: 'Tela de login' }], total: 1 });
    const user = open();
    expect(await screen.findByText('Já existe um acesso com esse login')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Ver o crachá de Carlos Estranho' }));
    expect(await within(await screen.findByRole('dialog', { name: 'Carlos Estranho' })).findAllByText(/pela tela de login\./)).not.toHaveLength(0);
  });
});

describe('the links', () => {
  it('hands out the address with the key after the "#"', async () => {
    const user = open('?aba=links');
    expect(await screen.findByText('7K2M9-QXD4T-RB8WH')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Copiar link' }));
    expect(clipboard).toHaveBeenCalledWith(`${window.location.origin}/cadastro#7K2M9-QXD4T-RB8WH`);
    await user.click(screen.getByRole('button', { name: 'QR e cartaz' }));
    const dialog = await screen.findByRole('dialog', { name: 'Fábrica, turno da manhã' });
    expect(within(dialog).getByRole('img', { name: 'QR Code do link' }).querySelector('svg')).not.toBeNull();
    expect(within(dialog).getByRole('button', { name: 'Imprimir cartaz' })).toBeVisible();
  });

  it('closes a link, and changes the key of one that leaked only after a yes', async () => {
    vi.mocked(api.changeSignupLink).mockResolvedValue({ ...link, isOpen: false, state: 'closed' });
    vi.mocked(api.changeSignupKey).mockResolvedValue({ ...link, key: 'AAAAA-BBBBB-CCCCC' });
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open('?aba=links');
    await user.click(await screen.findByRole('button', { name: 'Opções do link Fábrica, turno da manhã' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Trocar a chave' }));
    expect(api.changeSignupKey).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: 'Opções do link Fábrica, turno da manhã' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Trocar a chave' }));
    await waitFor(() => expect(api.changeSignupKey).toHaveBeenCalledWith('l-1'));
    await user.click(screen.getByRole('button', { name: 'Opções do link Fábrica, turno da manhã' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Encerrar' }));
    await waitFor(() => expect(api.changeSignupLink).toHaveBeenCalledWith('l-1', expect.objectContaining({ isOpen: false, name: link.name })));
  });

  it('warns that someone may be guessing, and goes back to normal only after a yes', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, links: [{ ...link, guarded: true, misses: 150 }] });
    vi.mocked(api.trustSignupLink).mockResolvedValue(link);
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = open();
    expect(await screen.findByText(/Por segurança, ninguém entra direto/)).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Ver o link' }));
    expect(await screen.findByText(/150 tentativas/)).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'São pessoas da empresa' }));
    expect(api.trustSignupLink).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    await user.click(screen.getByRole('button', { name: 'São pessoas da empresa' }));
    await waitFor(() => expect(api.trustSignupLink).toHaveBeenCalledWith('l-1'));
  });

  it('makes a link with an end and a number of places, and shows it ready to hand out', async () => {
    vi.mocked(api.getSignupDesk).mockResolvedValue({ ...desk, links: [], waiting: 0 });
    vi.mocked(api.createSignupLink).mockResolvedValue({ ...link, name: 'Todos' });
    const user = open();
    await user.click(await screen.findByRole('button', { name: 'Criar o primeiro link' }));
    const dialog = await screen.findByRole('dialog', { name: 'Novo link de cadastro' });
    await user.type(within(dialog).getByLabelText('Nome do link'), 'Todos');
    // what the company still has to fill is what the link opens with
    expect(within(dialog).getByLabelText('Vagas')).toHaveValue(560);
    // the closed door is the one it opens with: nobody is in without a person
    expect(within(dialog).getByRole('radio', { name: /Todos esperam você liberar/ })).toBeChecked();
    await user.click(within(dialog).getByRole('radio', { name: /Só quem está na lista do RH/ }));
    expect(within(dialog).getByLabelText('Login (matrícula)')).toBeDisabled();
    await user.click(within(dialog).getByRole('button', { name: 'Criar link' }));
    await waitFor(() => expect(api.createSignupLink).toHaveBeenCalledWith(expect.objectContaining({ name: 'Todos', maxPeople: 560, rosterOnly: true, instant: false, registration: 'required', isOpen: true })));
    expect(await screen.findByRole('dialog', { name: 'Todos' })).toBeVisible();
  });
});

describe('the HR list', () => {
  const registry = { units: [{ id: 'u-1', name: 'Matriz', isActive: true, peopleCount: 0 }], sectors: [{ id: 's-1', name: 'Produção', isActive: true, peopleCount: 0 }], unitSectors: [{ unitId: 'u-1', sectorId: 's-1', peopleCount: 0 }],
    rules: { requireRegistration: false, requireEmail: false, requirePhone: false, requireUnit: false, requireSector: false } };
  const result = (part: Partial<api.SignupRosterResult>): api.SignupRosterResult => ({ added: 0, updated: 0, unchanged: 0, alreadyIn: 0, refused: [], ...part });
  async function add() {
    vi.mocked(api.getCompanyRegistry).mockResolvedValue(registry);
    const user = open('?aba=lista');
    await user.click(await screen.findByRole('button', { name: 'Adicionar a lista do RH' }));
    return { user, dialog: within(await screen.findByRole('dialog', { name: 'Adicionar à lista do RH' })) };
  }

  it('takes each person in their own fields, whatever the number of words of the name', async () => {
    vi.mocked(api.addSignupRoster).mockResolvedValue(result({ added: 1 }));
    const { user, dialog } = await add();
    await user.type(dialog.getByLabelText('Login (matrícula) da pessoa 1'), '12345');
    await user.type(dialog.getByLabelText('Nome completo da pessoa 1'), 'Maria das Graças de Souza');
    await user.selectOptions(await dialog.findByLabelText('Unidade da pessoa 1'), 'Matriz');
    await user.selectOptions(dialog.getByLabelText('Setor da pessoa 1'), 'Produção');
    await user.click(dialog.getByRole('button', { name: 'Adicionar à lista' }));
    const rows = [{ row: 1, name: 'Maria das Graças de Souza', registration: '12345', unit: 'Matriz', sector: 'Produção' }];
    await waitFor(() => expect(api.addSignupRoster).toHaveBeenLastCalledWith(rows, false));
    expect(vi.mocked(api.addSignupRoster).mock.calls[0]).toEqual([rows, true]);
    expect(await screen.findByText('Lista gravada: 1 nova.')).toBeVisible();
  });

  it('fills the fields with what is pasted from Excel, and saves nothing while a line is wrong', async () => {
    vi.mocked(api.addSignupRoster).mockResolvedValue(result({ added: 1, refused: [{ row: 2, message: 'Falta o nome completo.' }] }));
    const { user, dialog } = await add();
    await dialog.findByLabelText('Unidade da pessoa 1');
    await user.click(dialog.getByLabelText('Nome completo da pessoa 1'));
    await user.paste('Nome\tMatrícula\tUnidade\nMaria das Graças de Souza\t12345\tMATRIZ\nJoão\t12346\t');
    expect(dialog.getByLabelText('Nome completo da pessoa 1')).toHaveValue('Maria das Graças de Souza');
    expect(dialog.getByLabelText('Login (matrícula) da pessoa 1')).toHaveValue('12345');
    expect(dialog.getByLabelText('Unidade da pessoa 1')).toHaveValue('Matriz');
    expect(dialog.getByLabelText('Nome completo da pessoa 2')).toHaveValue('João');
    // and there is always a line for the next person
    expect(dialog.getByLabelText('Nome completo da pessoa 3')).toHaveValue('');

    await user.click(dialog.getByRole('button', { name: 'Adicionar à lista' }));
    expect(await dialog.findByText('Falta o nome completo.')).toBeVisible();
    expect(dialog.getByText(/Nada foi gravado ainda/)).toBeVisible();
    expect(vi.mocked(api.addSignupRoster).mock.calls.every(([, dryRun]) => dryRun)).toBe(true);

    vi.mocked(api.addSignupRoster).mockResolvedValue(result({ added: 2 }));
    await user.type(dialog.getByLabelText('Nome completo da pessoa 2'), ' Lima');
    await user.click(dialog.getByRole('button', { name: 'Adicionar à lista' }));
    await waitFor(() => expect(api.addSignupRoster).toHaveBeenLastCalledWith([expect.objectContaining({ name: 'Maria das Graças de Souza' }), expect.objectContaining({ row: 2, name: 'João Lima' })], false));
  });

  it('leaves a plain paste to the field, and shows a whole sheet before saving it', async () => {
    vi.mocked(api.addSignupRoster).mockImplementation(async rows => result({ added: rows.length }));
    const { user, dialog } = await add();
    await user.click(dialog.getByLabelText('Nome completo da pessoa 1'));
    await user.paste('José da Silva');
    expect(dialog.getByLabelText('Nome completo da pessoa 1')).toHaveValue('José da Silva');

    await user.paste(Array.from({ length: 60 }, (_, index) => `${1000 + index}\tPessoa Número ${index % 2 === 0 ? 'Par' : 'Ímpar'}`).join('\n'));
    await user.click(await dialog.findByRole('button', { name: 'Gravar na lista' }));
    await waitFor(() => expect(vi.mocked(api.addSignupRoster).mock.lastCall?.[0]).toHaveLength(60));
    expect(vi.mocked(api.addSignupRoster).mock.lastCall?.[1]).toBe(false);
    expect(await screen.findByText('Lista gravada: 60 novas.')).toBeVisible();
  });
});
