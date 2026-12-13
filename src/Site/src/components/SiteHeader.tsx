import { Menu, X } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { cn } from '../lib/cn';
import { EnterDialog } from './EnterDialog';
import { Logo } from './Logo';
import { PartLink } from './PartLink';
import { ThemeToggle } from './ThemeToggle';
import { button, container } from './ui';

const parts = [
  { part: 'como', label: 'Como funciona' },
  { part: 'recursos', label: 'Recursos' },
  { part: 'para-quem', label: 'Para quem é' },
  { part: 'planos', label: 'Planos' },
  { part: 'duvidas', label: 'Dúvidas' },
];

/** The guide to the SIPAT, a page of its own (src/sipat). */
export const guideAddress = '/o-que-e-sipat';

const navLink = 'relative py-1 whitespace-nowrap text-ink-soft transition-colors duration-150 after:absolute after:inset-x-0 after:bottom-0 after:h-0.5 after:origin-left after:scale-x-0 after:rounded-full after:bg-brand after:transition-[scale] after:duration-300 after:ease-out hover:text-ink hover:after:scale-x-100 focus-visible:rounded focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand';

/**
 * The site's bar: it stays at the top, and a yellow line under it fills as the page is read. It is white on the light
 * theme and the green of the first screen on the dark one: the first screen is dark in both, so the bar is what shows
 * the choice there. Its links go to the parts of the home page from any page. The guide is not one of them: it
 * is in the phone's menu and the footer. A link never breaks in two lines: on the narrowest screen that shows the bar's
 * links they sit closer together instead.
 */
export function SiteHeader() {
  const [entering, setEntering] = useState(false);
  const [menu, setMenu] = useState(false);
  return (
    <>
    <header className="sticky top-0 z-40 border-b border-hairline bg-surface/90 backdrop-blur-lg dark:border-white/10 dark:bg-forest-900">
      <div className={cn(container, 'flex h-[72px] items-center gap-3 sm:gap-6 xl:gap-10')}>
        <PartLink part="topo" label="SIPAT Online, início da página" className="shrink-0 rounded-xl focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand">
          <Logo />
        </PartLink>
        <nav aria-label="Partes do site" className="hidden items-center gap-4 text-[15px] font-semibold lg:flex min-[1100px]:gap-7">
          {parts.map(item => <PartLink key={item.part} part={item.part} className={navLink}>{item.label}</PartLink>)}
        </nav>
        <div className="ml-auto flex items-center gap-2 sm:gap-2.5">
          <ThemeToggle className="max-sm:hidden" />
          <button type="button" onClick={() => setEntering(true)} className={button('outline', 'sm', 'max-sm:hidden')}>Entrar</button>
          <Link to="/contratar" className={button('signal', 'sm')}>Contratar</Link>
          <button type="button" onClick={() => setMenu(open => !open)} aria-expanded={menu} aria-controls="menu-do-celular" aria-label={menu ? 'Fechar o menu' : 'Abrir o menu'}
            className="grid size-11 place-items-center rounded-2xl border-[1.5px] border-line-strong text-ink transition-[scale,background-color] duration-150 hover:bg-canvas active:scale-[0.95] focus-visible:outline-2 focus-visible:outline-brand lg:hidden">
            {menu ? <X aria-hidden="true" className="size-5" /> : <Menu aria-hidden="true" className="size-5" />}
          </button>
        </div>
      </div>
      {menu && (
        <nav id="menu-do-celular" aria-label="Partes do site" className="border-t border-hairline bg-surface lg:hidden motion-safe:animate-drop">
          <div className={cn(container, 'flex flex-col py-3')}>
            {parts.map(item => (
              <PartLink key={item.part} part={item.part} onClick={() => setMenu(false)} className="rounded-xl px-2 py-3 text-lg font-bold text-ink hover:bg-canvas">{item.label}</PartLink>
            ))}
            <Link to={guideAddress} onClick={() => setMenu(false)} className="rounded-xl px-2 py-3 text-lg font-bold text-ink hover:bg-canvas">O que é SIPAT</Link>
            <div className="mt-2 flex items-center gap-2.5 sm:hidden">
              <button type="button" onClick={() => { setMenu(false); setEntering(true); }} className={button('outline', 'md', 'flex-1')}>Entrar</button>
              <ThemeToggle className="size-14 rounded-[20px] border-[1.5px] border-line-strong" />
            </div>
          </div>
        </nav>
      )}
      <span aria-hidden="true" className="pointer-events-none absolute inset-x-0 -bottom-px hidden h-0.5 origin-left bg-signal scroll-progress motion-safe:supports-[animation-timeline:scroll()]:block" />
    </header>
    <EnterDialog open={entering} onClose={() => setEntering(false)} />
    </>
  );
}
