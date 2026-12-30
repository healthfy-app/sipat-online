import { Languages } from 'lucide-react';
import { cn } from '@/lib/utils';
import { chooseSiteLanguage, siteLanguage, type SiteLanguage } from './language';

const options: { language: SiteLanguage; name: string; short: string }[] = [
  { language: 'pt-BR', name: 'Português', short: 'PT' },
  { language: 'es', name: 'Español', short: 'ES' },
];

/**
 * The language of the site: one quiet line of text, the two languages by name with the current one in the ink of the
 * page. Each is named in its own language, so it reads the same whatever the page is in (and is never translated).
 * With `shortOnPhone` a phone reads "PT · ES", which fits beside the logo instead of taking a line of its own.
 * Nothing here is a box: the sizes are fixed on the buttons themselves, so no screen's button style can swell them.
 */
export default function LanguageSwitch({ className, shortOnPhone = false }: { className?: string; shortOnPhone?: boolean }) {
  const current = siteLanguage();
  return <div aria-label="Idioma · Idioma del sitio" className={cn('inline-flex w-fit items-center gap-1.5 text-xs leading-none text-muted-foreground', className)} data-no-translate role="group">
    <Languages aria-hidden="true" className="size-3.5 shrink-0 opacity-70" />
    {options.map((option, index) => <span className="inline-flex items-center gap-1.5" key={option.language}>
      {index > 0 && <span aria-hidden="true" className="opacity-40">·</span>}
      <button aria-label={option.name} aria-pressed={option.language === current} className={cn(
        'm-0! h-auto! min-h-0! w-auto! min-w-0! cursor-pointer rounded-sm border-0! bg-transparent! p-0! text-xs! leading-none shadow-none! underline-offset-4 transition-colors duration-150',
        'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
        // the letters are small, the place for the finger is not
        shortOnPhone && 'relative max-[861px]:after:absolute max-[861px]:after:-inset-x-1.5 max-[861px]:after:-inset-y-3.5',
        option.language === current ? 'font-bold text-foreground!' : 'font-medium text-muted-foreground! hover:text-primary! hover:underline')}
        lang={option.language} onClick={() => chooseSiteLanguage(option.language)} type="button">
        <span className={cn(shortOnPhone && 'max-[861px]:hidden')}>{option.name}</span>
        {shortOnPhone && <span className="hidden max-[861px]:inline">{option.short}</span>}
      </button>
    </span>)}
  </div>;
}
