import { lazy, Suspense, useEffect, useState, type ComponentType } from 'react';
import { portalKey, type IdentitySession, type TenantBranding } from '../api';
import { reloadForNewVersion } from '../lib/newVersion';
import { whenIdle } from '../lib/whenIdle';
import { getLandingPage, learnsOnly } from './companyAccess';
import { PortalLoading } from './PortalLoading';

/** What a portal receives, whichever it is. `onTenant`: the company's look was saved. */
export interface PortalProps {
  tenant: TenantBranding;
  session: IdentitySession;
  onRefreshSession: () => void;
  onSignOut: () => Promise<void>;
  onTenant: (tenant: TenantBranding) => void;
}

/**
 * The two portals, each a file of its own: who only takes trainings, on a phone, never downloads the menus, the plans and
 * the pages of who administrates; and the sign-in page downloads neither before it shows.
 */
export type PortalKind = 'learner' | 'management';
export const portalOf = (session: IdentitySession): PortalKind => (learnsOnly(session) ? 'learner' : 'management');

const files: Record<PortalKind, () => Promise<{ default: ComponentType<PortalProps> }>> = {
  learner: () => import('./LearnerPortal'),
  management: () => import('./ManagementPortal'),
};
const late: Record<PortalKind, ComponentType<PortalProps>> = {
  learner: lazy(() => files.learner().catch(reloadForNewVersion)),
  management: lazy(() => files.management().catch(reloadForNewVersion)),
};
const here: Partial<Record<PortalKind, ComponentType<PortalProps>>> = {};

/** Brings a portal's code. What fails is left for the door, which asks again and knows what to do about it. */
export async function fetchPortal(kind: PortalKind): Promise<void> {
  try { here[kind] ??= (await files[kind]()).default; } catch { /* the door asks again */ }
}

/**
 * The portal of who has just been found signed in, before it is drawn: it then opens in one step. The device remembers
 * which, for `boot.js`. A partner's manager lands on the partner's own pages, which are of neither.
 */
export async function bringPortal(session: IdentitySession): Promise<void> {
  if (getLandingPage(session) === '/parceiro') return;
  const kind = portalOf(session);
  try { localStorage.setItem(portalKey, kind); } catch { /* no storage: next time it comes after the session */ }
  await fetchPortal(kind);
}

/** The portal most people of this address open, brought while they type who they are. */
export function usePortalAhead(kind: PortalKind | null) {
  useEffect(() => (kind ? whenIdle(() => void fetchPortal(kind)) : undefined), [kind]);
}

/** The portal itself: at once when its code is here, which is the usual, or as soon as it arrives. */
export function PortalDoor({ kind, ...portal }: PortalProps & { kind: PortalKind }) {
  const [Portal] = useState(() => here[kind] ?? late[kind]);
  return <Suspense fallback={<PortalLoading />}><Portal {...portal} /></Suspense>;
}
