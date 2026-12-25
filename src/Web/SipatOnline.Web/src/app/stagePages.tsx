import { lazy, Suspense, type ReactNode } from 'react';
import { Navigate, Route, useParams } from 'react-router-dom';
import type { IdentitySession, TenantBranding } from '@/api';
import { stageColors } from '@/branding';
import { reloadForNewVersion } from '@/lib/newVersion';

const RankingPage = lazy(() => import('@/ranking/RankingPage').catch(reloadForNewVersion));
const AvatarEditorPage = lazy(() => import('@/profile/avatar/AvatarEditorPage').catch(reloadForNewVersion));
const DrawLivePage = lazy(() => import('@/draws/stage/DrawLivePage').catch(reloadForNewVersion));
const ChatWidget = lazy(() => import('@/chat/ChatWidget').then(module => ({ default: module.ChatWidget })).catch(reloadForNewVersion));

const drawAsked = /^sorteio-([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$/i;
const asked = () => new URLSearchParams(window.location.search).get('depois') ?? '';

/**
 * Where someone who has just signed in goes: the page that sent them to sign in (the version notes, a draw's screen),
 * or else `landing`. Only the pages named here: an address written in the link is never followed.
 */
export function afterSignIn(landing: string): string {
  if (asked() === 'novidades') return '/novidades';
  const draw = drawAsked.exec(asked());
  return draw ? `/learning/sorteio/${draw[1]}` : landing;
}

/** What the sign-in page says to someone sent there by one of those pages; nothing to who came by themselves. */
export function signInReason(): string | null {
  return asked() === 'novidades' ? 'Entre para ver o histórico das versões.' : drawAsked.test(asked()) ? 'Entre para acompanhar o sorteio.' : null;
}

/** A draw's screen asked by someone not signed in (the code on the big screen): they sign in and come back to it. */
function SignInForDraw() {
  const { drawId = '' } = useParams<{ drawId: string }>();
  return <Navigate replace to={`/login?depois=sorteio-${drawId}`} />;
}

/**
 * The pages that stand on a stage of their own, in the company's colour and without the portal's side bar: the games
 * ranking, the character that stands for the person in it, and the screen of a draw. `manages`: the person administrates
 * the company, or units of it.
 */
export function stagePages({ tenant, session, manages }: { tenant: TenantBranding; session: IdentitySession | null; manages: boolean }) {
  const stage = (page: ReactNode) => <Suspense fallback={<div className="min-h-dvh bg-(--rank-deep)" style={stageColors(tenant.primaryColor)} />}>{page}</Suspense>;
  const company = { brandColor: tenant.primaryColor, tenantLogo: tenant.logoReference, tenantName: tenant.tenantName };
  return <>
    <Route path="/learning/ranking" element={!session ? <Navigate to="/login" replace />
      : session.can.learn || manages
        ? stage(<>
          <RankingPage back={session.can.learn ? { to: '/learning', label: 'Meus treinamentos' } : { to: '/admin/dashboard', label: 'Visão geral' }} {...company} />
          {/* the ranking has no side bar, but the chat stays one tap away */}
          {!session.can.operate && <ChatWidget />}
        </>)
        : <Navigate to="/" replace />} />
    <Route path="/learning/avatar" element={!session ? <Navigate to="/login" replace />
      : !session.can.operate ? stage(<AvatarEditorPage live3d={tenant.avatar3d === true} {...company} />) : <Navigate to="/" replace />} />
    <Route path="/learning/sorteio/:drawId" element={!session ? <SignInForDraw />
      : session.can.learn ? stage(<DrawLivePage {...company} />) : <Navigate to="/" replace />} />
  </>;
}
