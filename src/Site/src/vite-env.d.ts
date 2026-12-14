/**
 * The site's settings: .env in every mode, .env.production only in vite build. Vite writes each of them into the site's
 * JavaScript, so they are public by nature.
 */
interface ImportMetaEnv {
  /** The sales conversation on WhatsApp, up to the phone number; the message goes after it. */
  readonly VITE_WHATSAPP: string;
  /** The phone someone answers, with the country and the area in front: "+5521...". */
  readonly VITE_PHONE: string;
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
  /** PicPay, asked by the buyer's browser: the brand of a card (its first six digits go at the end) and the token that stands for a typed card. */
  readonly VITE_PICPAY_CARD_BRAND: string;
  readonly VITE_PICPAY_CARD_TOKEN: string;
  /** Google Ads: the account ("AW-…", empty = nothing is measured), the label of each action, the host that measures and the tag. */
  readonly VITE_GOOGLE_ADS_ID: string;
  readonly VITE_GOOGLE_ADS_QUOTE: string;
  readonly VITE_GOOGLE_ADS_CONTACT: string;
  readonly VITE_GOOGLE_ADS_PURCHASE: string;
  readonly VITE_GOOGLE_ADS_HOST: string;
  readonly VITE_GOOGLE_TAG: string;
}
