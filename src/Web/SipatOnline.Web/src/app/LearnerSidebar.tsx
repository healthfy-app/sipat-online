import { Link, NavLink } from 'react-router-dom';
import { cn } from '@/lib/utils';
import type { TenantBranding } from '../api';
import LanguageSwitch from '../i18n/LanguageSwitch';
import type { LearningSummary } from '@/learning/LearningPage';
import LearnerButton from '../learning/LearnerButton';
import TenantIdentity from '../shell/TenantIdentity';
import { LearnerProgress } from './LearnerProgress';

/** One line of the menu; on a phone, one tab of the bar at the bottom. */
const linkClass = (active: boolean) => cn(
  'flex min-h-[44px] items-center justify-between gap-2 rounded-[0.625rem] px-3 py-[0.5625rem] text-[0.875rem]',
  'max-[861px]:justify-center max-[861px]:p-2 max-[861px]:text-center max-[681px]:flex-none max-[681px]:whitespace-nowrap',
  active
    ? 'bg-forest font-semibold text-white max-[861px]:bg-muted max-[861px]:text-action'
    : 'text-muted-foreground hover:bg-muted hover:text-foreground max-[521px]:hover:bg-transparent max-[521px]:hover:text-muted-foreground',
);
// the long name on the computer, the short one in the phone's bar
function Label({ long, short }: { long: string; short: string }) {
  return <>
    <span className="max-[861px]:hidden">{long}</span>
    <span aria-hidden="true" className="hidden max-[861px]:inline">{short}</span>
  </>;
}

/** The side bar of who only takes trainings (a bar at the bottom of a phone). */
export function LearnerSidebar({ tenant, inTrainings, learningSummary, isSigningOut, onSignOut }: {
  tenant: TenantBranding;
  inTrainings: boolean;
  learningSummary: LearningSummary | null;
  isSigningOut: boolean;
  onSignOut: () => Promise<void>;
}) {
  return (
    // on a phone it is the strip at the top, and its links are fixed at the bottom
    <aside aria-label="Área do aluno" className={cn(
      'sticky top-0 flex h-[calc(100vh-0.25rem)] w-[248px] flex-col gap-5 border-r border-border bg-white px-4 py-5',
      'max-[901px]:static max-[901px]:h-auto max-[901px]:flex-row max-[901px]:flex-wrap max-[901px]:items-center max-[901px]:border-r-0 max-[901px]:border-b',
      'max-[861px]:sticky max-[861px]:z-20 max-[861px]:grid max-[861px]:w-full max-[861px]:grid-cols-[minmax(0,1fr)_auto_auto] max-[861px]:gap-3.5 max-[861px]:px-4 max-[861px]:py-1.5 max-[861px]:shadow-[0_2px_8px_--alpha(var(--color-forest)/5%)]',
    )}>
      <Link aria-label={`${tenant.tenantName} - início`} className="inline-flex min-w-0" to="/learning">
        <TenantIdentity tenant={tenant} place="participant" />
      </Link>
      <nav aria-label="Seções da área do aluno" className={cn(
        'grid gap-1 max-[901px]:flex max-[901px]:flex-wrap max-[681px]:order-3 max-[681px]:flex-nowrap max-[681px]:overflow-x-auto',
        'max-[861px]:fixed max-[861px]:inset-x-0 max-[861px]:bottom-0 max-[861px]:z-30 max-[861px]:grid max-[861px]:w-full max-[861px]:grid-cols-2 max-[860px]:grid-cols-3',
        'max-[861px]:border-t max-[861px]:border-edge max-[861px]:bg-white max-[861px]:px-2.5 max-[861px]:pt-1.5 max-[861px]:pb-[max(0.375rem,env(safe-area-inset-bottom))] max-[861px]:shadow-[0_-4px_16px_--alpha(var(--color-forest)/7%)]',
      )}>
        <Link aria-current={inTrainings ? 'page' : undefined} aria-label="Meus treinamentos" className={linkClass(inTrainings)} to="/learning">
          <Label long="Meus treinamentos" short="Treinamentos" />
        </Link>
        <NavLink aria-label="Meus certificados" className={({ isActive }) => linkClass(isActive)} to="/learning/certificates">
          <Label long="Meus certificados" short="Certificados" />
        </NavLink>
        <NavLink aria-label="Meu perfil" className={({ isActive }) => linkClass(isActive)} to="/perfil">
          <Label long="Meu perfil" short="Perfil" />
        </NavLink>
      </nav>
      {learningSummary && <LearnerProgress summary={learningSummary} />}
      <LearnerButton
        className={cn('w-full max-[901px]:m-0 max-[901px]:w-auto max-[861px]:order-2 max-[861px]:min-h-9! max-[861px]:min-w-[44px] max-[861px]:border! max-[861px]:px-3 max-[861px]:py-1 max-[861px]:text-[0.8125rem]!', !learningSummary && 'mt-auto')}
        disabled={isSigningOut}
        onClick={onSignOut}
        variant="outline"
      >
        {isSigningOut ? 'Saindo...' : 'Sair'}
      </LearnerButton>
      <LanguageSwitch className="mx-auto mt-3 max-[861px]:order-1 max-[861px]:m-0" shortOnPhone />
      <Link className="mt-2 rounded-sm text-center text-[0.6875rem] text-muted-foreground underline-offset-4 hover:text-primary hover:underline max-[900px]:hidden" to="/privacidade">Aviso legal e privacidade</Link>
    </aside>
  );
}
