import type { AnchorHTMLAttributes, ButtonHTMLAttributes, ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { cn } from '@/lib/utils';

export type LearnerButtonVariant = 'primary' | 'secondary' | 'outline' | 'quiet';

// the focus ring and, on a button, the type come from the participant's base rules
const base = 'inline-flex min-h-[44px] cursor-pointer items-center justify-center gap-2 rounded-[10px] border border-solid px-4 py-2 transition-[background-color,border-color,transform] [transition-duration:120ms] [transition-timing-function:ease] '
  + 'motion-safe:transition-[background-color,border-color,color,box-shadow,transform] motion-safe:[transition-duration:140ms] motion-safe:[transition-timing-function:ease,ease,ease,ease,cubic-bezier(0.16,1,0.3,1)] '
  + 'not-disabled:active:[transform:translateY(1px)] motion-safe:pointer-fine:not-disabled:hover:[transform:translateY(-1px)] motion-safe:pointer-fine:not-disabled:active:[transform:translateY(1px)] '
  + 'disabled:cursor-not-allowed disabled:border-edge-strong disabled:bg-paper disabled:text-ink-soft '
  + "aria-busy:before:size-[0.9rem] aria-busy:before:shrink-0 aria-busy:before:rounded-full aria-busy:before:border-2 aria-busy:before:border-solid aria-busy:before:border-current aria-busy:before:border-r-transparent aria-busy:before:content-[''] motion-safe:aria-busy:before:animate-learner-busy";
const variants: Record<LearnerButtonVariant, string> = {
  primary: 'border-forest bg-forest text-white not-disabled:hover:border-forest-deep not-disabled:hover:bg-forest-deep not-disabled:hover:[filter:brightness(1.12)]',
  secondary: 'border-edge-strong bg-white text-forest not-disabled:hover:bg-paper',
  outline: 'border-2 border-edge-strong bg-white text-forest not-disabled:hover:bg-forest not-disabled:hover:text-white',
  quiet: 'border-transparent bg-transparent text-ink-soft not-disabled:hover:border-edge not-disabled:hover:bg-paper',
};
// a link does not inherit the type of the page, as a button does
const asLink = 'text-[1rem] font-semibold';

/** A button of the participant's area. */
export default function LearnerButton({ variant = 'secondary', className, ...button }: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: LearnerButtonVariant }) {
  return <button className={cn(base, variants[variant], className)} type="button" {...button} />;
}

/** The same look on a way to another page: of the app (`to`) or a file of the server (`href`). */
export function LearnerLink({ variant = 'secondary', className, to, children, ...anchor }: AnchorHTMLAttributes<HTMLAnchorElement> & {
  variant?: LearnerButtonVariant; to?: string; children: ReactNode;
}) {
  const classes = cn(base, asLink, variants[variant], className);
  return to === undefined
    ? <a className={classes} {...anchor}>{children}</a>
    : <Link className={classes} to={to} {...anchor}>{children}</Link>;
}
