import { vi } from 'vitest';
import * as api from '@/api';

/** What the server answers the SIPAT builder in its tests (the calls are mocked in each file): a draft of two days. */
export function answerBuilder() {
  vi.mocked(api.getSipatCatalog).mockResolvedValue({ courses: [], videos: [], games: [] });
  vi.mocked(api.listSipatEvents).mockResolvedValue({
    offset: 0, limit: 100, totalCount: 1,
    items: [{ id: 's1', tenantId: 't', title: 'SIPAT 2026', description: null, startsAt: '2026-11-09T00:00:00Z', endsAt: '2026-11-11T00:00:00Z', status: 'Draft', createdAt: '2026-10-01T00:00:00Z' }],
  });
  vi.mocked(api.listSipatPlans).mockResolvedValue([]);
  vi.mocked(api.getSipatPlan).mockResolvedValue([
    { id: 'd1', title: 'Abertura', date: '2026-11-09', subject: null, videoIds: ['v1'], gameIds: [] },
    { id: 'd2', title: '', date: '2026-11-10', subject: null, videoIds: [], gameIds: [] },
  ]);
  vi.mocked(api.saveSipatPlan).mockClear();
  vi.mocked(api.getCompanyRegistry).mockRejectedValue(new Error('sem cadastro'));
  vi.mocked(api.countAudience).mockRejectedValue(new Error('sem contagem'));
  vi.mocked(api.getCompanyCapabilities).mockResolvedValue({ customizeGrid: true, customBranding: true, customCertificate: true, quizzes: true, internalVideos: true, plan: 'Diamante' });
}

