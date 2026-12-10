import { Menu, X } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { cn } from '../lib/cn';
import { EnterDialog } from './EnterDialog';
import { Logo } from './Logo';
import { Signature } from './Signature';
import { ThemeToggle } from './ThemeToggle';
import { button, container } from './ui';

const parts = [
  { href: '#como', label: 'Como funciona' },
  { href: '#recursos', label: 'Recursos' },
  { href: '#para-quem', label: 'Para quem é' },
  { href: '#planos', label: 'Planos' },
  { href: '#duvidas', label: 'Dúvidas' },
];

/** The home page's bar: it stays at the top, and a yellow line under it fills as the page is read. */
export function SiteHeader() {
  const [entering, setEntering] = useState(false);
  const [menu, setMenu] = useState(false);
  return (
    <header className="sticky top-0 z-40 border-b border-hairline bg-surface">
      <Signature className="h-1 w-full" />
      <div className={cn(container, 'flex h-[72px] items-center gap-3 sm:gap-6 xl:gap-10')}>
        <a href="#topo" aria-label="SIPAT Online, início da página" className="shrink-0 rounded-xl focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand">
          <Logo />
        </a>
        <nav aria-label="Partes da página" className="hidden items-center gap-7 text-[15px] font-semibold lg:flex">
          {parts.map(part => (
            <a key={part.href} href={part.href}
              className="relative py-1 text-ink-soft transition-colors duration-150 after:absolute after:inset-x-0 after:bottom-0 after:h-0.5 after:origin-left after:scale-x-0 after:rounded-full after:bg-brand after:transition-[scale] after:duration-300 after:ease-out hover:text-ink hover:after:scale-x-100 focus-visible:rounded focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand">
              {part.label}
            </a>
          ))}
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
        <nav id="menu-do-celular" aria-label="Partes da página" className="border-t border-hairline bg-surface lg:hidden motion-safe:animate-drop">
          <div className={cn(container, 'flex flex-col py-3')}>
            {parts.map(part => (
              <a key={part.href} href={part.href} onClick={() => setMenu(false)} className="rounded-xl px-2 py-3 text-lg font-bold text-ink hover:bg-canvas">{part.label}</a>
            ))}
            <div className="mt-2 flex items-center gap-2.5 sm:hidden">
              <button type="button" onClick={() => { setMenu(false); setEntering(true); }} className={button('outline', 'md', 'flex-1')}>Entrar</button>
              <ThemeToggle className="size-14 rounded-[20px]" />
            </div>
          </div>
        </nav>
      )}
      <span aria-hidden="true" className="pointer-events-none absolute inset-x-0 -bottom-px hidden h-0.5 origin-left bg-signal scroll-progress motion-safe:supports-[animation-timeline:scroll()]:block" />
      <EnterDialog open={entering} onClose={() => setEntering(false)} />
    </header>
  );
}
