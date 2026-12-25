import { useMemo } from 'react';
import { cn } from '@/lib/utils';
import { qrSvg } from './poster';

/** The QR code of an address, as a picture of the page. */
export default function Code({ address, className, label }: { address: string; className?: string; label?: string }) {
  const svg = useMemo(() => qrSvg(address), [address]);
  return <span aria-hidden={label ? undefined : true} aria-label={label} className={cn('block aspect-square overflow-hidden bg-white [&_svg]:block [&_svg]:size-full', className)}
    dangerouslySetInnerHTML={{ __html: svg }} role={label ? 'img' : undefined} />;
}
