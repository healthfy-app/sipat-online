import {
  ArrowUpCircle, BookOpen, Clapperboard, Eye, GraduationCap, Heart, LayoutDashboard, MessageSquareText, MessagesSquare, Palette,
  ShieldCheck, Trophy, UserPlus, Users,
} from 'lucide-react';
import { NavLink } from 'react-router-dom';
import { partnerActing, type CompanyCapabilities, type TenantBranding } from '@/api';
import { CommentsBadge } from '@/comments/desk/CommentsBadge';
import { insideCompanyAddress } from '@/companies/insideCompanyAddress';
import { planOptions, planRank, topPlan } from '@/plans/planCatalog';
import { DrawLink } from '@/app/operationPages';
import { observerRoot } from '@/observer/observerPaths';
import { metalButton } from '@/plans/metal';
import { isLocked, type PlanLock } from '@/plans/offers';
import { PromoteButton } from '@/promote/PromoteDialog';
import { SignupBadge } from '@/signup/desk/SignupBadge';
import { LockTag } from '@/plans/PlanPieces';
import { SideGroup, SideLink } from './SideLink';

/**
 * The menu of a company's panel (its administrators, its coordinators, and the operation inside it): the overview alone
 * on top, then the pages in groups of what they are about, then the way to spread the word and the next plan.
 */
export function CompanyAdminNav({ administers, capabilities, learns, operation, planSettled, scope, tenant }: {
  /** The whole company's administrator (a coordinator sees fewer pages). */
  administers: boolean;
  capabilities: CompanyCapabilities | null;
  /** Also takes the trainings, as everyone in the company does. */
  learns: boolean;
  /** The operation, entered in the company as its administrator. */
  operation: boolean;
  planSettled: boolean;
  /** Whose panel this is: the company's, or the units a coordinator looks after. */
  scope: string;
  tenant: TenantBranding;
}) {
  /** The lock beside a page of a plan above. */
  const planTag = (lock: PlanLock) => isLocked(capabilities, lock) && <LockTag className="ml-auto" compact lock={lock} />;
  return <>
    <SideGroup>{scope}</SideGroup>
    <SideLink icon={LayoutDashboard} to="/admin/dashboard">Visão geral</SideLink>

    <SideGroup>CONTEÚDO</SideGroup>
    <SideLink icon={BookOpen} to="/admin/treinamentos">Conteúdos</SideLink>
    {administers && <SideLink icon={Clapperboard} to="/admin/videos" trail={planTag('videos')}>Vídeos da empresa</SideLink>}
    {/* the trainings as the company's people see them, with nothing kept of what is done there */}
    {operation && <SideLink icon={Eye} to={observerRoot}>Ver como colaborador</SideLink>}

    <SideGroup>PESSOAS</SideGroup>
    <SideLink icon={Users} to="/admin/learning">Colaboradores</SideLink>
    {/* under Colaboradores, hanging from it on a guide line under its picture: the certificates they were given */}
    <div className="-mt-0.5 mb-0.5 ml-5 grid border-l border-border pl-2.5">
      <SideLink to="/admin/certificados">Certificados</SideLink>
    </div>
    <SideLink icon={UserPlus} to="/admin/autocadastro" trail={<SignupBadge />}>Autocadastro</SideLink>
    {administers && <SideLink icon={ShieldCheck} to="/admin/administracao">Administração</SideLink>}

    <SideGroup>ENGAJAMENTO</SideGroup>
    <SideLink icon={MessageSquareText} to="/admin/comentarios" trail={planTag('comments') || (planSettled && <CommentsBadge />)}>Comentários</SideLink>
    {administers && <SideLink icon={Heart} to="/admin/curtidas">Curtidas dos vídeos</SideLink>}
    {/* who has the chat has its button over every page; who does not sees here what it is */}
    {administers && isLocked(capabilities, 'chat') && <SideLink icon={MessagesSquare} to="/admin/chat" trail={planTag('chat')}>Chat</SideLink>}
    {/* the operation and a company without the games see the panel's page; the company's people, the participants' */}
    <SideLink icon={Trophy} to={operation || partnerActing() || isLocked(capabilities, 'ranking') ? '/admin/ranking' : '/learning/ranking'} trail={planTag('ranking')}>Ranking dos jogos</SideLink>
    <DrawLink />

    {administers && <>
      <SideGroup>MARCA</SideGroup>
      {/* the portal and the certificate template are two tabs of this page */}
      <SideLink icon={Palette} to="/admin/appearance" trail={planTag('branding')}>Identidade visual</SideLink>
    </>}

    {learns && <>
      <SideGroup>APRENDIZAGEM</SideGroup>
      <SideLink icon={GraduationCap} to="/learning">Meus treinamentos</SideLink>
    </>}

    {/* the company's address on its poster, for whoever runs the company or a unit of it (and the operation inside it) */}
    <PromoteButton load={() => Promise.resolve({
      name: tenant.tenantName, logo: tenant.logoReference, color: tenant.primaryColor,
      address: insideCompanyAddress(tenant.tenantKey),
    })} />
    {/* the partner's manager buys it too, at the site's checkout: the way up is everyone's who administers */}
    {administers && capabilities?.plan && capabilities.plan !== topPlan && <NavLink
      // made of the metal of the next plan, like everything that leads to it
      className={`mt-3 flex min-h-11 items-center justify-center gap-2 rounded-xl px-3 text-sm font-bold no-underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring ${metalButton[planOptions[planRank(capabilities.plan) + 1].id]}`}
      to="/admin/plano"><ArrowUpCircle aria-hidden="true" className="size-4.5 shrink-0" />Fazer upgrade</NavLink>}
  </>;
}
