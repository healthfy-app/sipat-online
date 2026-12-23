import type { SipatEvent } from '@/api';
import { ApiError } from '@/api/apiError';
import { requestJson } from '@/api/http';

/** The training of the address, however many the company has; null when there is none, or it is not theirs to see. */
export async function findSipatEvent(id: string): Promise<SipatEvent | null> {
  try {
    return await requestJson<SipatEvent>(`/api/admin/sipats/${encodeURIComponent(id)}`);
  } catch (failure) {
    if (failure instanceof ApiError && failure.status === 404) return null;
    throw failure;
  }
}
