import type { CompanyLevel, CoordinatedUnit, IdentitySession } from '../api';

/** A session as the server gives it to each level, for the tests. */
export function sessionOf(level: CompanyLevel, over: Partial<IdentitySession> = {}): IdentitySession {
  const whole = level === 'Administrator' || level === 'Operation';
  const coordinates: CoordinatedUnit[] = level === 'Coordinator' ? [{ id: 'vila', name: 'Vila Velha' }] : [];
  return {
    id: 'user', loginIdentifier: 'user', displayName: 'User', level, coordinates,
    can: { learn: level !== 'Operation', manage: whole || level === 'Coordinator', wholeCompany: whole, delegate: whole, operate: level === 'Operation' },
    ...over,
  };
}
