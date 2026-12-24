import { useEffect, useState, type ChangeEvent } from 'react';
import { type CompanyRegistry } from '@/api';
import type { useUnitScope } from '@/trainings/audience/unitScope';
import { emptyForm } from '@/collaborators/sheet/collaboratorImport';
import { sectorsOfUnit } from './unitSectors';
import { companyRegistry } from '@/collaborators/companyPeople';

/** The fields of one person and the units and sectors to choose from, following the unit chosen at the top. */
export function useCollaboratorForm(companyId: string | undefined, unitScope: ReturnType<typeof useUnitScope>) {
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [form, setForm] = useState(emptyForm);
  const scopeUnit = unitScope.unit?.name ?? null;
  useEffect(() => { if (scopeUnit) setForm(current => current.unit ? current : { ...current, unit: scopeUnit }); }, [scopeUnit, registry]);
  useEffect(() => { void companyRegistry(companyId).then(setRegistry, () => undefined); }, [companyId]);

  const field = (key: keyof typeof emptyForm) => ({
    onChange: (event: ChangeEvent<HTMLInputElement | HTMLSelectElement>) => setForm(current => ({ ...current, [key]: event.target.value })),
    value: form[key],
  });
  const activeUnits = registry?.units.filter(unit => unit.isActive) ?? [];
  // who looks after one unit has nothing to choose
  const onlyUnit = unitScope.mine && activeUnits.length === 1 ? activeUnits[0] : null;
  useEffect(() => { if (onlyUnit) setForm(current => current.unit === onlyUnit.name ? current : { ...current, unit: onlyUnit.name }); }, [onlyUnit]);
  // the units of who looks after several: a sheet that names none needs one of them before it is read
  const mustChoose = unitScope.mine && activeUnits.length > 1 && !unitScope.unitId;
  // the sectors offered are the ones of the unit chosen: with no unit, there is none to choose
  const formUnitId = activeUnits.find(unit => unit.name === form.unit)?.id ?? null;
  const activeSectors = sectorsOfUnit(registry, formUnitId);
  // a sector the new unit does not have does not follow the choice of another unit
  useEffect(() => {
    setForm(current => current.sector && !sectorsOfUnit(registry, formUnitId).some(sector => sector.name === current.sector) ? { ...current, sector: '' } : current);
  }, [formUnitId, registry]);

  return { registry, form, field, activeUnits, onlyUnit, mustChoose, formUnitId, activeSectors };
}
