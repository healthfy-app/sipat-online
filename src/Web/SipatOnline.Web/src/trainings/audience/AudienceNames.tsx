import type { AudienceTarget, CompanyRegistry } from '@/api';
import { forWhom } from './useAudiences';

/** Who a training is for (`forWhom`), on the screen: a line that is only names stays as the company wrote them, in any language. */
export default function AudienceNames({ targets, registry, own = true }: {
  targets: readonly AudienceTarget[]; registry: Pick<CompanyRegistry, 'units' | 'sectors'>;
  own?: boolean;
}) {
  const label = forWhom({ targets, own }, registry);
  return own && targets.length > 0 && targets.every(target => target.unitId) ? <span data-no-translate>{label}</span> : label;
}
