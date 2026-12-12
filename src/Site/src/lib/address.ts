/** The names a company cannot take for its address: they are the platform's own (the server's TenantKey says the same). */
export const reservedKeys = ['api', 'admin', 'app', 'aspire', 'videos', 'www', 'ops'];

/** "Boa Safra Alimentos" → "boa-safra-alimentos": what a name gives as the address of the company's portal. */
export function keyFrom(text: string): string {
  return text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase()
    .replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 63).replace(/-+$/, '');
}

/** The platform's rule: a-z, 0-9 and hyphen, up to 63, starting and ending with a letter or a digit, and not a reserved name. */
export const isKey = (key: string) => /^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$/.test(key) && !reservedKeys.includes(key);

/**
 * Where the portals are, as this site sees it: on sipatonline.com they are its subdomains, on the same protocol; on this
 * computer they are the local platform of docker-local.ps1 (VITE_LOCAL_PORTAL in .env).
 */
function portals(): { origin: (key: string) => string; shown: string } {
  const host = window.location.hostname.toLowerCase();
  if (host === 'localhost' || host === '127.0.0.1' || host.endsWith('.localhost')) {
    return { origin: key => import.meta.env.VITE_LOCAL_PORTAL.replace('{empresa}', key), shown: 'sipatonline.com' };
  }
  const domain = host.replace(/^www\./, '');
  return { origin: key => `${window.location.protocol}//${key}.${domain}`, shown: domain };
}

/** The address of a company's portal: https://boa-safra.sipatonline.com */
export const portalAddress = (key: string) => portals().origin(key);

/** The domain the screens write after a company's name: boa-safra + .sipatonline.com */
export const portalDomain = () => portals().shown;

/** The legal notice and privacy policy of the platform (LGPD), on the operation's address. */
export const privacyAddress = () => `${portals().origin('ops')}/privacidade`;
