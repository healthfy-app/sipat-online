import { useEffect, useState } from 'react';

/** Width over height of the cover (1 = square); null while unknown or when the image cannot be read. */
export function useImageRatio(source: string | null): number | null {
  const [ratio, setRatio] = useState<number | null>(null);
  useEffect(() => {
    setRatio(null);
    if (!source) return;
    let current = true;
    const image = new Image();
    image.onload = () => { if (current && image.naturalHeight > 0) setRatio(image.naturalWidth / image.naturalHeight); };
    image.src = source;
    return () => { current = false; };
  }, [source]);
  return ratio;
}
