import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';

/** What the panel says while what it asked for has not come; when it failed, why, and the way to ask again. */
export function Arriving({ down, load, children }: { down: string; load: () => unknown; children: string }) {
  return down ? <ErrorNote retry={load}>{down}</ErrorNote> : <LoadingState compact>{children}</LoadingState>;
}
