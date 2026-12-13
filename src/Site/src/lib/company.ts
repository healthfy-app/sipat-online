/** The company behind SIPAT Online, which sells and invoices (VITE_COMPANY_* in .env). */
export const company = {
  legalName: import.meta.env.VITE_COMPANY_LEGAL_NAME,
  cnpj: import.meta.env.VITE_COMPANY_CNPJ,
  cityRegistration: import.meta.env.VITE_COMPANY_CITY_REGISTRATION,
  address: import.meta.env.VITE_COMPANY_ADDRESS,
  privacyOfficer: import.meta.env.VITE_PRIVACY_OFFICER,
} as const;

/** The page with the company's registration, for whoever registers a supplier (src/company). */
export const companyPage = '/dados-cadastrais';

/** The site's own privacy notice (src/privacy). */
export const privacyPage = '/privacidade';
