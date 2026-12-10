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
  /** The Receita's record of a company; the CNPJ's 14 characters go at the end. */
  readonly VITE_CNPJ_LOOKUP: string;
  /** A portal of the local platform, with {empresa} where the company's key goes. */
  readonly VITE_LOCAL_PORTAL: string;
}
