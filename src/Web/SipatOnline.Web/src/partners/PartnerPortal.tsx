import { Building2, LogOut, Palette } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { Link, NavLink } from 'react-router-dom';
import type { IdentitySession, TenantBranding } from '@/api';
import { cn } from '@/lib/utils';

const tab = ({ isActive }: { isActive: boolean }) => cn(
  'flex min-h-10 items-center gap-2 rounded-full px-4 text-sm font-semibold no-underline transition-colors',
  isActive ? 'bg-primary text-primary-foreground shadow-card' : 'text-muted-foreground hover:bg-accent hover:text-foreground',
);

/**
 * The partner's own address: its logo and name on top, its two pages (the companies and its look), who is in and the
 * way out. It has no side menu: the companies are the whole page, and each opens in the company's own panel.
 */
export default function PartnerPortal({ tenant, session, onSignOut, children }: {
  tenant: TenantBranding;
  session: IdentitySession;
  onSignOut: () => Promise<void>;
  children: ReactNode;
}) {
  const [leaving, setLeaving] = useState(false);
  return (
    <div className="min-h-dvh bg-background text-foreground">
      <header className="sticky top-0 z-30 border-b border-border bg-card/90 backdrop-blur">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-6 gap-y-2 px-6 py-3 max-sm:px-4">
          <Link aria-label={`${tenant.tenantName} - início`} className="flex min-w-0 items-center gap-3 text-foreground no-underline" to="/parceiro">
            {tenant.logoReference
              ? <img alt="" className="h-10 max-w-40 object-contain" src={tenant.logoReference} />
              : <span className="grid size-10 place-items-center rounded-xl bg-primary text-sm font-bold text-primary-foreground">{tenant.tenantName.slice(0, 2).toUpperCase()}</span>}
            <span className="grid min-w-0">
              <strong className="truncate text-[0.9375rem] font-semibold">{tenant.tenantName}</strong>
              <span className="text-xs text-muted-foreground">com SIPAT Online</span>
            </span>
          </Link>
          <nav aria-label="Seções do parceiro" className="flex gap-1 max-sm:order-last max-sm:w-full">
            <NavLink className={tab} end to="/parceiro"><Building2 aria-hidden="true" className="size-4" />Empresas</NavLink>
            <NavLink className={tab} to="/parceiro/identidade"><Palette aria-hidden="true" className="size-4" />Identidade visual</NavLink>
          </nav>
          <div className="ml-auto flex items-center gap-3">
            <span className="text-right text-sm max-sm:hidden"><strong className="block font-semibold">{session.displayName}</strong><span className="text-xs text-muted-foreground">Gestor</span></span>
            <button aria-label="Sair" className="grid size-10 cursor-pointer place-items-center rounded-full border border-border bg-card text-muted-foreground transition-colors hover:text-foreground disabled:opacity-50"
              disabled={leaving} onClick={() => { setLeaving(true); void onSignOut().finally(() => setLeaving(false)); }} title="Sair" type="button">
              <LogOut aria-hidden="true" className="size-4" />
            </button>
          </div>
        </div>
      </header>
      <main className="mx-auto max-w-6xl px-6 py-8 max-sm:px-4 max-sm:py-5" id="app-content">{children}</main>
    </div>
  );
}
