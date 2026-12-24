import type { ReactNode } from 'react';
import { Navigate, Route } from 'react-router-dom';
import { getCompanyAdministrationId, type IdentitySession, type TenantBranding } from '../api';
import { ReactionTabs } from '../comments/ReactionTabs';
import CompanyContext from '../companies/CompanyContext';
import LearningPage from '../LearningPage';
import { operationPages } from '../operationPages';
import { partnerActing } from '../partners/partnerPages';
import PlanDoor from '../plans/PlanDoor';
import ReadOnlyFence from '../access/ReadOnlyFence';
import { LegacySipatRedirect } from '../trainings/LegacySipatRedirect';
import { Closed } from './Closed';
import { administersCompany, managesCompany } from './companyAccess';
import {
  AdministrationPage, BrandingPage, CertificatesPage, CertificatesRepositoryPage, ChatOperationPage, ChatTaste,
  CollaboratorsPage, CommentsPage, CompanyHome, CompanyRankingPage, OperationRanking, PlanPage,
  PlatformCompaniesPage, PlatformCompanyEmployeesPage, PlatformCoursesPage, PlatformHomePage, PlatformSettingsPage,
  PlaybackQualityComparisonPage, PlaybackQualityPage, ProfilePage, RankingTaste, RegistryPage, SignupDeskPage,
  SipatBuilderPage, SipatsPage, TenantLearningDashboardPage, TrainingEditorPage, VideoLibraryPage, VideoLikesPage,
} from './lazyPages';

/** The pages inside the portal, each behind the door of who it is for. `onTenant`: the company's look was saved. */
export function portalPages({ tenant, session, onTenant }: {
  tenant: TenantBranding;
  session: IdentitySession | null;
  onTenant: (tenant: TenantBranding) => void;
}) {
  /** A page of whoever administrates the company, or some units of it. */
  const managed = (page: ReactNode) => (session && managesCompany(session) ? page : <Closed session={session} />);
  /** A page of whoever administrates the whole company. */
  const administered = (page: ReactNode) => (session && administersCompany(session) ? page : <Closed session={session} />);
  /** A page of the operation. */
  const operated = (page: ReactNode) => (tenant.tenantKey === 'platform' && session?.can.operate ? page : <Closed session={session} />);
  /** A page of whoever takes the trainings. */
  const learned = (page: ReactNode) => (session?.can.learn ? page : <Closed session={session} />);

  return <>
    <Route
      path="/admin/dashboard"
      element={managed(
        <TenantLearningDashboardPage
          brandColor={tenant.primaryColor}
          companyName={tenant.tenantName}
          personId={session?.id}
        />,
      )}
    />
    <Route
      path="/admin/treinamentos"
      element={managed(<SipatsPage basePath="/admin/treinamentos" />)}
    />
    <Route
      path="/admin/treinamentos/:sipatId"
      element={managed(<SipatBuilderPage basePath="/admin/treinamentos" canEditThemes={false} />)}
    />
    <Route
      path="/admin/videos"
      element={administered(<ReadOnlyFence><VideoLibraryPage company /></ReadOnlyFence>)}
    />
    <Route
      path="/admin/treinamentos/:sipatId/editar"
      element={managed(<TrainingEditorPage basePath="/admin/treinamentos" />)}
    />
    <Route
      path="/platform/companies/:companyId/treinamentos"
      element={operated(<CompanyContext>{companyId => <SipatsPage basePath={`/platform/companies/${companyId}/treinamentos`} operator />}</CompanyContext>)}
    />
    <Route
      path="/platform/companies/:companyId/treinamentos/:sipatId"
      element={operated(<CompanyContext>{companyId => <SipatBuilderPage basePath={`/platform/companies/${companyId}/treinamentos`} canEditThemes />}</CompanyContext>)}
    />
    {/* old /sipats links (bookmarks, shared links) keep working */}
    <Route element={<LegacySipatRedirect to={() => '/admin/treinamentos'} />} path="/admin/sipats" />
    <Route element={<LegacySipatRedirect to={({ sipatId }) => `/admin/treinamentos/${sipatId}`} />} path="/admin/sipats/:sipatId" />
    <Route element={<LegacySipatRedirect to={({ companyId }) => `/platform/companies/${companyId}/treinamentos`} />} path="/platform/companies/:companyId/sipats" />
    <Route element={<LegacySipatRedirect to={({ companyId, sipatId }) => `/platform/companies/${companyId}/treinamentos/${sipatId}`} />} path="/platform/companies/:companyId/sipats/:sipatId" />
    <Route
      path="/admin/learning"
      element={managed(<CollaboratorsPage canAppoint={session?.can.operate || partnerActing()} canDelegate={session?.can.delegate} me={session?.id} />)}
    />
    <Route path="/admin/certificados" element={managed(<CertificatesRepositoryPage />)} />
    <Route
      path="/admin/administracao"
      element={administered(<AdministrationPage company={getCompanyAdministrationId() ? { id: getCompanyAdministrationId()!, name: tenant.tenantName } : null} />)}
    />
    <Route
      path="/admin/ranking"
      element={managed(<PlanDoor lock="ranking" taste={<RankingTaste />}>{session?.can.operate || partnerActing() ? <OperationRanking tenant={tenant} /> : <Navigate replace to="/learning/ranking" />}</PlanDoor>)}
    />
    <Route
      path="/platform/companies/:companyId/ranking"
      element={operated(<CompanyContext>{() => <CompanyRankingPage />}</CompanyContext>)}
    />
    <Route
      path="/admin/comentarios"
      element={managed(<PlanDoor lock="comments"><CommentsPage /></PlanDoor>)}
    />
    {/* the likes are of the whole company, so they are its administrator's, not a coordinator's */}
    <Route path="/admin/curtidas" element={administered(<VideoLikesPage />)} />
    {/* the chat itself is a button over every page; this is where it is shown to who does not have it */}
    <Route
      path="/admin/chat"
      element={administered(<PlanDoor lock="chat" taste={<ChatTaste />}><Navigate replace to="/admin/dashboard" /></PlanDoor>)}
    />
    <Route
      path="/admin/plano"
      element={administered(<PlanPage />)}
    />
    <Route
      path="/platform/companies/:companyId/comentarios"
      element={operated(<CompanyContext>{companyId => <><ReactionTabs companyId={companyId} /><CommentsPage key={companyId} /></>}</CompanyContext>)}
    />
    <Route
      path="/admin/autocadastro"
      element={managed(<ReadOnlyFence><SignupDeskPage changesDoor={session?.can.operate} company={tenant.tenantName} logo={tenant.logoReference} /></ReadOnlyFence>)}
    />
    <Route
      path="/platform/companies/:companyId/autocadastro"
      element={operated(<CompanyContext>{companyId => <SignupDeskPage changesDoor company="" companyId={companyId} logo={null} />}</CompanyContext>)}
    />
    <Route
      path="/admin/cadastro"
      element={managed(<RegistryPage />)}
    />
    {/* the portal and the certificate template, in two tabs of one page */}
    <Route
      path="/admin/appearance"
      element={administered(
        <PlanDoor lock="branding">
          <ReadOnlyFence><BrandingPage tenant={tenant} onSaved={onTenant} /></ReadOnlyFence>
        </PlanDoor>,
      )}
    />
    {/* the old address of the template opens its tab */}
    <Route
      path="/admin/certificate"
      element={administered(<Navigate replace to="/admin/appearance?aba=certificado" />)}
    />
    <Route
      path="/learning"
      element={learned(session && <LearningPage participantId={session.id} participantName={session.displayName} tenantName={tenant.tenantName} />)}
    />
    {/* each person's own page; the operation's accounts belong to no company and have none */}
    <Route path="/perfil" element={session && !session.can.operate ? <ProfilePage brandColor={tenant.primaryColor} live3d={tenant.avatar3d === true} /> : <Closed session={session} />} />
    <Route path="/learning/certificates" element={learned(<CertificatesPage />)} />
    {/* the page of one training, by its name (or its id) */}
    <Route
      path="/learning/treinamentos/:trainingId"
      element={learned(session && <LearningPage participantId={session.id} participantName={session.displayName} tenantName={tenant.tenantName} />)}
    />
    <Route
      path="/learning/tracks/:trackId"
      element={learned(session && <LearningPage participantId={session.id} participantName={session.displayName} tenantName={tenant.tenantName} />)}
    />
    <Route path="/platform" element={operated(<PlatformHomePage />)} />
    {/* the operator's overview left the menu: the companies list already says what it said */}
    <Route path="/platform/dashboard" element={operated(<Navigate replace to="/platform" />)} />
    <Route path="/platform/companies" element={operated(<PlatformCompaniesPage />)} />
    <Route path="/platform/companies/:companyId" element={operated(<CompanyHome />)} />
    <Route path="/platform/qualidade" element={operated(<PlaybackQualityComparisonPage />)} />
    <Route path="/platform/companies/:companyId/qualidade" element={operated(<PlaybackQualityPage />)} />
    <Route path="/platform/companies/:companyId/curtidas" element={operated(<CompanyContext>{companyId => <><ReactionTabs companyId={companyId} /><VideoLikesPage companyId={companyId} key={companyId} /></>}</CompanyContext>)} />
    <Route path="/platform/companies/:companyId/:section" element={operated(<PlatformCompanyEmployeesPage />)} />
    <Route path="/platform/courses" element={operated(<PlatformCoursesPage />)} />
    <Route path="/platform/videos" element={operated(<VideoLibraryPage />)} />
    {operationPages(operated, managed)}
    {/* a template of the operation on the same board of days a company's training uses */}
    <Route path="/platform/courses/:courseId" element={operated(<SipatBuilderPage basePath="/platform/courses" canEditThemes template />)} />
    <Route path="/platform/courses/:courseId/edit" element={operated(<PlatformCoursesPage />)} />
    <Route path="/platform/chat" element={session?.can.operate ? <ChatOperationPage /> : <Closed session={session} />} />
    <Route path="/platform/settings" element={operated(session && <PlatformSettingsPage tenant={tenant} session={session} />)} />
  </>;
}
