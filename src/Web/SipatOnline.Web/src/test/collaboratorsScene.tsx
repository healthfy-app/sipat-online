import { cleanup, render } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, vi } from 'vitest';
import * as api from '@/api';
import CollaboratorsPage from '@/collaborators/CollaboratorsPage';

export const people = [
  { id: 'p-1', loginIdentifier: 'maria.jose', displayName: 'Maria José Oliveira', isActive: true },
  { id: 'p-2', loginIdentifier: 'jose.maria', displayName: 'José Maria Santos', isActive: true },
  { id: 'p-3', loginIdentifier: 'ana.lima', displayName: 'Ana Lima', isActive: false },
];
export const row = (participantId: string, completed: number) => ({
  participantId, loginIdentifier: '', displayName: '', trackId: `t-${participantId}`, trackTitle: 'Dia 1', assignedAt: '2026-11-09T00:00:00Z',
  lessonCount: 2, completedLessonCount: completed, progressPercentage: completed * 50, isCompleted: completed === 2,
});

export const item = (id: string, name: string, isActive = true) => ({ id, name, isActive, peopleCount: 0 });
export const registry = () => ({ units: [item('u-1', 'Matriz')], sectors: [item('s-1', 'Produção'), item('s-2', 'Manutenção'), item('s-3', 'Antigo', false)] });
export const profile = (id: string, unitId: string | null, sectorId: string | null) =>
  ({ id, registrationNumber: null, email: null, phone: null, unitId, sectorId });

export const renderPage = (props: { canAppoint?: boolean; canDelegate?: boolean; me?: string } = {}) => render(<MemoryRouter initialEntries={['/?status=all']}><CollaboratorsPage {...props} /></MemoryRouter>);

/** The company the server answers with, before each test. */
export function prepareCollaboratorsTests() {
  beforeEach(() => {
    vi.mocked(api.listParticipantProfiles).mockResolvedValue([]);
    vi.mocked(api.getCompanyRegistry).mockResolvedValue({ units: [], sectors: [] });
    vi.mocked(api.listAllParticipants).mockResolvedValue(people);
    vi.mocked(api.listLearningParticipation).mockResolvedValue([row('p-1', 2), row('p-2', 1)]);
    vi.mocked(api.listSipatEvents).mockResolvedValue({ offset: 0, limit: 100, totalCount: 0, items: [] });
    vi.mocked(api.listSipatPlans).mockResolvedValue([]);
  });

  afterEach(() => { cleanup(); vi.resetAllMocks(); });
}
