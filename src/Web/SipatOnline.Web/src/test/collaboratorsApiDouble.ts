import { vi } from 'vitest';

/** What stands for `@/api` in these tests. */
export const collaboratorsApi = async (importOriginal: <T>() => Promise<T>) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  listAllParticipants: vi.fn(), listLearningParticipation: vi.fn(), changeUserStatus: vi.fn(), renameUser: vi.fn(),
  changeEmployeeLogin: vi.fn(), resetEmployeePassword: vi.fn(),
  listSipatEvents: vi.fn(), listSipatPlans: vi.fn(),
  listParticipantProfiles: vi.fn(), getCompanyRegistry: vi.fn(), saveParticipantProfile: vi.fn(), changePlacement: vi.fn(), importParticipants: vi.fn(),
  getCompanyTeam: vi.fn(), setCoordination: vi.fn(), delegateCoordination: vi.fn(),
});
