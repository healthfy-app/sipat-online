import { useMemo } from 'react';
import { encode } from 'uqr';

/** The QR Code of a Pix, always dark on white: bank apps read it badly the other way round. */
export function PixCode({ code }: { code: string }) {
  const { size, path } = useMemo(() => {
    const { data, size } = encode(code, { ecc: 'M', border: 2 });
    return { size, path: data.map((row, y) => row.map((dark, x) => (dark ? `M${x} ${y}h1v1h-1z` : '')).join('')).join('') };
  }, [code]);
  return (
    <svg viewBox={`0 0 ${size} ${size}`} role="img" aria-label="QR Code do Pix" shapeRendering="crispEdges" className="ph-no-capture size-[220px] rounded-lg">
      <rect width={size} height={size} fill="white" />
      <path d={path} fill="black" />
    </svg>
  );
}
