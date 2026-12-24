import { useState, type FormEvent } from 'react';
import { saveTenantAppearance, type TenantBranding } from '../api';
import { isBrandColor, shownPrimary } from '../branding';
import { readAsBase64 } from './readAsBase64';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';
import { useSending } from '@/lib/useSending';

interface PictureRule { types: string[]; maxBytes: number; refusal: string; unreadable: string; failed: string }

const logoRule: PictureRule = {
  types: ['image/png'], maxBytes: limits.logoBytes,
  refusal: 'Selecione uma logo PNG de até 256 KB. O arquivo anterior foi mantido.',
  unreadable: 'Não foi possível ler a logo. Selecione o arquivo novamente.', failed: 'Não foi possível ler a logo.',
};
const bannerRule: PictureRule = {
  types: ['image/png', 'image/jpeg', 'image/webp'], maxBytes: limits.bannerBytes,
  refusal: 'Selecione uma capa PNG, JPEG ou WebP de até 1,5 MB. O arquivo anterior foi mantido.',
  unreadable: 'Não foi possível ler a capa. Selecione o arquivo novamente.', failed: 'Não foi possível ler a capa.',
};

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
  const { busy, error, setError, send } = useSending();
  const [reading, setReading] = useState(false);
  const [notice, setNotice] = useState('');

  const colorsValid = isBrandColor(primary) && isBrandColor(secondary);
  const hasBanner = Boolean(tenant.bannerReference);
  const changed = primary.toUpperCase() !== shownPrimary(tenant.primaryColor).toUpperCase()
    || secondary.toUpperCase() !== tenant.secondaryColor.toUpperCase()
    || logoBase64 !== null || (removeLogo && tenant.logoReference !== null)
    || bannerBase64 !== null || (removeBanner && hasBanner);

  /** Forgets the pictures chosen and not published, and empties the file fields. */
  function clearPictures() {
    setLogoBase64(null); setRemoveLogo(false); setLogoName('');
    setBannerBase64(null); setRemoveBanner(false); setBannerName('');
    setFileVersion((value) => value + 1);
  }

  function reset() {
    setPrimary(shownPrimary(tenant.primaryColor)); setSecondary(tenant.secondaryColor);
    clearPictures(); setError(''); setNotice('');
  }

  /** One picked file: refused when the rule does not take it, otherwise read and kept in the draft. */
  async function readPicture(file: File | undefined, rule: PictureRule, keep: (base64: string, picked: File) => void) {
    setError(''); setNotice('');
    if (!file) return;
    if (!rule.types.includes(file.type) || file.size < 1 || file.size > rule.maxBytes) {
      setError(rule.refusal);
      return;
    }
    setReading(true);
    try {
      keep(await readAsBase64(file, rule.unreadable), file);
    } catch (failure) {
      setError(getErrorMessage(failure, rule.failed));
    } finally { setReading(false); }
  }

  const readLogo = (file?: File) => readPicture(file, logoRule, (base64, picked) => {
    setLogoBase64(base64); setLogoType(picked.type); setRemoveLogo(false); setLogoName(picked.name);
  });
  const readBanner = (file?: File) => readPicture(file, bannerRule, (base64, picked) => {
    setBannerBase64(base64); setBannerType(picked.type); setRemoveBanner(false); setBannerName(picked.name);
  });

  async function save(event: FormEvent) {
    event.preventDefault();
    if (!colorsValid) {
      setError('Use cores no formato #RRGGBB.');
      return;
    }
    setNotice('');
    await send(async () => {
      const saved = await store({
        primaryColor: primary.toUpperCase(), secondaryColor: secondary.toUpperCase(),
        logoBase64, removeLogo, bannerBase64, removeBanner,
      });
      onSaved(saved); setPrimary(shownPrimary(saved.primaryColor)); setSecondary(saved.secondaryColor);
      clearPictures();
      setNotice('Identidade visual salva. O login e o portal da empresa já usam a nova aparência.');
    }, 'Não foi possível salvar. Suas alterações continuam na prévia.');
  }

  return {
    primary, setPrimary, secondary, setSecondary, logoBase64, setLogoBase64, logoType, removeLogo, setRemoveLogo, logoName, setLogoName,
    bannerBase64, setBannerBase64, bannerType, removeBanner, setRemoveBanner, bannerName, setBannerName, fileVersion, setFileVersion,
    busy, reading, error, notice, setNotice, colorsValid, changed, reset, readLogo, readBanner, save,
  };
}
