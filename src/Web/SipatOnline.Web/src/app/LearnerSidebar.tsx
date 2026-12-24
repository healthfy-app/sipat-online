import { Link, NavLink } from 'react-router-dom';
import type { TenantBranding } from '../api';
import LanguageSwitch from '../i18n/LanguageSwitch';
import type { LearningSummary } from '../LearningPage';
import { countOf } from '../learning/trainings';
import TenantIdentity from '../shell/TenantIdentity';

/** The participant's menu: at the side on a computer, at the foot of the screen on a phone. */
export function LearnerSidebar({ tenant, inTrainings, learningSummary, isSigningOut, onSignOut }: {
  tenant: TenantBranding;
  inTrainings: boolean;
  /** How far the person is, told by the page that is open; null where there is nothing to tell. */
  learningSummary: LearningSummary | null;
  isSigningOut: boolean;
  onSignOut: () => void;
}) {
  return (
    <aside aria-label="Área do aluno" className="learner-sidebar">
      <Link aria-label={`${tenant.tenantName} - início`} className="brand-link" to="/learning">
        <TenantIdentity tenant={tenant} compact />
      </Link>
      <nav aria-label="Seções da área do aluno" className="learner-sidebar-nav max-[860px]:grid-cols-3!">
        <Link aria-current={inTrainings ? 'page' : undefined}
          className={`learner-sidebar-link${inTrainings ? ' active' : ''}`}
          aria-label="Meus treinamentos"
          to="/learning">
          <span className="learner-nav-desktop-label">Meus treinamentos</span>
          <span aria-hidden="true" className="learner-nav-mobile-label">Treinamentos</span>
        </Link>
        <NavLink
          aria-label="Meus certificados"
          className={({ isActive }) => `learner-sidebar-link${isActive ? ' active' : ''}`}
          to="/learning/certificates">
          <span className="learner-nav-desktop-label">Meus certificados</span>
          <span aria-hidden="true" className="learner-nav-mobile-label">Certificados</span>
        </NavLink>
        <NavLink
          aria-label="Meu perfil"
          className={({ isActive }) => `learner-sidebar-link${isActive ? ' active' : ''}`}
          to="/perfil">
          <span className="learner-nav-desktop-label">Meu perfil</span>
          <span aria-hidden="true" className="learner-nav-mobile-label">Perfil</span>
        </NavLink>
      </nav>
      {learningSummary && (
        <div className="learner-sidebar-progress">
          <svg aria-hidden="true" viewBox="0 0 56 56">
            <circle className="ring-background" cx="28" cy="28" r="22" />
            <circle
              className="ring-value"
              cx="28" cy="28" r="22"
              strokeDasharray={2 * Math.PI * 22}
              strokeDashoffset={2 * Math.PI * 22 * (1 - learningSummary.percentage / 100)}
            />
            {learningSummary.percentage === 100 && (
              <text
                className="learner-sidebar-progress-complete-mark"
                dominantBaseline="central"
                textAnchor="middle"
                x="28"
                y="28"
              >
                ✓
              </text>
            )}
          </svg>
          <div>
            <strong>{learningSummary.percentage}% concluído</strong>
            <span>{learningSummary.completed} de {countOf(learningSummary.total, learningSummary.word)}</span>
          </div>
        </div>
      )}
      <button
        className="button button-outline learner-sign-out"
        disabled={isSigningOut}
        onClick={onSignOut}
        type="button"
      >
        {isSigningOut ? 'Saindo...' : 'Sair'}
      </button>
      <LanguageSwitch className="mx-auto mt-3" />
      <Link className="mt-2 rounded-sm text-center text-[0.6875rem] text-muted-foreground underline-offset-4 hover:text-primary hover:underline max-[900px]:hidden" to="/privacidade">Aviso legal e privacidade</Link>
    </aside>
  );
}
