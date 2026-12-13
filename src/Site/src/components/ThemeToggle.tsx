import { Moon, Sun } from 'lucide-react';
import { useState } from 'react';
import { cn } from '../lib/cn';

type Theme = 'light' | 'dark';

const current = (): Theme => (document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light');

/**
 * Light or dark, chosen here and kept for the next visit. The page opens light; index.html applies a saved choice
 * before the first paint, so the page never flashes the wrong colours. It has no box of its own, so it does not weigh as
 * much as the buttons beside it; where it stands alone a caller gives it a border.
 */
export function ThemeToggle({ className }: { className?: string }) {
  const [theme, setTheme] = useState<Theme>(current);
  const dark = theme === 'dark';

  const toggle = () => {
    const next: Theme = dark ? 'light' : 'dark';
    document.documentElement.dataset.theme = next;
    try { localStorage.setItem('theme', next); } catch { /* private window: the choice lasts this visit */ }
    setTheme(next);
  };

  return (
    <button type="button" onClick={toggle} aria-pressed={dark} aria-label="Modo escuro" title={dark ? 'Usar o modo claro' : 'Usar o modo escuro'}
      className={cn('grid size-11 shrink-0 place-items-center rounded-2xl text-ink-soft transition-[scale,background-color] duration-150 hover:bg-canvas hover:text-ink active:scale-[0.95] focus-visible:outline-2 focus-visible:outline-brand', className)}>
      {dark ? <Sun aria-hidden="true" className="size-5" /> : <Moon aria-hidden="true" className="size-5" />}
    </button>
  );
}
