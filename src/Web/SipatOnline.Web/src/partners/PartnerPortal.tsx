import { Menu } from 'lucide-react';
import { Fragment, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import type { IdentitySession, TenantBranding } from '@/api';
import { Button } from '@/components/ui/button';
import { Sheet } from '@/components/ui/sheet';
import { CompanyDoorContext } from '@/companies/companyDoor';
import LanguageSwitch from '@/i18n/LanguageSwitch';
import { SideGroup, SideLink } from '@/shell/SideLink';
import { SidebarAccount } from '@/shell/SidebarAccount';
import TenantIdentity from '@/shell/TenantIdentity';
import { partnerDoor } from './partnerMode';
import { partnerSections } from './partnerSections';

const appVersion = ((import.meta.env.VITE_APP_VERSION as string | undefined) ?? '').trim();

/** The partner's side menu: its sections, by group, under the portal's start. */
export function PartnerNav({ base = '/parceiro', seeing = false }: { base?: string; seeing?: boolean }) {
  return <>{partnerSections.filter(section => !seeing || !section.manages).map((section, index, shown) => <Fragment key={section.path}>
    {shown[index - 1]?.group !== section.group && <SideGroup>{section.group}</SideGroup>}
    <SideLink end={section.path === ''} icon={section.icon} to={`${base}${section.path}`}>{section.label}</SideLink>
  </Fragment>)}</>;
}

/**
 * The partner's own address, in the frame of every portal of the platform: its logo on top of the side menu, its
 * pages (its companies, what happens in them, its look), who is in with the way out, and the page beside it. A company
 * opened from any of its pages opens with the company's own menu (see CompanyDoor).
 */
export default function PartnerPortal({ tenant, session, onSignOut, children }: {
  tenant: TenantBranding;
  session: IdentitySession;
  onSignOut: () => Promise<void>;
  children: ReactNode;
}) {
  const [leaving, setLeaving] = useState(false);
  const [menu, setMenu] = useState(false);
  const signOut = () => { setLeaving(true); void onSignOut().finally(() => setLeaving(false)); };
  return (
    <CompanyDoorContext.Provider value={partnerDoor}>
      <div className="portal-layout">
        <div className="portal-body">
          <aside aria-label="Navegação principal" className="sidebar">
            <div className="sidebar-brand">
              <Link aria-label={`${tenant.tenantName} - início`} className="brand-link sidebar-brand-link" to="/parceiro">
                <TenantIdentity compact tenant={tenant} wideFrom={1.6} />
              </Link>
            </div>
            <div className="contents max-[861px]:hidden"><PartnerNav /></div>
            <button aria-expanded={menu} aria-label="Abrir menu"
              className="ml-auto hidden size-11 shrink-0 cursor-pointer place-items-center rounded-[0.625rem] border-0 bg-transparent p-0 text-[#12332c] transition-colors active:bg-[#eef3f1] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary max-[861px]:inline-grid"
              onClick={() => setMenu(true)} type="button">
              <Menu aria-hidden="true" className="size-[1.375rem]" />
            </button>
            <div className="sidebar-account max-[861px]:hidden!">
              <SidebarAccount name={session.displayName} onSignOut={signOut} profile={false} role="Gestor · com SIPAT Online" signingOut={leaving} />
            </div>
            <div className="sidebar-footer flex-wrap gap-y-2 [&>*]:whitespace-nowrap">
              <LanguageSwitch className="basis-full" />
              <Link className="rounded-sm text-inherit underline-offset-4 transition-colors hover:text-primary hover:underline" to="/privacidade">Aviso legal</Link>
              <Link className="ml-auto rounded-sm text-inherit underline-offset-4 transition-colors hover:text-primary hover:underline" title="Ver o que mudou em cada versão" to="/novidades">{appVersion ? `v${appVersion}` : 'Novidades'}</Link>
            </div>
          </aside>
          {menu && (
            <Sheet className="w-[min(20rem,86vw)]" onClose={() => setMenu(false)} title="Menu">
              <nav aria-label="Menu" className={[
                'flex min-h-full flex-col gap-0.5',
                '[&_.sidebar-label]:block! [&_.sidebar-label]:mx-2 [&_.sidebar-label]:mt-3 [&_.sidebar-label]:mb-1 [&_.sidebar-label]:text-[11px] [&_.sidebar-label]:font-semibold [&_.sidebar-label]:tracking-[0.08em] [&_.sidebar-label]:text-muted-foreground [&_.sidebar-label:first-child]:mt-0',
                '[&_.sidebar-link]:flex [&_.sidebar-link]:min-h-11 [&_.sidebar-link]:items-center [&_.sidebar-link]:rounded-lg [&_.sidebar-link]:bg-transparent [&_.sidebar-link]:px-3 [&_.sidebar-link]:text-[15px] [&_.sidebar-link]:font-medium [&_.sidebar-link]:text-muted-foreground [&_.sidebar-link]:shadow-none',
                '[&_.sidebar-link.active]:bg-accent [&_.sidebar-link.active]:font-semibold [&_.sidebar-link.active]:text-primary',
              ].join(' ')} onClick={event => { if ((event.target as HTMLElement).closest('a')) setMenu(false); }}>
                <PartnerNav />
                <div className="mt-auto grid gap-2.5 border-t border-border pt-4 text-sm font-bold text-foreground">
                  <span>{session.displayName}</span>
                  <Button disabled={leaving} onClick={signOut} type="button" variant="outline">{leaving ? 'Saindo...' : 'Sair'}</Button>
                </div>
              </nav>
            </Sheet>
          )}
          <section className="portal-content" id="app-content" tabIndex={-1}>{children}</section>
        </div>
      </div>
    </CompanyDoorContext.Provider>
  );
}
