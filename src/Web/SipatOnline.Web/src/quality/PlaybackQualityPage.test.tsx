import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import PlaybackQualityPage from './PlaybackQualityPage';

vi.mock('@/api', async (importOriginal) => ({ ...(await importOriginal<typeof import('@/api')>()), getCompanyPlaybackQuality: vi.fn(), listQualityViewers: vi.fn() }));

const indicator = (value: number | null, level: api.QualityLevel | null) => ({ value, level });
const none = indicator(null, null);

function indicators(overrides: Partial<api.QualityIndicators> = {}): api.QualityIndicators {
  return {
    sessions: 4, startedSessions: 3, neverStartedPercent: indicator(25, 'Poor'), stalledSessionsPercent: indicator(66.666, 'Poor'),
    averageStartupMilliseconds: indicator(2000, 'Attention'), stalledTimePercent: indicator(0.5, 'Good'), ...overrides,
  };
}

function quality(overrides: Partial<api.CompanyPlaybackQuality> = {}): api.CompanyPlaybackQuality {
  return {
    companyId: 'c1', companyName: 'Acme', companyKey: 'acme',
    sipats: [{ id: 's1', title: 'SIPAT 2026', startsAt: '2026-11-10T00:00:00Z' }, { id: 's2', title: 'SIPAT 2025', startsAt: '2025-11-10T00:00:00Z' }],
    sipatId: 's1', day: null, days: [1, 2], indicators: indicators(),
    byHour: Array.from({ length: 24 }, (_, hour) => ({ hour, sessions: 0, stalledSessions: 0 })),
    byConnection: [{ key: '4g', indicators: indicators() }], byDevice: [{ key: 'phone', indicators: indicators() }],
    byQuality: [{ key: 'single', indicators: indicators() }], byDay: [{ key: '1', indicators: indicators() }],
    byDelivery: [{ key: 'storage', indicators: indicators({ sessions: 3 }) }, { key: 'server', indicators: indicators({ sessions: 1 }) }],
    videos: [{ videoId: 'v1', title: 'Uso de EPI', indicators: indicators() }],
    people: [{ participantId: 'p1', displayName: 'João Silva', loginIdentifier: 'joao.silva', sessions: 3, neverStarted: 2, stalledTimePercent: 0 }],
    ...overrides,
  };
}

function renderPage() {
  return render(
    <MemoryRouter initialEntries={['/platform/companies/c1/qualidade']}>
      <Routes><Route element={<PlaybackQualityPage />} path="/platform/companies/:companyId/qualidade" /></Routes>
    </MemoryRouter>,
  );
}

afterEach(cleanup);
beforeEach(() => vi.mocked(api.getCompanyPlaybackQuality).mockReset().mockResolvedValue(quality()));

describe('playback quality page', () => {
  it('tells how many videos came straight from the storage and how many needed our server', async () => {
    renderPage();
    const card = within((await screen.findByText('Por caminho do vídeo')).closest('[data-slot="card"]') as HTMLElement ?? document.body);
    expect(card.getByText('Direto do armazenamento')).toBeVisible();
    expect(card.getByRole('button', { name: '3 sessões' })).toBeVisible();
    expect(card.getByText('Pelo servidor')).toBeVisible();
    expect(card.getByRole('button', { name: '1 sessão' })).toBeVisible();
  });

  it('leaves that card out for an answer from before the way was measured', async () => {
    vi.mocked(api.getCompanyPlaybackQuality).mockResolvedValue(quality({ byDelivery: undefined }));
    renderPage();
    await screen.findByText('Por qualidade');
    expect(screen.queryByText('Por caminho do vídeo')).not.toBeInTheDocument();
  });

  it('shows the four indicators with their traffic lights', async () => {
    renderPage();
    const stalled = within(await screen.findByRole('group', { name: 'Sessões com travamento' }));
    expect(stalled.getByText('66,7%')).toBeVisible();
    expect(stalled.getByText('Ruim')).toBeVisible();
    const startup = within(screen.getByRole('group', { name: 'Tempo médio para começar' }));
    expect(startup.getByText('2,0 s')).toBeVisible();
    expect(startup.getByText('Atenção')).toBeVisible();
    const watched = within(screen.getByRole('group', { name: 'Vídeos assistidos' }));
    expect(watched.getByText('3')).toBeVisible();
    expect(watched.getByText('25,0% não começaram')).toBeVisible();
    expect(within(screen.getByRole('group', { name: 'Tempo travado' })).getByText('Bom')).toBeVisible();
  });

  it('explains what will appear when the SIPAT has no data yet', async () => {
    vi.mocked(api.getCompanyPlaybackQuality).mockResolvedValue(quality({
      indicators: indicators({ sessions: 0, startedSessions: 0, neverStartedPercent: none, stalledSessionsPercent: none, averageStartupMilliseconds: none, stalledTimePercent: none }),
    }));
    renderPage();

    expect(await screen.findByRole('heading', { name: 'Ainda não há dados de vídeo' })).toBeVisible();
    expect(screen.getByRole('combobox', { name: 'Treinamento' })).toBeVisible();
    expect(screen.getByRole('combobox', { name: 'Dia' })).toBeVisible();
  });

  it('reloads for the chosen SIPAT and day', async () => {
    const user = userEvent.setup();
    renderPage();
    await user.selectOptions(await screen.findByRole('combobox', { name: 'Treinamento' }), 's2');
    await user.selectOptions(screen.getByRole('combobox', { name: 'Dia' }), '2');

    await waitFor(() => expect(api.getCompanyPlaybackQuality).toHaveBeenLastCalledWith('c1', { sipatId: 's2', day: 2 }));
  });

  it('offers the one-page summary as the main action', async () => {
    renderPage();
    expect(await screen.findByRole('link', { name: 'Baixar resumo' }))
      .toHaveAttribute('href', '/api/platform/companies/c1/playback-quality/summary.pdf?sipatId=s1');
  });

  it('opens who is behind each number, of the training and the day on the screen', async () => {
    vi.mocked(api.listQualityViewers).mockResolvedValue({
      items: [{ id: 'p1', person: 'João Silva', login: 'joao.silva', unit: null, sessions: 3, stalled: 2, neverStarted: 1, stalledTimePercent: 4 }], totalCount: 1,
    });
    const user = userEvent.setup();
    renderPage();
    const cuts: [string, RegExp, object][] = [
      ['Vídeos assistidos', /^3$/, {}], ['Vídeos assistidos', /não começaram/, { trouble: 'neverStarted' }], ['Sessões com travamento', /66,7%/, { trouble: 'stalled' }],
    ];
    for (const [card, number, cut] of cuts) {
      await user.click(within(await screen.findByRole('group', { name: card })).getByRole('button', { name: number }));
      expect(await within(await screen.findByRole('dialog')).findByRole('button', { name: /^João Silva/ })).toBeVisible();
      expect(api.listQualityViewers).toHaveBeenLastCalledWith('c1', { sipatId: 's1', day: null }, { by: undefined, of: undefined, trouble: undefined, ...cut }, expect.anything());
      await user.click(screen.getByRole('button', { name: /^Fechar/ }));
    }
    const table = screen.getByRole('table');
    await user.click(within(table).getByRole('button', { name: '4' }));
    expect(await screen.findByRole('dialog', { name: 'Uso de EPI' })).toBeVisible();
    expect(api.listQualityViewers).toHaveBeenLastCalledWith('c1', { sipatId: 's1', day: null }, { by: 'video', of: 'v1', trouble: undefined }, expect.anything());
  });

  it('links each person with a problem to their progress', async () => {
    renderPage();
    expect(await screen.findByText('2 não começaram')).toBeVisible();
    expect(screen.getByRole('link', { name: 'Ver progresso' })).toHaveAttribute('href', '/platform/companies/c1/colaboradores?busca=joao.silva');
  });
});
