import type { CompanyRenewals } from '@/api';
import LifecycleChanges from './LifecycleChanges';
import LifecycleRenewals from './LifecycleRenewals';

/**
 * Under the lifecycle, side by side: each time the company was opened again (by the site or by the operation, and until
 * when) and the latest changes of its last day. One under the other on a narrow screen, and on a wide one, where they
 * stand in a column beside the path.
 */
export default function LifecycleHistory({ history, failure, renewals }: { history: CompanyRenewals | null; failure: string; renewals: number }) {
  return <div className="grid grid-cols-2 items-start gap-5 max-[900px]:grid-cols-1 min-[1280px]:grid-cols-1">
    {failure && <p className="col-span-full m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{failure}</p>}
    <LifecycleRenewals failed={!!failure} history={history} renewals={renewals} />
    <LifecycleChanges failed={!!failure} history={history} />
  </div>;
}
