import { useEffect, useState } from 'react';

/** Something said for a moment ("Copiado"): it goes back to `nothing` by itself, `ms` after it was said. */
export function useBriefly<Said>(nothing: Said, ms: number): [Said, (said: Said) => void] {
  const [said, setSaid] = useState(nothing);
  useEffect(() => {
    if (said === nothing) return undefined;
    const timer = window.setTimeout(() => setSaid(nothing), ms);
    return () => window.clearTimeout(timer);
  }, [said, nothing, ms]);
  return [said, setSaid];
}
