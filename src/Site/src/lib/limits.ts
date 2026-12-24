/**
 * How far the server lets each thing go: the site's forms stop there, before the trip. LimitsOnBothSidesTests compares
 * every line with the server's.
 */
export const limits = {
  name: 120,
  email: 200,
  companyName: 150,
  quoteCompany: 200,
  quotePeople: 100_000,
  shortestPassword: 8,
  longestPassword: 128,
} as const;
