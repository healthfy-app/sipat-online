import { siteLanguage } from './language';

/**
 * Starts the site in the language chosen on this device. Portuguese does nothing at all; another language loads its
 * dictionary (a file of its own, fetched only then) and lays it over the page.
 */
export async function startSiteLanguage(): Promise<void> {
  const language = siteLanguage();
  document.documentElement.lang = language;
  if (language === 'pt-BR') return;
  try {
    const [{ default: dictionary }, { createTranslator }, { translatePage }] = await Promise.all([
      import('./es'), import('./translate'), import('./domTranslator'),
    ]);
    translatePage(createTranslator(dictionary));
  } catch {
    // without the dictionary (a failed download) the site simply stays in Portuguese
  }
}
