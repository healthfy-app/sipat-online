import type { PlatformCompanyEmployee } from '@/api';
import type { DelegatePerson } from '@/coordination/DelegateDialog';

/** Who can be given a unit: with access, and not of the administration, who already reaches all of them. */
export const delegable = (employee: PlatformCompanyEmployee) => employee.isActive && employee.level !== 'Administrator';
export const about = (employee: PlatformCompanyEmployee): DelegatePerson => ({ id: employee.id, name: employee.displayName, unitId: employee.unitId ?? null });
