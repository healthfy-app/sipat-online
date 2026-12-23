import { useState, type FormEvent } from 'react';
import { saveTenantAppearance, type TenantBranding } from '../api';
import { isBrandColor, shownPrimary } from '../branding';
import { readAsBase64 } from './readAsBase64';

const maxLogoBytes = 256 * 1024;
const maxBannerBytes = 1_500_000;
const bannerTypes = ['image/png', 'image/jpeg', 'image/webp'];

/** The look being edited: what was chosen and not saved yet, reading the files and saving. */
export function useAppearanceDraft(tenant: TenantBranding, onSaved: (tenant: TenantBranding) => void, store: typeof saveTenantAppearance) {
  const [primary, setPrimary] = useState(shownPrimary(tenant.primaryColor));
  const [secondary, setSecondary] = useState(tenant.secondaryColor);
  const [logoBase64, setLogoBase64] = useState<string | null>(null);
  const [logoType, setLogoType] = useState('image/png');
  const [removeLogo, setRemoveLogo] = useState(false);
  const [logoName, setLogoName] = useState('');
  const [bannerBase64, setBannerBase64] = useState<string | null>(null);
  const [bannerType, setBannerType] = useState('image/png');
  const [removeBanner, setRemoveBanner] = useState(false);
  const [bannerName, setBannerName] = useState('');
  const [fileVersion, setFileVersion] = useState(0);
  const [busy, setBusy] = useState(false);
  const [reading, setReading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const colorsValid = isBrandColor(primary) && isBrandColor(secondary);
  const hasBanner = Boolean(tenant.bannerReference);
  const changed = primary.toUpperCase() !== shownPrimary(tenant.primaryColor).toUpperCase()
    || secondary.toUpperCase() !== tenant.secondaryColor.toUpperCase()
    || logoBase64 !== null || (removeLogo && tenant.logoReference !== null)
    || bannerBase64 !== null || (removeBanner && hasBanner);

  function reset() {
    setPrimary(shownPrimary(tenant.primaryColor)); setSecondary(tenant.secondaryColor);
    setLogoBase64(null); setRemoveLogo(false); setLogoName('');
    setBannerBase64(null); setRemoveBanner(false); setBannerName('');
    setFileVersion((value) => value + 1); setError(''); setNotice('');
  }

  async function readLogo(file?: File) {
    setError(''); setNotice('');
    if (!file) return;
    if (file.type !== 'image/png' || file.size < 1 || file.size > maxLogoBytes) {
      setError('Selecione uma logo PNG de até 256 KB. O arquivo anterior foi mantido.');
      return;
    }
    setReading(true);
    try {
      setLogoBase64(await readAsBase64(file, 'Não foi possível ler a logo. Selecione o arquivo novamente.'));
      setLogoType(file.type); setRemoveLogo(false); setLogoName(file.name);
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Não foi possível ler a logo.');
    } finally { setReading(false); }
  }

  async function readBanner(file?: File) {
    setError(''); setNotice('');
    if (!file) return;
    if (!bannerTypes.includes(file.type) || file.size < 1 || file.size > maxBannerBytes) {
      setError('Selecione uma capa PNG, JPEG ou WebP de até 1,5 MB. O arquivo anterior foi mantido.');
      return;
    }
    setReading(true);
    try {
      setBannerBase64(await readAsBase64(file, 'Não foi possível ler a capa. Selecione o arquivo novamente.'));
      setBannerType(file.type); setRemoveBanner(false); setBannerName(file.name);
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Não foi possível ler a capa.');
    } finally { setReading(false); }
  }

  async function save(event: FormEvent) {
    event.preventDefault();
    if (!colorsValid) {
      setError('Use cores no formato #RRGGBB.');
      return;
    }
    setBusy(true); setError(''); setNotice('');
    try {
      const saved = await store({
        primaryColor: primary.toUpperCase(), secondaryColor: secondary.toUpperCase(),
        logoBase64, removeLogo, bannerBase64, removeBanner,
      });
      onSaved(saved); setPrimary(shownPrimary(saved.primaryColor)); setSecondary(saved.secondaryColor);
      setLogoBase64(null); setRemoveLogo(false); setLogoName('');
      setBannerBase64(null); setRemoveBanner(false); setBannerName('');
      setFileVersion((value) => value + 1);
      setNotice('Identidade visual salva. O login e o portal da empresa já usam a nova aparência.');
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : 'Não foi possível salvar. Suas alterações continuam na prévia.');
    } finally { setBusy(false); }
  }

  return {
    primary, setPrimary, secondary, setSecondary, logoBase64, setLogoBase64, logoType, removeLogo, setRemoveLogo, logoName, setLogoName,
    bannerBase64, setBannerBase64, bannerType, removeBanner, setRemoveBanner, bannerName, setBannerName, fileVersion, setFileVersion,
    busy, reading, error, notice, setNotice, colorsValid, changed, reset, readLogo, readBanner, save,
  };
}
