import { orderPage } from '../checkout/ticket';
import { phone } from './contact';

/**
 * What the ads of Google brought to the site: a quote, a contact and a purchase, told to Google Ads (VITE_GOOGLE_ADS_* in
 * .env). Google's tag is loaded only after the visitor allows it: before that, or after a "no", nothing is asked of
 * Google and no cookie is written. No name, e-mail, phone or CNPJ goes with a conversion.
 */
const account = import.meta.env.VITE_GOOGLE_ADS_ID;
const labels = {
  quote: import.meta.env.VITE_GOOGLE_ADS_QUOTE,
  contact: import.meta.env.VITE_GOOGLE_ADS_CONTACT,
  purchase: import.meta.env.VITE_GOOGLE_ADS_PURCHASE,
};

/** Whether this site measures its ads: the account is set, and this is the site people buy from, not a test one. */
export const measuresAds = account !== '' && window.location.hostname.replace(/^www\./, '') === import.meta.env.VITE_GOOGLE_ADS_HOST;

type Choice = 'yes' | 'no';
const name = 'sipat-anuncios';
/** For a browser that keeps nothing: the answer lasts while the page is open. */
let current: Choice | null = null;

export function adsChoice(): Choice | null {
  if (current) return current;
  try {
    const kept = localStorage.getItem(name);
    return kept === 'yes' || kept === 'no' ? kept : null;
  } catch { return null; }
}

/** Keeps the visitor's answer. A "no" after a "yes" erases the tag's cookies and opens the page again without it. */
export function chooseAds(choice: Choice) {
  current = choice;
  try { localStorage.setItem(name, choice); } catch { /* the page itself still holds it */ }
  if (choice === 'yes') load();
  else if (loaded) {
    tag('consent', 'update', { ad_storage: 'denied', ad_user_data: 'denied' });
    forgetCookies();
    window.location.reload();
  }
}

declare global {
  interface Window { dataLayer?: unknown[] }
}

/** The tag's own queue takes the `arguments` object of a call, and not an array: it is how Google tells a command apart. */
function tag(..._command: unknown[]) {
  (window.dataLayer ??= []).push(arguments);
}

let loaded = false;

function load() {
  if (loaded) return;
  loaded = true;
  // the visitor allowed the measure of the ads, and not ads that follow them around, nor a reading of the pages
  tag('consent', 'default', { ad_storage: 'granted', ad_user_data: 'granted', ad_personalization: 'denied', analytics_storage: 'denied' });
  tag('js', new Date());
  // the tag may not look for an e-mail or a phone in the forms, whatever the account is set to
  tag('config', account, { allow_enhanced_conversions: false });
  const script = document.createElement('script');
  script.async = true;
  script.src = `${import.meta.env.VITE_GOOGLE_TAG}${account}`;
  document.head.append(script);
}

/** The tag's cookies (_gcl_…) are written for the whole domain. */
function forgetCookies() {
  const domains = ['', `; domain=${window.location.hostname}`, `; domain=.${import.meta.env.VITE_GOOGLE_ADS_HOST}`];
  for (const cookie of document.cookie.split('; ')) {
    const key = cookie.split('=')[0];
    if (key.startsWith('_gcl')) for (const domain of domains) document.cookie = `${key}=; max-age=0; path=/${domain}`;
  }
}

/** Tells Google Ads of a conversion. With the same `id` it is counted once, however many times it is told. */
export function converted(what: keyof typeof labels, details: { id?: string; value?: number } = {}) {
  if (!loaded || adsChoice() !== 'yes' || !labels[what]) return;
  tag('event', 'conversion', {
    send_to: `${account}/${labels[what]}`,
    ...(details.value === undefined ? {} : { value: details.value, currency: 'BRL' }),
    ...(details.id ? { transaction_id: details.id } : {}),
  });
}

/** Starts with the page: the tag, for who already allowed it, and the clicks on the WhatsApp and on the phone. */
export function startAds() {
  if (!measuresAds) return;
  if (adsChoice() === 'yes') load();
  document.addEventListener('click', event => {
    const link = event.target instanceof Element ? event.target.closest('a') : null;
    const address = link?.getAttribute('href') ?? '';
    // on the page of an order it is a buyer asking for help, and not a new contact
    if ((address === phone || address.startsWith(import.meta.env.VITE_WHATSAPP)) && window.location.pathname !== orderPage) converted('contact');
  });
}
