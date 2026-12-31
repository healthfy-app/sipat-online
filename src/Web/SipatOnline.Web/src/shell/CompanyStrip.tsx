import type { ReactNode } from 'react';
import { classicButton } from '@/components/ui/button';
import { cn } from '@/lib/utils';

/** The way out, on the dark strip: small, and on a phone what the finger reaches goes past its edges. */
export const companyStripButton = cn(classicButton(), 'min-h-[28px] flex-none border-white/30 px-[12px] py-[2px] text-[13px] leading-[1.2] text-white hover:bg-white/12 max-[601px]:whitespace-nowrap',
  'relative max-[861px]:after:absolute max-[861px]:after:inset-x-0 max-[861px]:after:-inset-y-1.5');

/**
 * Over a company's panel while someone from outside it is in it: who, in which company, and the way back.
 * It stays above everything; on a phone it keeps to one line and the height the page leaves for it.
 */
export function CompanyStrip({ who, note, children }: { who: ReactNode; note: string; children: ReactNode }) {
  return (
    <aside aria-label="Modo de administração da empresa" role="status"
      className="sticky top-1 z-20 flex min-h-[2.75rem] flex-wrap items-center justify-between gap-[16px] bg-forest px-[16px] text-[13px] text-white max-[861px]:min-h-(--shell-top) max-[861px]:flex-nowrap">
      <span>
        <strong className="font-semibold before:mr-[8px] before:inline-block before:size-[8px] before:rounded-[50%] before:bg-signal before:content-['']">{who}</strong>
        <span className="text-white/70 max-[861px]:hidden"> · {note}</span>
      </span>
      {children}
    </aside>
  );
}
