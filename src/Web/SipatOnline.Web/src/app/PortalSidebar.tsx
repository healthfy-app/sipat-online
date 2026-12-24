import { Menu } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { Link, useLocation } from 'react-router-dom';
import type { CompanyCapabilities, IdentitySession, TenantBranding } from '../api';
import { Button } from '../components/ui/button';
import { Sheet } from '../components/ui/sheet';
import PlanMedal from '../companies/PlanMedal';
import LanguageSwitch from '../i18n/LanguageSwitch';
import { SidebarAccount } from '../shell/SidebarAccount';
import TenantIdentity from '../shell/TenantIdentity';
import { appVersion } from './appVersion';
import { getLandingPage } from './companyAccess';

/** The side bar of who administrates a company or runs the operation; on a phone, a button that opens it as a menu. */
export function PortalSidebar({ tenant, session, capabilities, isPlatformOperator, isPlatformCompanyContext, administers, mine, isSigningOut, onSignOut, children: sidebarNav }: {
  tenant: TenantBranding;
  session: IdentitySession;
  capabilities: CompanyCapabilities | null;
  isPlatformOperator: boolean;
  isPlatformCompanyContext: boolean;
  administers: boolean;
  mine: boolean;
  isSigningOut: boolean;
  onSignOut: () => Promise<void>;
  /** The links, shown in the bar and in the phone's menu. */
  children: ReactNode;
}) {
  const location = useLocation();
  // the phone menu (sheet) closes whenever the page changes, including after tapping one of its links
  const [isMenuOpen, setIsMenuOpen] = useState(false);
  useEffect(() => { setIsMenuOpen(false); }, [location.pathname]);

  return <>
    <aside aria-label="Navegação principal" className="sidebar">
      <div className="sidebar-brand">
        <Link
          aria-label={`${tenant.tenantName} - início`}
          className="brand-link sidebar-brand-link"
          // inside a company's panel the logo is that company's: it leads to its overview, not out of it
          to={isPlatformCompanyContext ? '/admin/dashboard' : getLandingPage(session)}
        >
          <TenantIdentity tenant={tenant} place="menu" wideFrom={1.6} />
        </Link>
        {capabilities?.plan && (!isPlatformOperator || isPlatformCompanyContext) && <PlanMedal plan={capabilities.plan} />}
      </div>
      {/* on the phone the bar keeps only the logo and this button; the links and "Sair" open in a side panel */}
      <div className="contents max-[861px]:hidden">{sidebarNav}</div>
      <button
        aria-expanded={isMenuOpen}
        aria-label="Abrir menu"
        className="ml-auto hidden size-11 shrink-0 cursor-pointer place-items-center rounded-[0.625rem] border-0 bg-transparent p-0 text-forest transition-colors active:bg-mist-40 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary max-[861px]:inline-grid"
        onClick={() => setIsMenuOpen(true)}
        type="button"
      >
        <Menu aria-hidden="true" className="size-[1.375rem]" />
      </button>
      {/* who is in and where, with the way out beside it; then the language; then the small print */}
      <div className="sidebar-account max-[861px]:hidden!">
        <SidebarAccount name={session.displayName} onSignOut={onSignOut} profile={!isPlatformOperator} signingOut={isSigningOut}
          role={isPlatformOperator ? isPlatformCompanyContext ? 'Operação, nesta empresa' : 'Operação SIPAT Online' : administers ? 'Administrador' : mine ? 'Coordenador' : 'Portal da empresa'} />
      </div>
      <div className="sidebar-footer flex-wrap gap-y-2 [&>*]:whitespace-nowrap">
        <LanguageSwitch className="basis-full" />
        <Link className="rounded-sm text-inherit underline-offset-4 transition-colors hover:text-primary hover:underline" to="/privacidade">Aviso legal</Link>
        <Link className="ml-auto rounded-sm text-inherit underline-offset-4 transition-colors hover:text-primary hover:underline" title="Ver o que mudou em cada versão" to="/novidades">{appVersion ? `v${appVersion}` : 'Novidades'}</Link>
      </div>
    </aside>
    {isMenuOpen && (
      <Sheet className="w-[min(20rem,86vw)]" onClose={() => setIsMenuOpen(false)} title="Menu">
        <nav
          aria-label="Menu"
          className={[
            'flex min-h-full flex-col gap-0.5',
            '[&_.sidebar-label]:block! [&_.sidebar-label]:mx-2 [&_.sidebar-label]:mt-3 [&_.sidebar-label]:mb-1 [&_.sidebar-label]:text-[11px] [&_.sidebar-label]:font-semibold [&_.sidebar-label]:tracking-[0.08em] [&_.sidebar-label]:text-muted-foreground [&_.sidebar-label:first-child]:mt-0',
            '[&_.sidebar-link]:flex [&_.sidebar-link]:min-h-11 [&_.sidebar-link]:items-center [&_.sidebar-link]:rounded-lg [&_.sidebar-link]:bg-transparent [&_.sidebar-link]:px-3 [&_.sidebar-link]:text-[15px] [&_.sidebar-link]:font-medium [&_.sidebar-link]:text-muted-foreground [&_.sidebar-link]:shadow-none',
            '[&_.sidebar-link.active]:bg-accent [&_.sidebar-link.active]:font-semibold [&_.sidebar-link.active]:text-primary',
          ].join(' ')}
        >
          {sidebarNav}
          <div className="mt-auto grid gap-2.5 border-t border-border pt-4 text-sm font-bold text-foreground">
            <span>{session.displayName}</span>
            {!isPlatformOperator && <Button asChild variant="outline"><Link to="/perfil">Meu perfil</Link></Button>}
            <Button disabled={isSigningOut} onClick={onSignOut} type="button" variant="outline">
              {isSigningOut ? 'Saindo...' : 'Sair'}
            </Button>
          </div>
        </nav>
      </Sheet>
    )}
  </>;
}
