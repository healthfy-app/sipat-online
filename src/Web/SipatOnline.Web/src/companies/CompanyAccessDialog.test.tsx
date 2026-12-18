import { cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import CompanyAccessDialog from './CompanyAccessDialog';

vi.mock('@/api', async importOriginal => ({ ...(await importOriginal<typeof import('@/api')>()), changeCompanyAccess: vi.fn() }));

beforeEach(() => { vi.useFakeTimers({ toFake: ['Date'] }); vi.setSystemTime(new Date('2026-12-18T15:00:00Z')); });
afterEach(() => { cleanup(); vi.useRealTimers(); vi.resetAllMocks(); });

const open = (accessUntil: string | null, onSaved = vi.fn(), isDemo = false) => {
  render(<CompanyAccessDialog accessUntil={accessUntil} companyId="c1" companyName="Aurora" isDemo={isDemo} onClose={() => undefined} onSaved={onSaved} />);
  return { user: userEvent.setup({ advanceTimers: () => undefined }), onSaved };
};

describe('the term of a company', () => {
  it('+30 dias counts from today in Brasília, whatever the date was', async () => {
    vi.mocked(api.changeCompanyAccess).mockResolvedValue({ accessUntil: '2027-01-17' });
    const { user, onSaved } = open('2026-12-01');
    await user.click(screen.getByRole('button', { name: '+30 dias' }));
    expect(screen.getByLabelText('Aberta até')).toHaveValue('2027-01-17');
    await user.type(screen.getByLabelText('Motivo'), 'compra pelo boleto');
    await user.click(screen.getByRole('button', { name: 'Salvar prazo' }));
    expect(api.changeCompanyAccess).toHaveBeenCalledWith('c1', '2027-01-17', 'compra pelo boleto');
    await waitFor(() => expect(onSaved).toHaveBeenCalledWith('2027-01-17'));
  });

  it('Sem prazo sends null', async () => {
    vi.mocked(api.changeCompanyAccess).mockResolvedValue({ accessUntil: null });
    const { user, onSaved } = open('2027-01-15');
    await user.click(screen.getByRole('button', { name: 'Sem prazo' }));
    await user.click(screen.getByRole('button', { name: 'Salvar prazo' }));
    expect(api.changeCompanyAccess).toHaveBeenCalledWith('c1', null, '');
    await waitFor(() => expect(onSaved).toHaveBeenCalledWith(null));
  });

  it('warns that a day in the past closes the company now, and shows what the server refused', async () => {
    vi.mocked(api.changeCompanyAccess).mockRejectedValue(new Error('O motivo passa de 200 letras.'));
    const { user } = open(null);
    await user.type(screen.getByLabelText('Aberta até'), '2026-12-10');
    expect(screen.getByText(/a empresa fecha agora/)).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Salvar prazo' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('O motivo passa de 200 letras.');
  });

  it('a demonstration takes a date, but never one in the past', async () => {
    vi.mocked(api.changeCompanyAccess).mockResolvedValue({ accessUntil: '2027-01-17' });
    const { user, onSaved } = open(null, vi.fn(), true);
    await user.type(screen.getByLabelText('Aberta até'), '2026-12-10');
    expect(screen.getByRole('alert')).toHaveTextContent('Uma demonstração não é encerrada');
    expect(screen.getByRole('button', { name: 'Salvar prazo' })).toBeDisabled();
    await user.click(screen.getByRole('button', { name: '+30 dias' }));
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Salvar prazo' }));
    expect(api.changeCompanyAccess).toHaveBeenCalledWith('c1', '2027-01-17', '');
    await waitFor(() => expect(onSaved).toHaveBeenCalledWith('2027-01-17'));
  });
});
