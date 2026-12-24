import type { CompanyPlan } from '@/api';

/**
 * The metal of each plan: whatever sells a plan (its button, its lock, the line that says where a thing is available)
 * is made of it. Prata is silver, Ouro is gold and Diamante is diamond, everywhere.
 */
export const metal: Record<CompanyPlan, string> = {
  Bronze: 'bg-linear-to-br from-bronze-light via-bronze to-bronze-deep text-on-bronze',
  Prata: 'bg-linear-to-br from-silver-light via-silver to-silver-deep text-on-silver',
  Ouro: 'bg-linear-to-br from-gold-light via-signal to-gold-deep text-on-signal',
  Diamante: 'bg-linear-to-br from-diamond-light via-diamond to-diamond-deep text-on-diamond',
};

/** The metal as something to press: a thin light edge, and a little more light under the pointer. */
export const metalButton: Record<CompanyPlan, string> = (() => {
  const press = 'shadow-[inset_0_0_0_1px_rgb(255_255_255/55%),0_10px_22px_-14px_rgb(0_0_0/70%)] transition-[filter,transform] duration-150 ease-out hover:brightness-[1.06] active:scale-[0.97]';
  return { Bronze: `${metal.Bronze} ${press}`, Prata: `${metal.Prata} ${press}`, Ouro: `${metal.Ouro} ${press}`, Diamante: `${metal.Diamante} ${press}` };
})();
