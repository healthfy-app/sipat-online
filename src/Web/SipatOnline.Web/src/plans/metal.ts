import type { CompanyPlan } from '@/api';

/**
 * The metal of each plan: whatever sells a plan (its button, its lock, the line that says where a thing is available)
 * is made of it. Prata is silver, Ouro is gold and Diamante is diamond, everywhere.
 */
export const metal: Record<CompanyPlan, string> = {
  Bronze: 'bg-linear-to-br from-[#f7dcc0] via-[#e0a672] to-[#c38450] text-[#3d1f08]',
  Prata: 'bg-linear-to-br from-[#fafbfc] via-[#d6dde3] to-[#aab6c0] text-[#1b2733]',
  Ouro: 'bg-linear-to-br from-[#ffedbd] via-[#ffd166] to-[#eab02a] text-[#3d2c00]',
  Diamante: 'bg-linear-to-br from-[#effaff] via-[#a6e1fb] to-[#4fb9ea] text-[#06364f]',
};

/** The metal as something to press: a thin light edge, and a little more light under the pointer. */
export const metalButton: Record<CompanyPlan, string> = (() => {
  const press = 'shadow-[inset_0_0_0_1px_rgb(255_255_255/55%),0_10px_22px_-14px_rgb(0_0_0/70%)] transition-[filter,transform] duration-150 ease-out hover:brightness-[1.06] active:scale-[0.97]';
  return { Bronze: `${metal.Bronze} ${press}`, Prata: `${metal.Prata} ${press}`, Ouro: `${metal.Ouro} ${press}`, Diamante: `${metal.Diamante} ${press}` };
})();
