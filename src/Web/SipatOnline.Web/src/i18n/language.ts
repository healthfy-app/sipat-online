/** The languages the site can be read in. Portuguese is how every screen is written; the others are laid over it. */
export type SiteLanguage = 'pt-BR' | 'es';

const key = 'sipat.language';

/** The language this device reads the site in: the one chosen here, else Portuguese. */
export function siteLanguage(): SiteLanguage {
  try {
    return window.localStorage.getItem(key) === 'es' ? 'es' : 'pt-BR';
  } catch {
    return 'pt-BR';
  }
}

/**
 * Chooses the language and loads the page again in it. A fresh load, not a swap in place: every screen, date and
 * message starts in one language, and Portuguese comes back exactly as it was written.
 */
export function chooseSiteLanguage(language: SiteLanguage): void {
  if (language === siteLanguage()) return;
  try {
    window.localStorage.setItem(key, language);
  } catch {
    return; // a browser that keeps nothing stays in Portuguese
  }
  window.location.reload();
}
