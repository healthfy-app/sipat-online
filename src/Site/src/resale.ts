import { bracketOf, priceOf, type Bracket, type PlanName, type Price } from './plans';

/**
 * What a partner (a reseller) pays for a SIPAT of a company of its own: the owners' "Preço Revenda", which is the table
 * the site had until 18/12/2026 (taken from the site's own history, value by value). The partner sells at the price of
 * the page (plans.ts), or at its own, and the difference is its margin. The server charges this same table
 * (PlanPrices.ResaleValues) and a test keeps the two equal.
 */
export const resalePrices: Record<PlanName, Record<Bracket, number>> = {
  Bronze: {
    50: 325, 100: 650, 150: 837, 200: 1002, 250: 1153, 300: 1293, 350: 1421, 400: 1548, 450: 1665, 500: 1780,
    600: 1992, 700: 2191, 800: 2384, 900: 2565, 1000: 2740,
    1500: 3540, 2000: 4220,
  },
  Prata: {
    50: 350, 100: 700, 150: 909, 200: 1096, 250: 1265, 300: 1422, 350: 1572, 400: 1712, 450: 1850, 500: 1980,
    600: 2226, 700: 2457, 800: 2680, 900: 2889, 1000: 3100,
    1500: 4020, 2000: 4840,
  },
  Ouro: {
    50: 375, 100: 750, 150: 981, 200: 1186, 250: 1375, 300: 1551, 350: 1719, 400: 1880, 450: 2030, 500: 2175,
    600: 2454, 700: 2723, 800: 2968, 900: 3213, 1000: 3450,
    1500: 4500, 2000: 5460,
  },
  Diamante: {
    50: 400, 100: 800, 150: 1052, 200: 1278, 250: 1485, 300: 1680, 350: 1866, 400: 2040, 450: 2210, 500: 2375,
    600: 2682, 700: 2982, 800: 3264, 900: 3528, 1000: 3790,
    1500: 4980, 2000: 6060,
  },
};

export function resaleOf(plan: PlanName, people: number): Price {
  const top = bracketOf(people);
  return top ? { kind: 'value', value: resalePrices[plan][top] } : { kind: 'proposal' };
}

/** What stays with the partner when it sells at the page's price: the value and its share of that price, or null above the last bracket. */
export function marginOf(plan: PlanName, people: number): { value: number; share: number } | null {
  const pays = resaleOf(plan, people);
  const sells = priceOf(plan, people, 'cliente');
  if (pays.kind !== 'value' || sells.kind !== 'value') return null;
  return { value: sells.value - pays.value, share: Math.round(((sells.value - pays.value) / sells.value) * 100) };
}
