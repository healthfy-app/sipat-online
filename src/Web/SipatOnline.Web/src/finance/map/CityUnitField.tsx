import type { PlatformCompanyOverview, UnitPlace } from '@/api';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import type { City } from './cities';

/** Which of the company's places is being written: its head office or one of its units, each saying its city. */
export function CityUnitField({ company, units, unit, cities, onChoose }: {
  company: PlatformCompanyOverview; units: UnitPlace[]; unit: UnitPlace | null; cities: City[]; onChoose: (unit: UnitPlace | null) => void;
}) {
  const where = (code: number | null | undefined) => {
    const city = cities.find(item => item.code === code);
    return city ? ` (${city.name}, ${city.uf})` : ' (sem cidade)';
  };
  return <Field hint="Com a cidade de cada unidade, a empresa aparece no mapa em todas elas." htmlFor="company-city-unit" label="Qual lugar">
    <NativeSelect id="company-city-unit" onChange={event => onChoose(units.find(item => item.id === event.target.value) ?? null)} value={unit?.id ?? ''}>
      <option value="">Sede da empresa{where(company.cityCode)}</option>
      {units.map(item => <option key={item.id} value={item.id}>Unidade {item.name}{where(item.cityCode)}</option>)}
    </NativeSelect>
  </Field>;
}
