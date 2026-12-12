import type { ReactNode } from 'react';
import { Link, useLocation } from 'react-router-dom';

/**
 * A link to a part of the home page (#planos). On the home page it is the browser's own anchor, which scrolls there; on
 * another page (the guide to the SIPAT) it goes home first, and App's ScrollOnPageChange brings the part into view.
 */
export function PartLink({ part, className, onClick, label, children }:
  { part: string; className?: string; onClick?: () => void; label?: string; children: ReactNode }) {
  const home = useLocation().pathname === '/';
  return home
    ? <a href={`#${part}`} aria-label={label} className={className} onClick={onClick}>{children}</a>
    : <Link to={`/#${part}`} aria-label={label} className={className} onClick={onClick}>{children}</Link>;
}
