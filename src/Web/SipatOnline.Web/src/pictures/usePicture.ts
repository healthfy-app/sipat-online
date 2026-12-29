import { useEffect, useState } from 'react';

/** A picture, read before it is shown: its width over its height (1 = square; null while it is not here) and whether it did not come. */
export function usePicture(source: string | null) {
  const [ratio, setRatio] = useState<number | null>(null);
  const [isLost, setIsLost] = useState(false);
  const [tries, setTries] = useState(0);
  useEffect(() => {
    setRatio(null); setIsLost(false);
    if (!source) return;
    let current = true;
    const image = new Image();
    image.onload = () => { if (current && image.naturalHeight > 0) setRatio(image.naturalWidth / image.naturalHeight); };
    image.onerror = () => { if (current) setIsLost(true); };
    image.src = source;
    return () => { current = false; };
  }, [source, tries]);
  return { ratio, isLost, retry: () => setTries(tries + 1) };
}
