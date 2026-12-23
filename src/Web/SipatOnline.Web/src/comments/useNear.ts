import { useEffect, useState, type RefObject } from 'react';

/** True from the moment the element is about to come into sight (at once, where the browser cannot tell). */
export function useNear(target: RefObject<HTMLElement | null>): boolean {
  const [near, setNear] = useState(() => typeof IntersectionObserver === 'undefined');
  useEffect(() => {
    if (near || !target.current) return undefined;
    const observer = new IntersectionObserver(entries => { if (entries.some(entry => entry.isIntersecting)) setNear(true); }, { rootMargin: '300px 0px' });
    observer.observe(target.current);
    return () => observer.disconnect();
  }, [near, target]);
  return near;
}
