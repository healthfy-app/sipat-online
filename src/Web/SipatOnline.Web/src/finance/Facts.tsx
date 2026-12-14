import type { ReactNode } from 'react';

/** What is known of an account: each name beside its value and, on a phone, right above it, with the pairs apart. */
export function Facts({ children }: { children: ReactNode }) {
  return <dl className="m-0 grid gap-x-6 gap-y-2 text-sm max-sm:gap-y-0.5 max-sm:[&>dt:not(:first-child)]:mt-2.5 sm:grid-cols-[max-content_1fr]">{children}</dl>;
}
