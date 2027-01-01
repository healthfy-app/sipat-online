import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { row, registry, renderPage, prepareCollaboratorsTests } from '@/test/collaboratorsScene';

vi.mock('@/api', async importOriginal => (await import('@/test/collaboratorsApiDouble')).collaboratorsApi(importOriginal));

prepareCollaboratorsTests();

describe('collaborators', () => {
  it('opens on every training, and one chosen shows only who receives it', async () => {
    const user = userEvent.setup();
    const training = (id: string, title: string, startsAt: string) =>
      ({ id, tenantId: 't', title, description: null, startsAt, endsAt: '2099-01-01T00:00:00Z', status: 'Published' as const, createdAt: startsAt });
    vi.mocked(api.listSipatEvents).mockResolvedValue({ offset: 0, limit: 100, totalCount: 2,
      items: [training('sipat', 'SIPAT 2026', '2026-11-09T00:00:00Z'), training('fogo', 'Treinamento contra incêndios', '2026-11-20T00:00:00Z')] });
    vi.mocked(api.listSipatPlans).mockResolvedValue([{ sipatEventId: 'sipat', days: 1, videos: 2 }, { sipatEventId: 'fogo', days: 1, videos: 2 }]);
    vi.mocked(api.listLearningParticipation).mockResolvedValue([
      { ...row('p-1', 2), sipatEventId: 'sipat', sipatTitle: 'SIPAT 2026', sipatStartsAt: '2026-11-09T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: 'Published' },
      { ...row('p-1', 0), trackId: 't-fogo', sipatEventId: 'fogo', sipatTitle: 'Treinamento contra incêndios', sipatStartsAt: '2026-11-20T00:00:00Z', sipatEndsAt: '2099-01-01T00:00:00Z', sipatStatus: 'Published' },
    ]);
    renderPage();
    const table = await screen.findByRole('table', { name: 'Colaboradores da empresa' });

    // it is the list of the people: it opens on every training, with everyone (Maria finished one of two)
    const picker = await screen.findByRole('combobox', { name: 'Treinamento' });
    expect(picker).toHaveValue('');
    expect(within(table).getByRole('progressbar', { name: '50% concluído' })).toBeVisible();
    expect(within(table).getByText('José Maria Santos')).toBeVisible();

    // each person's situation is in the training chosen, and who does not receive it stays out until asked for
    await user.selectOptions(picker, 'sipat');
    expect(within(table).getByRole('progressbar', { name: '100% concluído' })).toBeVisible();
    expect(within(table).queryByText('José Maria Santos')).not.toBeInTheDocument();
    expect(screen.getByRole('region', { name: 'Resumo dos colaboradores' })).toHaveTextContent(/Recebem\D*1/);
    expect(screen.getByText('mais 1 não recebe')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Mostrar' }));
    expect(within(table).getByText('José Maria Santos')).toBeVisible();

    await user.selectOptions(picker, 'fogo');
    expect(within(table).queryByRole('progressbar', { name: '100% concluído' })).not.toBeInTheDocument();
    expect(within(table).queryByText('José Maria Santos')).not.toBeInTheDocument();
  });

  it('shows no training picker when the company has a single training', async () => {
    renderPage();
    await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    expect(screen.queryByRole('combobox', { name: 'Treinamento' })).not.toBeInTheDocument();
  });

  it('lists everyone with where they got to, and filters by name and situation', async () => {
    const user = userEvent.setup();
    renderPage();
    const table = await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    expect(within(table).getAllByRole('row')).toHaveLength(4);
    expect(within(table).getByRole('progressbar', { name: '100% concluído' })).toBeVisible();
    expect(screen.getByRole('region', { name: 'Resumo dos colaboradores' })).toHaveTextContent('3');

    await user.type(screen.getByRole('searchbox'), 'ana');
    // the list follows the search once the typing pauses
    await waitFor(() => expect(within(table).getAllByRole('row')).toHaveLength(2));
    expect(within(table).getByText('Ana Lima')).toBeVisible();
    await user.clear(screen.getByRole('searchbox'));
    await user.selectOptions(screen.getByLabelText('Situação'), 'completed');
    expect(within(table).getAllByRole('row')).toHaveLength(2);
    expect(within(table).getByText('Maria José Oliveira')).toBeVisible();
  });

  it('puts the people of a number on top in the list, and back with the same number', async () => {
    const user = userEvent.setup();
    renderPage();
    const table = await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    const finished = within(screen.getByRole('region', { name: 'Resumo dos colaboradores' })).getByRole('button', { name: /Concluíram/ });
    await user.type(screen.getByRole('searchbox'), 'ana');
    await user.click(finished);
    // the search goes: the list is of everyone in the number
    expect(screen.getByRole('searchbox')).toHaveValue('');
    await waitFor(() => expect(within(table).getAllByRole('row')).toHaveLength(2));
    expect(within(table).getByText('Maria José Oliveira')).toBeVisible();
    expect(finished).toHaveAttribute('aria-pressed', 'true');
    await user.click(finished);
    await waitFor(() => expect(within(table).getAllByRole('row').length).toBeGreaterThan(2));
    expect(finished).toHaveAttribute('aria-pressed', 'false');
  });

  it('keeps the unit filter in its place when the company has no units, saying there are none', async () => {
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ ...registry(), units: [] });
    renderPage();
    await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    expect(screen.getByLabelText('Filtrar por setor')).toBeVisible();
    expect(within(screen.getByLabelText('Filtrar por unidade')).getByRole('option', { name: 'Nenhuma unidade cadastrada' })).toBeDisabled();
  });

  it('keeps the page usable without the new columns when the profiles fail to load', async () => {
    vi.mocked(api.listParticipantProfiles).mockRejectedValue(new Error('Falha ao carregar os cadastros.'));
    renderPage();
    const table = await screen.findByRole('table', { name: 'Colaboradores da empresa' });
    expect(await screen.findByRole('alert')).toHaveTextContent('Falha ao carregar os cadastros.');
    expect(within(table).getAllByRole('row')).toHaveLength(4);
    expect(within(table).queryByRole('columnheader', { name: 'Setor' })).not.toBeInTheDocument();
  });
});
