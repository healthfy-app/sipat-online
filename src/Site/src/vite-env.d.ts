/**
 * The site's settings: .env in every mode, .env.production only in vite build. Vite writes each of them into the site's
 * JavaScript, so they are public by nature.
 */
interface ImportMetaEnv {
  /** PostHog's write-only project key; without it (npm run dev), the funnel sends nothing. */
  readonly VITE_POSTHOG_TOKEN?: string;
  /** PostHog's own address, for its links; set beside the token. */
  readonly VITE_POSTHOG_UI_HOST?: string;
  /** The sales conversation on WhatsApp, up to the phone number; the message goes after it. */
  readonly VITE_WHATSAPP: string;
  /** The e-mail of SIPAT Online. */
  readonly VITE_CONTACT_EMAIL: string;
  /** Who sells and invoices: the legal name, the CNPJ, the city registration and the address of SIPAT Online. */
  readonly VITE_COMPANY_LEGAL_NAME: string;
  readonly VITE_COMPANY_CNPJ: string;
  readonly VITE_COMPANY_CITY_REGISTRATION: string;
  readonly VITE_COMPANY_ADDRESS: string;
  /** The data protection officer (LGPD, art. 41). */
  readonly VITE_PRIVACY_OFFICER: string;
  /** The official texts the page "O que é a SIPAT" cites: NR-5, its harassment update, Lei 14.457/2022 and NR-1. */
  readonly VITE_LAW_NR5: string;
  readonly VITE_LAW_NR5_HARASSMENT: string;
  readonly VITE_LAW_14457: string;
  readonly VITE_LAW_NR1: string;
  readonly VITE_LAW_NR5_1983: string;
  /** The Receita's record of a company; the CNPJ's 14 characters go at the end. */
  readonly VITE_CNPJ_LOOKUP: string;
  /** A portal of the local platform, with {empresa} where the company's key goes. */
  readonly VITE_LOCAL_PORTAL: string;
}
