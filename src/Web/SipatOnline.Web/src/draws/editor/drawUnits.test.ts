import { describe, expect, it } from 'vitest';
import type { DrawPreview } from '@/api';
import { chosenUnitIds, goingIn } from './drawUnits';

const unit = (unitId: string | null, eligible: number) => ({ unitId, name: unitId ?? 'Sem unidade', people: eligible, eligible, chances: eligible });
const company: DrawPreview = { wholeCompany: true, units: [unit('matriz', 40), unit('filial', 10), unit(null, 5)], days: [] };
const of = (preview: DrawPreview, ...marks: string[]) => ({
  people: goingIn(preview, 'Company', new Set(marks)).reduce((sum, { eligible }) => sum + eligible, 0), sent: chosenUnitIds(preview, 'Company', new Set(marks)),
});

describe('the units of a draw', () => {
  it('counts the same people the draw will be made of', () => {
    // no unit sent is the whole company: that is only what everything marked means
    expect(of(company, 'matriz', 'filial', 'none')).toEqual({ people: 55, sent: [] });
    expect(of(company, 'matriz', 'filial')).toEqual({ people: 50, sent: ['matriz', 'filial'] });
    // who has no unit cannot be drawn with only some of the units, nor alone
    expect(of(company, 'matriz', 'none')).toEqual({ people: 40, sent: ['matriz'] });
    expect(of(company, 'none')).toEqual({ people: 0, sent: [] });
  });

  it('takes everyone of a company without units, and only their own from who coordinates some', () => {
    expect(of({ ...company, units: [unit(null, 5)] }, 'none')).toEqual({ people: 5, sent: [] });
    expect(of({ wholeCompany: false, units: [unit('matriz', 40)], days: [] }, 'matriz')).toEqual({ people: 40, sent: ['matriz'] });
  });

  it('by unit, leaves out who has none', () => {
    expect(chosenUnitIds(company, 'Unit', new Set(['matriz', 'filial', 'none']))).toEqual(['matriz', 'filial']);
  });
});
