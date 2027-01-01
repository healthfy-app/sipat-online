import { useState } from 'react';
import type { DrillStep } from './drillSteps';
import type { Drill } from './useDrill';

/**
 * The same way (see useDrill) from a number of a window, or of what is only being chosen. Neither of them is in the
 * address, so what they open is not there either: it is held here, and it goes when they go.
 */
export function useHeldDrill(): Drill {
  const [steps, setSteps] = useState<readonly DrillStep[]>([]);
  return {
    steps,
    open: step => setSteps(now => [...now, step]),
    back: () => setSteps(now => now.slice(0, -1)),
    close: () => setSteps([]),
  };
}
