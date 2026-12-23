import type { ReactNode } from 'react';

export function HeaderButton({ label, onClick, children }: { label: string; onClick: () => void; children: ReactNode }) {
  return (
    <button aria-label={label} className="grid size-10 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-white transition-colors hover:bg-white/15 focus-visible:outline-2 focus-visible:outline-white [&_svg]:size-5"
      onClick={onClick} type="button">{children}</button>
  );
}
