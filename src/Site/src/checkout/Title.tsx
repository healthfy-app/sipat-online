import type { ReactNode, RefObject } from 'react';
import { partTitle, stepTitle } from '../components/ui';

/**
 * The heading of a part of the order's page. The first part has the heading of the page, which takes the focus when the
 * order moves on (`heading`); what comes under it is one level below, and takes the focus when the buyer changes that part.
 */
export function Title({ heading, children }: { heading?: RefObject<HTMLHeadingElement | null>; children: ReactNode }) {
  return heading ? <h1 ref={heading} tabIndex={-1} className={stepTitle}>{children}</h1> : <h2 tabIndex={-1} className={partTitle}>{children}</h2>;
}
