import type { ReactNode } from 'react';

/** The white card a board plays on, over the green stage: the boards drawn for a light ground sit here. */
export function GameSurface({ children }: { children: ReactNode }) {
  return <div className="mx-3 mb-3 overflow-hidden rounded-2xl bg-white text-foreground shadow-[0_24px_48px_-28px_rgb(0_0_0/85%)] @lg:mx-5 @lg:mb-5">{children}</div>;
}
