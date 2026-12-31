import { lazy } from 'react';
import { reloadForNewVersion } from '../lib/newVersion';

// The pages of the company's administration and of the operation, and their menus, load when they are opened. The list
// itself is only of their portal: a participant, who only ever sees the learning pages, does not download even that.
// the learner's area, for the administrator who also takes the trainings
export const LearningPage = lazy(() => import('@/learning/LearningPage').catch(reloadForNewVersion));
// the same area, for the operation to see a company's trainings as its people do
export const ObserverPage = lazy(() => import('@/observer/ObserverPage').catch(reloadForNewVersion));
export const SipatsPage = lazy(() => import('@/sipatBuilder/list/SipatsPage').catch(reloadForNewVersion));
export const CompanyHome = lazy(() => import('../companies/CompanyHome').catch(reloadForNewVersion));
export const CollaboratorsPage = lazy(() => import('../collaborators/CollaboratorsPage').catch(reloadForNewVersion));
export const CertificatesRepositoryPage = lazy(() => import('../collaborators/CertificatesRepositoryPage').catch(reloadForNewVersion));
export const RegistryPage = lazy(() => import('../registry/RegistryPage').catch(reloadForNewVersion));
export const TenantLearningDashboardPage = lazy(() => import('@/dashboard/TenantLearningDashboardPage').catch(reloadForNewVersion));
export const PlatformCompanyEmployeesPage = lazy(() => import('@/companies/page/CompanyPage').catch(reloadForNewVersion));
export const PlatformHomePage = lazy(() => import('@/companies/list/CompaniesPage').catch(reloadForNewVersion));
export const PlatformCoursesPage = lazy(() => import('../courseCatalog/PlatformCoursesPage').catch(reloadForNewVersion));
export const SipatBuilderPage = lazy(() => import('../sipatBuilder/SipatBuilderPage').catch(reloadForNewVersion));
export const TrainingEditorPage = lazy(() => import('../trainings/TrainingEditorPage').catch(reloadForNewVersion));
export const PlaybackQualityPage = lazy(() => import('../quality/PlaybackQualityPage').catch(reloadForNewVersion));
export const PlaybackQualityComparisonPage = lazy(() => import('../quality/PlaybackQualityComparisonPage').catch(reloadForNewVersion));
export const PlatformSettingsPage = lazy(() => import('@/operators/PlatformSettingsPage').catch(reloadForNewVersion));
export const BrandingPage = lazy(() => import('@/appearance/BrandingPage').catch(reloadForNewVersion));
export const CompanyRankingPage = lazy(() => import('../ranking/CompanyRankingPage').catch(reloadForNewVersion));
export const OperationRanking = lazy(() => import('../ranking/OperationRanking').catch(reloadForNewVersion));
export const CommentsPage = lazy(() => import('@/comments/desk/CommentsPage').catch(reloadForNewVersion));
export const ChatOperationPage = lazy(() => import('../chat/ChatOperationPage').catch(reloadForNewVersion));
export const VideoLibraryPage = lazy(() => import('../videoLibrary/VideoLibraryPage').catch(reloadForNewVersion));
export const VideoLikesPage = lazy(() => import('@/comments/likes/VideoLikesPage').catch(reloadForNewVersion));
export const RankingTaste = lazy(() => import('../ranking/RankingTaste').catch(reloadForNewVersion));
export const ChatTaste = lazy(() => import('../chat/ChatTaste').catch(reloadForNewVersion));
export const PlanPage = lazy(() => import('../plans/PlanPage').catch(reloadForNewVersion));
export const AdministrationPage = lazy(() => import('../coordination/AdministrationPage').catch(reloadForNewVersion));
export const SignupDeskPage = lazy(() => import('@/signup/desk/SignupDeskPage').catch(reloadForNewVersion));
export const OperationNav = lazy(() => import('@/shell/OperationNav').then(module => ({ default: module.OperationNav })).catch(reloadForNewVersion));
export const CompanyNav = lazy(() => import('../companies/CompanyNav').catch(reloadForNewVersion));
export const CompanyAdminNav = lazy(() => import('../shell/CompanyAdminNav').then(module => ({ default: module.CompanyAdminNav })).catch(reloadForNewVersion));
