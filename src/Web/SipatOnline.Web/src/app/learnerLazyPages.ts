import { lazy } from 'react';
import { reloadForNewVersion } from '../lib/newVersion';

// what both portals open: the pages of whoever takes the trainings, and the chat over every page
export const CertificatesPage = lazy(() => import('@/certificate/CertificatesPage').catch(reloadForNewVersion));
export const ProfilePage = lazy(() => import('../profile/ProfilePage').catch(reloadForNewVersion));
export const ChatWidget = lazy(() => import('../chat/ChatWidget').then(module => ({ default: module.ChatWidget })).catch(reloadForNewVersion));
