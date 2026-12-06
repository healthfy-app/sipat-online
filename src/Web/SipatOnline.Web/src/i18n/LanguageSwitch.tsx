import { Languages } from 'lucide-react';
import { cn } from '@/lib/utils';
import { chooseSiteLanguage, siteLanguage, type SiteLanguage } from './language';

const options: { language: SiteLanguage; short: string; name: string }[] = [
  { language: 'pt-BR', short: 'PT', name: 'Português' },
  { language: 'es', short: 'ES', name: 'Español' },
];

/**
 * The language of the site: a quiet pill with the two languages, the current one filled in. Each is named in its own
 * language, so it reads the same whatever the page is in (and is never translated itself).
 */
export default function LanguageSwitch({ className }: { className?: string }) {
  const current = siteLanguage();
  return <div aria-label="Idioma · Idioma del sitio" className={cn('inline-flex w-fit items-center gap-1 rounded-full border border-border/70 bg-card/60 p-0.5 pl-2 text-muted-foreground', className)} data-no-translate role="group">
    <Languages aria-hidden="true" className="size-3.5 shrink-0" />
    {options.map(option => <button aria-label={option.name} aria-pressed={option.language === current} className={cn(
      'rounded-full px-2 py-0.5 text-[0.6875rem] font-bold tracking-wide transition-colors duration-150 focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-ring',
      option.language === current ? 'bg-primary text-primary-foreground' : 'hover:bg-accent hover:text-primary')}
      key={option.language} lang={option.language} onClick={() => chooseSiteLanguage(option.language)} title={option.name} type="button">
      {option.short}
    </button>)}
  </div>;
}
