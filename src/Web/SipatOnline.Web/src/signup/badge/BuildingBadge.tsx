import type { SignupOpening, TenantBranding } from '@/api';
import { Cracha } from './Cracha';
import type { Draft } from '@/signup/draft';
import { loginOf } from '@/signup/signupSteps';

/** The badge that fills in beside the form. */
export function BuildingBadge({ tenant, opening, draft }: { tenant: TenantBranding; opening: SignupOpening; draft: Draft }) {
  const unit = opening.units.find(item => item.id === (opening.unit?.id ?? draft.unitId));
  const sector = opening.sector ?? unit?.sectors.find(item => item.id === draft.sectorId);
  const place = [sector?.name, unit?.name].filter(Boolean).join(' · ');
  return <Cracha className="origin-top motion-safe:animate-hang" company={tenant.tenantName} login={loginOf(draft.registration) || null} logo={tenant.logoReference} name={draft.name.trim()}
    picture={draft.picture} place={place} state="building" centred />;
}
