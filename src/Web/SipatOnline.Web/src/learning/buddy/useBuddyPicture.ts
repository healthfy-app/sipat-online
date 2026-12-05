import { useContext, useEffect, useState } from 'react';
import { BuddyBrandContext, sipatBrand } from '@/branding';
import type { BuddyShot } from './catalog';
import { drawPicture, paintedPicture } from './picture';

/**
 * The picture of a look, in the colours and with the logo of the company on the screen (see picture.ts): null while it
 * is being painted for the first time, and for a look that has none. Going from one look to another, the picture of the
 * one before stays until the new one is ready: where a character stands is never left empty in between.
 */
export function useBuddyPicture(slug: string | null | undefined, shot: BuddyShot): string | null {
  const brand = useContext(BuddyBrandContext) ?? sipatBrand;
  const [picture, setPicture] = useState(() => (slug ? paintedPicture(slug, shot, brand) : null));
  const { primary, accent, logo } = brand;
  useEffect(() => {
    if (!slug) { setPicture(null); return; }
    let current = true;
    void drawPicture(slug, shot, { primary, accent, logo }).then(address => { if (current) setPicture(address); });
    return () => { current = false; };
  }, [slug, shot, primary, accent, logo]);
  return slug ? picture : null;
}
