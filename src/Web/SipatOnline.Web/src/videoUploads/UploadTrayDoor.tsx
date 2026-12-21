import { lazy, Suspense } from 'react';
import type { IdentitySession } from '@/api';
import { reloadForNewVersion } from '@/lib/newVersion';
import { uploadsKey } from './uploadsKey';

const VideoUploadTray = lazy(() => import('./VideoUploadTray').catch(reloadForNewVersion));

/** Who can send videos to a library: the operation, a company's administration and a partner's managers. */
const sends = (session: IdentitySession | null) => !!session && (session.can.manage || session.can.operate || session.can.resell === true);

/** An upload this browser left half-way (a reload, a crash): the tray offers to pick it up again. */
function leftHalfway(): boolean {
  try { return !!window.localStorage.getItem(uploadsKey); } catch { return false; }
}

/**
 * The upload tray, for who sends videos only: a participant (and the sign-in page) never downloads the tray nor its
 * queue. Who sends gets it at once, so an upload started on any page shows its progress on every page after it.
 */
export default function UploadTrayDoor({ session }: { session: IdentitySession | null }) {
  if (!sends(session) && !leftHalfway()) return null;
  return <Suspense fallback={null}><VideoUploadTray /></Suspense>;
}
