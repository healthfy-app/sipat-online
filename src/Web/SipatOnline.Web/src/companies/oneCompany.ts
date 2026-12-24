import { getPlatformCompany, type PlatformCompanyOverview } from '@/api';
import { ApiError } from '@/api/apiError';
import { written } from '@/api/written';
import { registryChangedEvent } from '@/api/registry';

/**
 * The company of the pages inside it: the sidebar and the page open together and ask the server once. What is kept
 * lasts little (someone else may be changing it), and any write from this tab throws it away.
 */
const freshFor = 30_000;
const kept = new Map<string, { at: number; value: Promise<PlatformCompanyOverview | null> }>();

const forget = () => kept.clear();
window.addEventListener(written, forget);
window.addEventListener(registryChangedEvent, forget);

/** Null when there is no such company. */
export function readCompany(companyId: string): Promise<PlatformCompanyOverview | null> {
  const found = kept.get(companyId);
  if (found && Date.now() - found.at < freshFor) return found.value;
  const value = Promise.resolve(getPlatformCompany(companyId)).catch((failure: unknown) => {
    if (failure instanceof ApiError && failure.status === 404) return null;
    throw failure;
  });
  const entry = { at: Date.now(), value };
  kept.set(companyId, entry);
  // a failure is not kept: whoever asks next asks the server
  value.catch(() => { if (kept.get(companyId) === entry) kept.delete(companyId); });
  return value;
}
