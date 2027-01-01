import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import CertificatesRepositoryPage from './CertificatesRepositoryPage';

vi.mock('@/api', async importOriginal => ({
  ...(await importOriginal<typeof import('@/api')>()),
  listCertificatePeople: vi.fn(), getLearningParticipantReport: vi.fn(), getParticipantOutcomes: vi.fn(),
}));
afterEach(() => { cleanup(); vi.resetAllMocks(); });

describe('the certificates of the company', () => {
  it('goes from who has a certificate to how they are in the training', async () => {
    vi.mocked(api.listCertificatePeople).mockResolvedValue({
      total: 1, certificates: 2, more: false, trainings: [],
      people: [{
        participantId: 'ana', participantName: 'Ana Souza', login: 'ana.souza', registrationNumber: '42', unitName: 'Matriz', sectorName: null, isActive: true, count: 2,
        latest: { id: 'c-1', sipatEventId: 's-1', eventTitle: 'SIPAT 2026', issuedAt: '2026-12-08T15:00:00Z', isDemonstration: false },
      }],
    });
    vi.mocked(api.getLearningParticipantReport).mockResolvedValue({ participantId: 'ana', displayName: 'Ana Souza', loginIdentifier: 'ana.souza', tracks: [] });
    vi.mocked(api.getParticipantOutcomes).mockResolvedValue({ games: [], certificates: [] } as never);
    const user = userEvent.setup();
    render(<MemoryRouter><CertificatesRepositoryPage /></MemoryRouter>);

    await user.click(await screen.findByRole('button', { name: /Ana Souza/ }));
    expect(within(await screen.findByRole('dialog', { name: 'Ana Souza' })).getByText('Login ana.souza')).toBeInTheDocument();
    expect(api.getLearningParticipantReport).toHaveBeenCalledWith('ana', undefined);
  });
});
