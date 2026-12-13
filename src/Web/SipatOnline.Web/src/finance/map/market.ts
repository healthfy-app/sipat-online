// The IBGE's count of business establishments by size, state by state: Cadastro Central de Empresas (CEMPRE), SIDRA table
// 9529, "número de unidades locais", "entidades empresariais", every activity, year 2024. Read on 13/12/2026 from the
// address kept in sources.json (market.data). The IBGE publishes a new year once a year: read it again and replace the numbers.

/** The year the numbers are of. */
export const marketYear = 2024;

/**
 * The establishments that can hold a SIPAT, small and medium: `small` has 20 to 99 people at work, `medium` 100 to
 * 499. Twenty is where the NR-5 starts asking for a CIPA in the riskier activities; in the others it starts at 51 or
 * 81, so this is the widest reading of the market, not a count of who is obliged.
 */
export const market: Record<string, { small: number; medium: number }> = {
  AC: { small: 594, medium: 101 },
  AL: { small: 2520, medium: 352 },
  AM: { small: 2905, medium: 630 },
  AP: { small: 576, medium: 101 },
  BA: { small: 11349, medium: 1551 },
  CE: { small: 8019, medium: 1196 },
  DF: { small: 4633, medium: 719 },
  ES: { small: 5447, medium: 847 },
  GO: { small: 9029, medium: 1142 },
  MA: { small: 3539, medium: 524 },
  MG: { small: 26912, medium: 4131 },
  MS: { small: 3673, medium: 471 },
  MT: { small: 5681, medium: 735 },
  PA: { small: 5532, medium: 831 },
  PB: { small: 2969, medium: 407 },
  PE: { small: 8543, medium: 1263 },
  PI: { small: 2177, medium: 303 },
  PR: { small: 19257, medium: 2899 },
  RJ: { small: 22981, medium: 3278 },
  RN: { small: 3281, medium: 432 },
  RO: { small: 1771, medium: 239 },
  RR: { small: 530, medium: 68 },
  RS: { small: 16794, medium: 2497 },
  SC: { small: 15800, medium: 2406 },
  SE: { small: 1977, medium: 271 },
  SP: { small: 79352, medium: 13117 },
  TO: { small: 1468, medium: 169 },
};
