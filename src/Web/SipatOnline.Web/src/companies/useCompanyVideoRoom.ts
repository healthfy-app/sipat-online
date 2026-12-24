import { useCallback, useEffect, useState } from 'react';
import { inCompany } from '@/api/http';
import { listCompanyVideos } from '@/api';

/** How much room the company has for its own videos, and how much of it is taken, as the operation reads it. */
export function useCompanyVideoRoom(companyId: string) {
  const [room, setRoom] = useState<{ usedBytes: number; quotaBytes: number } | null>(null);
  const [failed, setFailed] = useState(false);

  const load = useCallback(() => {
    inCompany(companyId, listCompanyVideos).then(
      found => { setRoom({ usedBytes: found.usedBytes, quotaBytes: found.quotaBytes }); setFailed(false); },
      () => setFailed(true),
    );
  }, [companyId]);
  useEffect(load, [load]);

  return { room, failed, reload: load };
}
