import { cn } from '@/lib/utils';

/** The participant's dark green stage: the light comes from the top right, as on the day's player. */
export const stage = 'relative isolate overflow-hidden bg-forest-deep bg-[radial-gradient(90%_140%_at_92%_-10%,#226050_0%,#12332c_46%,#0b241f_100%)] text-white';

/** The fine rings behind what stands on the stage: the same of a cover without a picture and of the trophy. */
export function StageRings({ className }: { className?: string }) {
  return <svg aria-hidden="true" className={cn('pointer-events-none absolute -top-56 -right-40 -z-10 size-[44rem]', className)} fill="none" stroke="#7fe0a6" viewBox="0 0 400 400">
    {[48, 78, 108, 138, 168, 198].map((radius, index) => <circle cx="200" cy="200" key={radius} r={radius} strokeOpacity={0.16 - index * 0.022} strokeWidth="0.8" />)}
  </svg>;
}
