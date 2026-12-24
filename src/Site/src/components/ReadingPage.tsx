import { useEffect, type ReactNode } from 'react';
import { cn } from '../lib/cn';
import { SiteFooter } from './SiteFooter';
import { SiteHeader } from './SiteHeader';
import { container, display, eyebrow, lead } from './ui';

/** A page to be read, apart from the landing page: its name in the tab, the way to skip to it, its opening and its text. */
export function ReadingPage({ title, over, opening, children }: {
  title: string;
  /** The small line over the title. */
  over: string;
  opening: ReactNode;
  children: ReactNode;
}) {
  useEffect(() => {
    const before = document.title;
    document.title = `${title} · SIPAT Online`;
    return () => { document.title = before; };
  }, [title]);
  return (
    <>
      <a href="#conteudo" className="sr-only z-50 rounded-xl bg-signal px-4 py-3 font-bold text-forest-900 focus:not-sr-only focus:fixed focus:top-3 focus:left-3">Pular para o conteúdo</a>
      <SiteHeader />
      <main id="conteudo" className={cn(container, 'py-16 lg:py-24')}>
        <div className="flex max-w-[760px] flex-col gap-5">
          <p className={eyebrow}>{over}</p>
          <h1 className={display}>{title}</h1>
          <p className={lead}>{opening}</p>
          {children}
        </div>
      </main>
      <SiteFooter />
    </>
  );
}
