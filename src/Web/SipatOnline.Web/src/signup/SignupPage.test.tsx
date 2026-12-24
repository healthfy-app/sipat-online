import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { sessionOf } from '@/test/testSession';
import SignupPage from './SignupPage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  openSignup: vi.fn(), sendSignup: vi.fn(), getSignupStatus: vi.fn(), getSignupWays: vi.fn(),
}));

const key = '7K2M9-QXD4T-RB8WH';
const tenant = { tenantKey: 'acme', tenantName: 'Acme Alimentos', logoReference: '/logo.png', primaryColor: '#8B1E3F', secondaryColor: '#FFFFFF', customDomain: null };
const opening: api.SignupOpening = {
  company: 'Acme Alimentos', unit: null, sector: null, rosterOnly: false, registration: 'required', email: 'none', phone: 'none', picture: 'optional',
  units: [{ id: 'u-1', name: 'Matriz', sectors: [{ id: 's-1', name: 'Produção' }, { id: 's-2', name: 'Limpeza' }] }, { id: 'u-2', name: 'Filial', sectors: [] }],
};
const waiting: api.SignupReceipt = { status: 'pending', login: '12345', name: 'Maria das Graças de Souza', unit: 'Matriz', sector: 'Produção' };
const onSignIn = vi.fn();
const onSignOut = vi.fn();

function open(address = `/cadastro#${key}`, session: api.IdentitySession | null = null) {
  return render(<MemoryRouter initialEntries={[address]}><Routes>
    <Route element={<SignupPage landing={() => '/learning'} onSignIn={onSignIn} onSignOut={onSignOut} session={session} tenant={tenant} />} path="/cadastro" />
    <Route element={<p>Os treinamentos</p>} path="/learning" />
    <Route element={<p>O login</p>} path="/login" />
  </Routes></MemoryRouter>);
}
/** Fills everything in, up to the password. */
async function fill(user = userEvent.setup(), password = 'galo7verde') {
  await user.type(await screen.findByLabelText('Nome completo'), 'Maria das Graças de Souza');
  await user.type(screen.getByLabelText('Login'), '12.345');
  await user.click(screen.getByRole('button', { name: 'Continuar' }));
  await user.click(await screen.findByRole('radio', { name: 'Matriz' }));
  await user.click(await screen.findByRole('radio', { name: 'Produção' }));
  await user.click(screen.getByRole('button', { name: 'Continuar' }));
  await user.click(await screen.findByRole('button', { name: 'Pular por enquanto' }));
  await user.type(await screen.findByLabelText('Crie uma senha'), password);
  await user.click(screen.getByRole('button', { name: 'Criar meu cadastro' }));
  return user;
}

beforeEach(() => {
  sessionStorage.clear();
  vi.mocked(api.openSignup).mockResolvedValue(opening);
  vi.mocked(api.sendSignup).mockResolvedValue(waiting);
  vi.mocked(api.getSignupStatus).mockResolvedValue(waiting);
  vi.mocked(api.getSignupWays).mockResolvedValue({ available: true, door: true, links: false });
});
afterEach(() => { cleanup(); vi.useRealTimers(); vi.resetAllMocks(); });

describe('signing up by the link', () => {
  it('asks one thing at a time and ends at the badge, waiting for the company', async () => {
    open();
    await fill();

    expect(await screen.findByRole('heading', { name: 'Cadastro enviado, Maria' })).toBeVisible();
    expect(screen.getByRole('img', { name: /Crachá: Maria das Graças de Souza, Produção · Matriz, login 12345, Aguardando liberação/ })).toBeVisible();
    expect(api.openSignup).toHaveBeenCalledWith('7K2M9QXD4TRB8WH');
    expect(api.sendSignup).toHaveBeenCalledTimes(1);
    expect(vi.mocked(api.sendSignup).mock.calls[0][0]).toMatchObject({
      key: '7K2M9QXD4TRB8WH', name: 'Maria das Graças de Souza', registration: '12.345', unitId: 'u-1', sectorId: 's-1', email: null, phone: null, password: 'galo7verde', pictureBase64: null,
    });
    // the password is nowhere but in the memory of this page
    expect(JSON.stringify({ ...sessionStorage, ...localStorage })).not.toContain('galo7verde');
  });

  it('holds the step while something is missing, and takes any password but a short one or the login itself', async () => {
    const user = userEvent.setup();
    open();
    await user.type(await screen.findByLabelText('Nome completo'), 'Maria');
    await user.click(screen.getByRole('button', { name: 'Continuar' }));
    expect(await screen.findByText(/nome e sobrenome/)).toBeVisible();
    expect(screen.getByText('Escreva o seu login.')).toBeVisible();

    await user.clear(screen.getByLabelText('Nome completo'));
    await fill(user, '12345');
    expect(await screen.findByText('A senha precisa de pelo menos 6 caracteres.')).toBeVisible();
    expect(api.sendSignup).not.toHaveBeenCalled();

    // the rules are the ones of any password: an easy one is the person's own choice
    await user.type(screen.getByLabelText('Crie uma senha'), '6');
    expect(screen.getByText('Diferente do login')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Criar meu cadastro' }));
    await waitFor(() => expect(vi.mocked(api.sendSignup).mock.calls[0][0]).toMatchObject({ password: '123456' }));
  });

  it('skips what the link already says', async () => {
    vi.mocked(api.openSignup).mockResolvedValue({ ...opening, unit: { id: 'u-1', name: 'Matriz' }, sector: { id: 's-1', name: 'Produção' }, units: [{ id: 'u-1', name: 'Matriz', sectors: [] }], registration: 'none', picture: 'none' });
    const user = userEvent.setup();
    open();
    await user.type(await screen.findByLabelText('Nome completo'), 'Maria Souza');
    expect(screen.queryByLabelText('Login')).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Continuar' }));
    await user.type(await screen.findByLabelText('Crie uma senha'), 'galo7verde');
    await user.click(screen.getByRole('button', { name: 'Criar meu cadastro' }));
    await waitFor(() => expect(api.sendSignup).toHaveBeenCalled());
    expect(vi.mocked(api.sendSignup).mock.calls[0][0]).toMatchObject({ registration: null, unitId: 'u-1', sectorId: 's-1' });
  });

  it('lets in at once who the company already expects, with the password just chosen', async () => {
    const approved = { ...waiting, status: 'approved' as const };
    vi.mocked(api.sendSignup).mockResolvedValue(approved);
    vi.mocked(api.getSignupStatus).mockResolvedValue(approved);
    onSignIn.mockResolvedValue(sessionOf('Collaborator', { id: 'p', loginIdentifier: '12345', displayName: 'Maria' }));
    open();
    const user = await fill();
    expect(await screen.findByRole('heading', { name: 'Tudo certo, Maria' })).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Entrar agora' }));
    expect(onSignIn).toHaveBeenCalledWith('12345', 'galo7verde');
    expect(await screen.findByText('Os treinamentos')).toBeVisible();
    // who comes next on this device does not find this person's badge
    expect(Object.keys(sessionStorage).filter(name => name.includes('sent') || name.includes('draft'))).toEqual([]);
  });

  it('says what the server refused beside the field it is about', async () => {
    vi.mocked(api.sendSignup).mockRejectedValue(new api.ApiError('Esse login já tem cadastro.', 409, 'signup.person.exists'));
    open();
    await fill();
    expect(await screen.findByText('Esse login já tem cadastro.')).toBeVisible();
    expect(screen.getByLabelText('Login')).toHaveAttribute('aria-invalid', 'true');
  });

  it('sends the same form again when the answer does not come, as the same person', async () => {
    vi.mocked(api.sendSignup).mockRejectedValueOnce(new TypeError('Failed to fetch')).mockRejectedValueOnce(new api.ApiError('', 429)).mockResolvedValue(waiting);
    open();
    await fill();
    expect(await screen.findByRole('heading', { name: 'Cadastro enviado, Maria' }, { timeout: 10_000 })).toBeVisible();
    const receipts = vi.mocked(api.sendSignup).mock.calls.map(([form]) => form.receipt);
    expect(receipts).toHaveLength(3);
    expect(new Set(receipts).size).toBe(1);
  }, 25_000);

  it('empties itself when left halfway, so the next person on the device sees nothing of this one', async () => {
    vi.useFakeTimers();
    const pass = (minutes: number) => act(() => vi.advanceTimersByTimeAsync(minutes * 60_000));
    const write = (label: string, value: string) => fireEvent.change(screen.getByLabelText(label), { target: { value } });
    const view = open();
    await pass(0);
    write('Nome completo', 'Maria das Graças de Souza');
    write('Login', '12345');
    await pass(14);
    expect(screen.getByLabelText('Nome completo')).toHaveValue('Maria das Graças de Souza');
    await pass(1.1);
    expect(screen.getByLabelText('Nome completo')).toHaveValue('');
    expect(JSON.stringify({ ...sessionStorage })).not.toContain('Maria');

    // and the same when the page was closed in between
    write('Nome completo', 'João Lima');
    view.unmount();
    await pass(16);
    open();
    await pass(0);
    expect(screen.getByLabelText('Nome completo')).toHaveValue('');
    expect(JSON.stringify({ ...sessionStorage })).not.toContain('João');
  });

  it('opens by itself when the first try does not get through', async () => {
    vi.useFakeTimers();
    vi.mocked(api.openSignup).mockRejectedValueOnce(new TypeError('Failed to fetch')).mockResolvedValue(opening);
    open();
    await act(() => vi.advanceTimersByTimeAsync(2500));
    expect(screen.getByLabelText('Nome completo')).toBeVisible();
  });

  it('comes back to the badge after a reload, and follows it until the company decides', async () => {
    const view = open();
    await fill();
    await screen.findByRole('heading', { name: 'Cadastro enviado, Maria' });
    view.unmount();
    vi.mocked(api.getSignupStatus).mockResolvedValue({ ...waiting, status: 'refused' });
    open();
    expect(await screen.findByRole('heading', { name: 'Cadastro não liberado' })).toBeVisible();
    expect(api.openSignup).toHaveBeenCalledTimes(1);
    expect(vi.mocked(api.getSignupStatus).mock.lastCall?.[0]).toBe(vi.mocked(api.sendSignup).mock.calls[0][0].receipt);
  });
});

describe('signing up from the login page', () => {
  it('opens without a key, and ends at the badge, waiting for the company', async () => {
    vi.mocked(api.getSignupStatus).mockResolvedValueOnce(waiting).mockResolvedValue({ ...waiting, status: 'refused' });
    const view = open('/cadastro');
    await fill();
    expect(await screen.findByRole('heading', { name: 'Cadastro enviado, Maria' })).toBeVisible();
    expect(api.openSignup).toHaveBeenCalledWith(null);
    expect(vi.mocked(api.sendSignup).mock.calls[0][0]).toMatchObject({ key: null, name: 'Maria das Graças de Souza', registration: '12.345', unitId: 'u-1', sectorId: 's-1' });

    // a reload comes back to the badge, and there is nobody who sent a link to talk to
    view.unmount();
    open('/cadastro');
    expect(await screen.findByRole('heading', { name: 'Cadastro não liberado' })).toBeVisible();
    expect(screen.getByText('A empresa não liberou este cadastro. Fale com o RH.')).toBeVisible();
    expect(api.openSignup).toHaveBeenCalledTimes(1);
  });

  it('speaks of keys only where there is a link to have one of', async () => {
    const view = open('/cadastro');
    await screen.findByLabelText('Nome completo');
    expect(screen.queryByRole('link', { name: 'Tenho uma chave' })).not.toBeInTheDocument();
    view.unmount();

    vi.mocked(api.getSignupWays).mockResolvedValue({ available: true, door: true, links: true });
    const user = userEvent.setup();
    open('/cadastro');
    await user.click(await screen.findByRole('link', { name: 'Tenho uma chave' }));
    await user.type(await screen.findByLabelText('Chave de acesso'), '7k2m9qxd');
    expect(await screen.findByText(/Sem chave, você faz o cadastro do mesmo jeito/)).toBeVisible();
    await user.click(screen.getByRole('link', { name: 'Continuar sem chave' }));
    expect(await screen.findByLabelText('Nome completo')).toBeVisible();

    await user.click(await screen.findByRole('link', { name: 'Tenho uma chave' }));
    await user.type(await screen.findByLabelText('Chave de acesso'), key.toLowerCase());
    await user.click(screen.getByRole('button', { name: 'Continuar' }));
    expect(await screen.findByLabelText('Nome completo')).toBeVisible();
    expect(api.openSignup).toHaveBeenLastCalledWith('7K2M9QXD4TRB8WH');
  });

  it('sends what was filled in nowhere when the company closes it meanwhile, and says so', async () => {
    vi.mocked(api.sendSignup).mockRejectedValue(new api.ApiError('A empresa não está recebendo cadastros pela tela de login.', 410, 'signup.door.closed'));
    vi.mocked(api.getSignupWays).mockResolvedValue({ available: false, door: false, links: false });
    open('/cadastro');
    await fill();
    expect(await screen.findByRole('heading', { name: 'O cadastro por aqui foi encerrado' })).toBeVisible();
    expect(screen.getByText('A empresa não está recebendo cadastros pela tela de login.')).toBeVisible();
    expect(screen.queryByRole('link', { name: 'Continuar sem chave' })).not.toBeInTheDocument();
  });

  it('keeps what one person wrote here apart from what another wrote by a link', async () => {
    const view = open('/cadastro');
    fireEvent.change(await screen.findByLabelText('Nome completo'), { target: { value: 'Maria Souza' } });
    view.unmount();
    open();
    expect(await screen.findByLabelText('Nome completo')).toHaveValue('');
  });
});

describe('a link that does not take anyone', () => {
  it('says why, and takes another key', async () => {
    vi.mocked(api.openSignup).mockRejectedValueOnce(new api.ApiError('O prazo deste link terminou.', 410, 'signup.link.expired')).mockResolvedValue(opening);
    const user = userEvent.setup();
    open();
    expect(await screen.findByText('O prazo deste link terminou.')).toBeVisible();
    await user.type(screen.getByLabelText('Tem outra chave? Escreva aqui'), 'aaaaabbbbbccccc');
    await user.click(await screen.findByRole('button', { name: 'Usar esta chave' }));
    expect(await screen.findByLabelText('Nome completo')).toBeVisible();
    expect(api.openSignup).toHaveBeenLastCalledWith('AAAAABBBBBCCCCC');
  });

  it('takes who came by it to the waiting list, without any key', async () => {
    vi.mocked(api.openSignup).mockRejectedValueOnce(new api.ApiError('As vagas deste link acabaram.', 409, 'signup.link.full')).mockResolvedValue(opening);
    const user = userEvent.setup();
    open();
    expect(await screen.findByText('As vagas deste link acabaram.')).toBeVisible();
    await user.click(await screen.findByRole('link', { name: 'Continuar sem chave' }));
    await fill(user);
    expect(await screen.findByRole('heading', { name: 'Cadastro enviado, Maria' })).toBeVisible();
    expect(screen.getByText(/Você está na lista de espera/)).toBeVisible();
    expect(api.openSignup).toHaveBeenLastCalledWith(null);
    expect(vi.mocked(api.sendSignup).mock.calls[0][0]).toMatchObject({ key: null });
  });

  it('asks for the key when the address has none and the login page takes nobody', async () => {
    vi.mocked(api.openSignup).mockRejectedValueOnce(new api.ApiError('A empresa não está recebendo cadastros pela tela de login.', 410, 'signup.door.closed'));
    vi.mocked(api.getSignupWays).mockResolvedValue({ available: true, door: false, links: true });
    const user = userEvent.setup();
    open('/cadastro');
    await user.type(await screen.findByLabelText('Chave de acesso'), '7k2m9');
    await user.click(screen.getByRole('button', { name: 'Continuar' }));
    expect(screen.getByText(/A chave tem de 6 a 20 letras e números/)).toBeVisible();
    expect(screen.queryByRole('link', { name: 'Continuar sem chave' })).not.toBeInTheDocument();
    expect(api.openSignup).toHaveBeenCalledTimes(1);
  });

  it('does not sign up one person in the account of another', async () => {
    const user = userEvent.setup();
    open(`/cadastro#${key}`, sessionOf('Collaborator', { id: 'x', loginIdentifier: 'joao', displayName: 'João Lima' }));
    const page = screen.getByRole('heading', { name: 'Este aparelho já tem alguém conectado' }).closest('div') as HTMLElement;
    expect(page).toBeVisible();
    expect(api.openSignup).not.toHaveBeenCalled();
    onSignOut.mockResolvedValue(undefined);
    await user.click(screen.getByRole('button', { name: 'Sair e cadastrar outra pessoa' }));
    expect(onSignOut).toHaveBeenCalled();
    expect(within(document.body).getByRole('link', { name: 'Continuar como João' })).toHaveAttribute('href', '/learning');
  });
});
