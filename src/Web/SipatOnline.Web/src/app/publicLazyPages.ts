import { lazy } from 'react';
import { reloadForNewVersion } from '../lib/newVersion';

// the pages that stand by themselves, outside the portals, each loaded by who opens it
export const ClosedCompanyScreen = lazy(() => import('../access/ClosedCompanyScreen').catch(reloadForNewVersion));
export const LegalPage = lazy(() => import('../legal/LegalPage').catch(reloadForNewVersion));
export const PasswordRecoveryPage = lazy(() => import('../passwords/PasswordRecoveryPage').catch(reloadForNewVersion));
export const PatchNotesPage = lazy(() => import('../patchNotes/PatchNotesPage').catch(reloadForNewVersion));
export const SignupPage = lazy(() => import('../signup/SignupPage').catch(reloadForNewVersion));
