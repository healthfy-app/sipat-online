import { vi } from 'vitest';

/** What stands for `@/api` in these tests. */
export const signupDeskApi = async (importOriginal: <T>() => Promise<T>) => ({
  ...(await importOriginal<typeof import('@/api')>()),
  getSignupDesk: vi.fn(), getSignupWaiting: vi.fn(), listSignupRequests: vi.fn(), listCleanSignups: vi.fn(), approveSignups: vi.fn(), refuseSignups: vi.fn(), signupsNotMine: vi.fn(), getCompanyRegistry: vi.fn(),
  changeSignupDoor: vi.fn(), createSignupLink: vi.fn(), changeSignupLink: vi.fn(), changeSignupKey: vi.fn(), trustSignupLink: vi.fn(), listSignupRoster: vi.fn(), addSignupRoster: vi.fn(),
  listRegistryPeople: vi.fn(), listSignupLinkPeople: vi.fn(), getLearningParticipantReport: vi.fn(), getParticipantOutcomes: vi.fn(),
});
