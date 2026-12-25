import { Menu } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { appVersion } from '@/app/appVersion';
import { Button } from '@/components/ui/button';
import { Sheet } from '@/components/ui/sheet';
import LanguageSwitch from '@/i18n/LanguageSwitch';
import { cn } from '@/lib/utils';
import { SeasonLights } from '@/season/SeasonLights';
import { YearBoard } from '@/season/YearBoard';
import type { TenantBranding } from '@/api';
import { MenuPlace } from './menuPlace';
import { SidebarAccount } from './SidebarAccount';
import TenantIdentity from './TenantIdentity';

const aside = cn(
  'sticky top-[calc(var(--shell-top)+0.25rem)] flex h-[calc(100vh-var(--shell-top)-0.25rem)] w-[264px] flex-col gap-[2px] overflow-y-auto',
  'border-r border-edge bg-white px-3 py-4 [scrollbar-color:var(--color-edge-strong)_transparent] [scrollbar-width:thin]',
  'min-[861px]:max-[901px]:items-stretch min-[861px]:max-[901px]:border-b min-[861px]:max-[901px]:border-b-desk-line',
  // on a phone it is a bar at the top, with the logo and the button of the menu
  'max-[861px]:z-10 max-[861px]:h-auto max-[861px]:min-h-[3.25rem] max-[861px]:w-full max-[861px]:flex-row max-[861px]:flex-wrap max-[861px]:items-center max-[861px]:gap-1',
  'max-[861px]:overflow-x-auto max-[861px]:overflow-y-hidden max-[861px]:border-r-0 max-[861px]:border-b max-[861px]:px-3 max-[861px]:py-2',
);
const quiet = 'rounded-sm text-inherit underline-offset-4 transition-colors hover:text-primary hover:underline';

/**
 * The side bar of every portal that manages (operation, company and partner): the brand on top, the pages in the middle,
 * who is in and the way out at the bottom. On a phone, a button that opens all of it as a panel.
 */
export function SideFrame({ tenant, home, medal, links, name, role, profile, signingOut, onSignOut, closeOnLink = false, hidden = false }: {
  tenant: TenantBranding;
  /** Where the logo leads. */
  home: string;
  /** The plan medal, beside the logo and outside its link, so hovering it never navigates. */
  medal?: ReactNode;
  /** The pages, shown in the bar and in the phone's panel. */
  links: ReactNode;
  name: string;
  role: string;
  /** Has a profile page. */
  profile: boolean;
  signingOut: boolean;
  onSignOut: () => void;
  /** The panel also closes on the link of the page already open. */
  closeOnLink?: boolean;
  /** The course editor takes the whole screen: nothing behind it is reached by the keyboard. */
  hidden?: boolean;
}) {
  const { pathname } = useLocation();
  // the panel closes whenever the page changes, including after tapping one of its links
  const [open, setOpen] = useState(false);
  useEffect(() => { setOpen(false); }, [pathname]);

  return <>
    <aside aria-label="Navegação principal" className={cn(aside, hidden && 'hidden')}>
      {/* a wide logo and its medal center together as one group on a phone; from the desktop up they start at the left */}
      <div className="relative mb-3 flex min-w-0 items-center gap-2 border-b border-edge px-2 pt-1 pb-[0.9rem] min-[861px]:justify-start max-[861px]:mr-2 max-[861px]:mb-0 max-[861px]:flex-none max-[861px]:border-0 max-[861px]:p-0 max-[861px]:has-data-wide-logo:justify-center">
        <Link aria-label={`${tenant.tenantName} - início`} className="inline-flex min-w-0 flex-auto max-[861px]:has-data-wide-logo:flex-[0_1_auto] min-[861px]:flex-[1_1_0]" to={home}>
          <TenantIdentity tenant={tenant} place="menu" wideFrom={1.6} />
        </Link>
        {medal}
        {tenant.tenantKey === 'platform' && <><SeasonLights place="menu" /><YearBoard place="menu" /></>}
      </div>
      {/* on the phone the bar keeps only the logo and this button; the links and "Sair" open in a side panel */}
      <div className="contents max-[861px]:hidden">{links}</div>
      <button
        aria-expanded={open}
        aria-label="Abrir menu"
        className="ml-auto hidden size-11 shrink-0 cursor-pointer place-items-center rounded-[0.625rem] border-0 bg-transparent p-0 text-forest transition-colors active:bg-mist-40 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary max-[861px]:inline-grid"
        onClick={() => setOpen(true)}
        type="button"
      >
        <Menu aria-hidden="true" className="size-[1.375rem]" />
      </button>
      {/* who is in and where, with the way out beside it; then the language; then the small print */}
      <div className="mt-auto grid gap-[0.6rem] border-t border-edge px-2 pt-[0.9rem] pb-1 max-[861px]:hidden">
        <SidebarAccount name={name} onSignOut={onSignOut} profile={profile} role={role} signingOut={signingOut} />
      </div>
      <div className="flex flex-wrap items-center gap-x-[0.5625rem] gap-y-2 px-2 pt-[0.4rem] text-[0.72rem] text-muted-foreground max-[861px]:hidden [&>*]:whitespace-nowrap">
        <LanguageSwitch className="basis-full" />
        <Link className={quiet} to="/privacidade">Aviso legal</Link>
        <Link className={cn(quiet, 'ml-auto')} title="Ver o que mudou em cada versão" to="/novidades">{appVersion ? `v${appVersion}` : 'Novidades'}</Link>
      </div>
    </aside>
    {open && (
      <Sheet className="w-[min(20rem,86vw)]" onClose={() => setOpen(false)} title="Menu">
        <nav aria-label="Menu" className="flex min-h-full flex-col gap-0.5"
          onClick={closeOnLink ? event => { if ((event.target as HTMLElement).closest('a')) setOpen(false); } : undefined}>
          <MenuPlace.Provider value="sheet">{links}</MenuPlace.Provider>
          <div className="mt-auto grid gap-2.5 border-t border-border pt-4 text-sm font-bold text-foreground">
            <span data-no-translate="name">{name}</span>
            {profile && <Button asChild variant="outline"><Link to="/perfil">Meu perfil</Link></Button>}
            <Button disabled={signingOut} onClick={onSignOut} type="button" variant="outline">
              {signingOut ? 'Saindo...' : 'Sair'}
            </Button>
          </div>
        </nav>
      </Sheet>
    )}
  </>;
}
