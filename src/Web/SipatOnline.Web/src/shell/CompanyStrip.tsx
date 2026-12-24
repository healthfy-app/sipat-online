import type { ReactNode } from 'react';

/** The way out, on the dark strip: quiet, whatever the page's buttons look like. */
export const companyStripButton = 'button button-secondary min-h-[28px]! flex-none border-[rgb(255_255_255/30%)]! bg-transparent! px-[12px]! py-[2px]! text-[13px]! font-semibold text-white! hover:bg-[rgb(255_255_255/12%)]! max-[601px]:whitespace-nowrap';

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
        <span className="text-[rgb(255_255_255/70%)] max-[861px]:hidden"> · {note}</span>
      </span>
      {children}
    </aside>
  );
}
