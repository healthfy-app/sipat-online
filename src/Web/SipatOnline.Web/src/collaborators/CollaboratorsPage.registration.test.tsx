import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { renderPage, prepareCollaboratorsTests } from '@/test/collaboratorsScene';

vi.mock('@/api', async importOriginal => (await import('@/test/collaboratorsApiDouble')).collaboratorsApi(importOriginal));

prepareCollaboratorsTests();

describe('collaborators', () => {
  it('a carga usa a planilha do RH: a senha vem da planilha e a linha sem senha é recusada com o motivo', async () => {
    const user = userEvent.setup();
    const downloads: Blob[] = [];
    Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: vi.fn((blob: Blob) => { downloads.push(blob); return 'blob:x'; }) });
    Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: vi.fn() });
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    vi.mocked(api.importParticipants).mockImplementation(async (_dryRun, rows) => ({
      created: 1, updated: 0, unchanged: 0,
      rejected: [{ row: 3, login: 'bia', message: 'Setor "Marketing" não está na lista da empresa.' }],
      credentials: [{ row: rows[0].row, name: 'Ana Costa', login: 'ana.costa' }],
    }));
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Adicionar colaboradores' }));
    const dialog = await screen.findByRole('dialog', { name: 'Adicionar colaboradores' });
    await user.click(within(dialog).getByRole('button', { name: 'Importar planilha' }));
    await user.upload(within(dialog).getByLabelText('Planilha'), new File([
      'Login;Senha;Nome completo;*setor\nana.costa;Ana@2026x;Ana Costa;Produção\nbia;Bia@2026x;Bia;Marketing\ncarla;;Carla;Produção\n',
    ], 'carga.csv', { type: 'text/csv' }));

    expect(await within(dialog).findByText(/serão criados/)).toHaveTextContent('1 serão criados · 0 atualizados · 0 sem mudança · 2 recusados');
    expect(within(dialog).getByText('Linha 3 · bia: Setor "Marketing" não está na lista da empresa.')).toBeVisible();
    expect(within(dialog).getByText('Linha 4 · carla: Falta senha.')).toBeVisible();
    expect(within(dialog).getByText('Colunas reconhecidas: Login, Senha, Nome completo, Setor')).toBeVisible();
    const [dryRun, previewRows] = vi.mocked(api.importParticipants).mock.calls[0];
    expect(dryRun).toBe(true);
    // the line without a password never reaches the server; the others carry the password of the sheet
    expect(previewRows.map(row => [row.row, row.password])).toEqual([[2, 'Ana@2026x'], [3, 'Bia@2026x']]);

    await user.click(within(dialog).getByRole('button', { name: 'Confirmar carga' }));
    await waitFor(() => expect(api.importParticipants).toHaveBeenCalledTimes(2));
    expect(vi.mocked(api.importParticipants).mock.calls[1][0]).toBe(false);
    expect(vi.mocked(api.importParticipants).mock.calls[1][1]).toEqual(previewRows);

    await user.click(within(dialog).getByRole('button', { name: 'Baixar o arquivo de acessos' }));
    const csv = await new Promise<string>(resolve => { const reader = new FileReader(); reader.onload = () => resolve(String(reader.result)); reader.readAsText(downloads[downloads.length - 1]); });
    expect(csv).toContain('"Ana Costa";"ana.costa";"Ana@2026x"');
    // the passwords are in the sheet the company already has: closing does not ask for the file
    await user.click(within(dialog).getByRole('button', { name: 'Concluir' }));
    await waitFor(() => expect(screen.queryByRole('dialog', { name: 'Adicionar colaboradores' })).not.toBeInTheDocument());
  });

  it('a carga grava em partes de 100 e, quando uma parte falha, tenta de novo só as que faltam', async () => {
    const user = userEvent.setup();
    const created = (rows: api.ImportRow[]) => ({
      created: rows.length, updated: 0, unchanged: 0, rejected: [],
      credentials: rows.map(row => ({ row: row.row, name: row.name ?? '', login: row.login ?? '' })),
    });
    let failSecond: (error: Error) => void = () => undefined;
    let saves = 0;
    vi.mocked(api.importParticipants).mockImplementation((dryRun, rows) => {
      if (dryRun) return Promise.resolve(created(rows));
      saves++;
      return saves === 2 ? new Promise((_, reject) => { failSecond = reject; }) : Promise.resolve(created(rows));
    });
    const sheet = ['Login;Senha;Nome completo', ...Array.from({ length: 250 }, (_, index) => `p${index};Senha@${index}x;Pessoa ${index}`)].join('\n');
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Adicionar colaboradores' }));
    const dialog = await screen.findByRole('dialog', { name: 'Adicionar colaboradores' });
    await user.click(within(dialog).getByRole('button', { name: 'Importar planilha' }));
    await user.upload(within(dialog).getByLabelText('Planilha'), new File([sheet], 'carga.csv', { type: 'text/csv' }));

    expect(await within(dialog).findByText(/serão criados/)).toHaveTextContent('250 serão criados');
    await user.click(within(dialog).getByRole('button', { name: 'Confirmar carga' }));
    expect(await within(dialog).findByText('Gravando… 100 de 250')).toBeVisible();
    failSecond(new Error('A requisição demorou demais.'));

    expect(await within(dialog).findByRole('alert')).toHaveTextContent(
      'A carga parou na linha 102. As pessoas já gravadas estão no arquivo de acessos. Tente de novo para gravar o restante.');
    expect(within(dialog).getByText(/100 criados/)).toBeVisible();

    await user.click(within(dialog).getByRole('button', { name: 'Tentar de novo' }));
    expect(await within(dialog).findByText(/250 criados/)).toBeVisible();
    const calls = vi.mocked(api.importParticipants).mock.calls;
    expect(calls.filter(([dryRun]) => dryRun).map(([, rows]) => rows.length)).toEqual([250]);
    const saved = calls.filter(([dryRun]) => !dryRun).map(([, rows]) => [rows[0].row, rows.length]);
    expect(saved).toEqual([[2, 100], [102, 100], [102, 100], [202, 50]]);
    expect(within(dialog).queryByRole('button', { name: 'Tentar de novo' })).not.toBeInTheDocument();
  });

  it('o cadastro de um colaborador só cria: recusa quem já existe e mostra o login de quem foi criado', async () => {
    const user = userEvent.setup();
    vi.mocked(api.importParticipants)
      .mockResolvedValueOnce({ created: 0, updated: 0, unchanged: 0, rejected: [{ row: 1, login: 'ana', message: 'Já existe um colaborador com esse login ou matrícula.' }], credentials: [] })
      .mockResolvedValueOnce({ created: 1, updated: 0, unchanged: 0, rejected: [], credentials: [{ row: 1, name: 'Ana Costa', login: 'ana.costa' }] });
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Adicionar colaboradores' }));
    const dialog = await screen.findByRole('dialog', { name: 'Adicionar colaboradores' });
    await user.type(within(dialog).getByLabelText('Nome'), 'Ana Costa');
    await user.type(within(dialog).getByLabelText('Login (opcional)'), 'ana');
    await user.type(within(dialog).getByLabelText('Senha inicial'), 'Senha12345');
    await user.click(within(dialog).getByRole('button', { name: 'Adicionar colaborador' }));

    expect(await within(dialog).findByRole('alert')).toHaveTextContent('Já existe um colaborador com esse login ou matrícula.');
    expect(api.importParticipants).toHaveBeenCalledWith(false, [{ row: 1, name: 'Ana Costa', login: 'ana', password: 'Senha12345' }], { createOnly: true });

    await user.clear(within(dialog).getByLabelText('Login (opcional)'));
    await user.click(within(dialog).getByRole('button', { name: 'Adicionar colaborador' }));
    expect(await within(dialog).findByText('Ana Costa foi adicionada. Login: ana.costa.')).toBeVisible();
    expect(vi.mocked(api.importParticipants).mock.calls[1][2]).toEqual({ createOnly: true });
  });
});
