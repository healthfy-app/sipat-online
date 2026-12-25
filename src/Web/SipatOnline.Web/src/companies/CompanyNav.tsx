import { ArrowLeft, ArrowUpRight, BookOpen, Gauge, Heart, Route, ShieldCheck, SlidersHorizontal, Trophy, UserPlus, Users } from 'lucide-react';
import { useContext, useEffect, useState } from 'react';
import { Badge } from '@/components/ui/badge';
import { NavLink, useLocation } from 'react-router-dom';
import { getTenantBranding, inCompany, type CompanyPlan } from '@/api';
import { PromoteButton } from '@/promote/PromoteDialog';
import { CommentsBadge } from '@/comments/desk/CommentsBadge';
import { SignupBadge } from '@/signup/desk/SignupBadge';
import { planHas, type PlanLock } from '@/plans/offers';
import { UnitMenu } from '@/trainings/audience/UnitMenu';
import { SideLink } from '@/shell/SideLink';
import { MenuPlace } from '@/shell/menuPlace';
import { sideLinkLook } from '@/shell/sideLinkLook';
import { companyAddress } from '@/addresses';
import CompanyAvatar from './CompanyAvatar';
import CompanyAccessButton from './CompanyAccessButton';
import CompanyPlanButton from './plan/CompanyPlanButton';
import { readCompany } from './oneCompany';
import { companyChanged } from './lifecycle/lifecycleLook';
import DrawLink from '@/draws/DrawLink';
import { LockTag } from '@/plans/PlanPieces';

/**
 * A name like "Damare - Laticínios Resende" should break after its dash, not strand the dash or one last word: the
 * separator is glued to the word before it (a space that does not break), so the only break left there is after it.
 */
const breakAtSeparator = (name: string) => name.replace(/\s+([-–—|/·])\s+/g, ' $1 ');

/**
 * The sidebar while the operator works inside one company: everything here is about that company only.
 * It reads top to bottom as the way in went: back to all companies; which company this is (its logo, name and plan)
 * and the unit it is being looked at through; its pages; and, apart at the end, the door to the company's own panel.
 */
export default function CompanyNav({ companyId }: { companyId: string }) {
  const [name, setName] = useState('');
  const [unread, setUnread] = useState(false);
  const [plan, setPlan] = useState<CompanyPlan | null>(null);
  const [logo, setLogo] = useState<string | null>(null);
  const [inactive, setInactive] = useState(false);
  const [accessUntil, setAccessUntil] = useState<string | null>(null);
  const [demo, setDemo] = useState(false);
  // a move on the company's page (its lifecycle) changes its term or turns it off: the card reads it again
  const [seen, setSeen] = useState(0);
  useEffect(() => {
    const again = () => setSeen(value => value + 1);
    window.addEventListener(companyChanged, again);
    return () => window.removeEventListener(companyChanged, again);
  }, []);
  const { pathname } = useLocation();
  const place = useContext(MenuPlace);
  const base = `/platform/companies/${companyId}`;

  useEffect(() => {
    let current = true;
    readCompany(companyId)
      .then(company => {
        if (!current) return;
        setUnread(false);
        setName(company?.name ?? ''); setPlan(company?.plan ?? null); setLogo(company?.logoReference ?? null);
        setInactive(company ? !company.isActive : false);
        setAccessUntil(company?.accessUntil ?? null); setDemo(company?.isDemo ?? false);
      })
      .catch(() => { if (current) { setName(''); setUnread(true); } });
    return () => { current = false; };
  }, [companyId, seen]);

  const beyond = (lock: PlanLock) => plan !== null && !planHas(plan, lock) && <LockTag className="ml-auto" compact lock={lock} />;
  const inSipat = pathname === `${base}/treinamentos` || pathname.startsWith(`${base}/treinamentos/`);
  return <>
    <NavLink className={sideLinkLook(place, false)} end to="/platform"><ArrowLeft aria-hidden="true" className="mr-1.5 inline size-3.5" />Todas as empresas</NavLink>

    {/* which company this is, and the unit it is looked at through: one card, so the menu below reads as "of this company" */}
    <div className="mt-1 mb-3 grid gap-2.5 rounded-xl border border-edge bg-white p-2.5">
      <div className="flex min-w-0 items-start gap-2">
        {name && <CompanyAvatar className="size-9 shrink-0" logo={logo} name={name} />}
        <div className="grid min-w-0 flex-1 content-center gap-1 self-center">
          {/* two even lines instead of a long one and a leftover word; the whole name is in the tooltip */}
          <strong className="block min-w-0 text-sm font-semibold leading-snug text-balance [overflow-wrap:anywhere]" data-no-translate={name ? true : undefined} title={name || undefined}>{name ? breakAtSeparator(name) : unread ? 'Não foi possível ler a empresa' : 'Carregando...'}</strong>
          {/* under the name, quietly: its plan and its term on one line, which wraps only when it has to */}
          {name && <div className="flex min-w-0 flex-wrap items-center gap-x-1.5 gap-y-1 text-xs leading-tight [&_button]:min-h-0 [&_button]:text-left [&_button]:leading-tight">
            {plan && <CompanyPlanButton companyId={companyId} compact onChanged={setPlan} plan={plan} />}
            <CompanyAccessButton accessUntil={accessUntil} companyId={companyId} companyName={name} isDemo={demo} onChanged={setAccessUntil} />
            {inactive && <Badge title="O portal desta empresa não abre: ela está inativa" variant="warning">Inativa</Badge>}
          </div>}
        </div>
      </div>
      <UnitMenu className="mb-0" />
    </div>

    <SideLink active={inSipat} icon={BookOpen} to={`${base}/treinamentos`}>Conteúdos</SideLink>
    <SideLink icon={Users} to={`${base}/colaboradores`}>Colaboradores</SideLink>
    <SideLink icon={ShieldCheck} to={`${base}/administracao`}>Administração</SideLink>
    <SideLink icon={Route} to={`${base}/ciclo-de-vida`}>Ciclo de vida</SideLink>
    <SideLink icon={UserPlus} to={`${base}/autocadastro`} trail={<SignupBadge key={companyId} />}>Autocadastro</SideLink>
    {/* the likes are of every plan, so the item opens on them; the comments are the tab beside */}
    <SideLink active={pathname === `${base}/curtidas` || pathname === `${base}/comentarios`} icon={Heart} to={`${base}/curtidas`} trail={<CommentsBadge key={companyId} />}>Curtidas e comentários</SideLink>
    <SideLink icon={Trophy} to={`${base}/ranking`} trail={beyond('ranking')}>Ranking dos jogos</SideLink>
    <DrawLink companyId={companyId} key={companyId} to={`${base}/sorteio`} />
    <SideLink icon={Gauge} to={`${base}/qualidade`}>Monitor de Desempenho</SideLink>
    <SideLink icon={SlidersHorizontal} to={`${base}/funcionalidades`}>Funcionalidades</SideLink>

    {/* the company's address on its poster, with the look its own portal has (logo and colour follow its plan) */}
    {name && !inactive && <PromoteButton load={() => inCompany(companyId, getTenantBranding).then(look => ({
      name: look.tenantName, logo: look.logoReference, color: look.primaryColor, address: companyAddress(look.tenantKey),
    }))} />}

    {/* the company's own panel, as its administrator sees it: a way out of this menu, so it sits apart at the end */}
    <a className="mt-3 flex min-h-10 items-center gap-2 border-t border-edge px-3 pt-3 text-[0.8125rem] font-semibold text-primary no-underline transition-colors hover:text-forest-deep"
      href={`/admin/dashboard?companyId=${encodeURIComponent(companyId)}`}>
      <span className="min-w-0 flex-1">Entrar como administrador</span>
      <ArrowUpRight aria-hidden="true" className="size-4 shrink-0" />
    </a>
  </>;
}
