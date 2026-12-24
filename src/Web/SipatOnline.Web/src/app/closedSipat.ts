import type { ClosedRefusal, IdentitySession } from '../api';

/**
 * The SIPAT is over, as the session says or as a refusal just said: who does not administrate keeps only their
 * certificates. Null while the portal is open to the person.
 */
export function closedSipat(session: IdentitySession, refusal: ClosedRefusal | null, administers: boolean) {
  if (!(refusal || session.closedUntil) || administers || session.can.operate) return null;
  return { accessUntil: refusal?.accessUntil ?? session.closedUntil, company: refusal?.company };
}
