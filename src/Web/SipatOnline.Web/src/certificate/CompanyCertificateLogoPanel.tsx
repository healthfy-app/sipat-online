import { useEffect, useEffectEvent, useRef, useState } from 'react';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';
import { getCompanyCertificateLogo, saveCompanyCertificateLogo } from '@/api';
import CourseDialog from '@/components/CourseDialog';
import { classicButton } from '@/components/ui/button';
import { ErrorNote } from '@/components/ui/note';
import LoadingState from '@/components/LoadingState';
import { companyCertificateLogoUrl } from '@/api/certificates';

const fileInput = 'min-h-9 w-full rounded-md border border-border bg-card px-3 py-0 text-[0.875rem] text-foreground [transition:border-color_120ms_ease,box-shadow_120ms_ease] focus:border-primary focus:shadow-[0_0_0_3px_color-mix(in_srgb,var(--brand-primary)_15%,transparent)] focus:outline-none';

/**
 * The company's logo for its certificates. By default it brings its own button; when `openRequest` is given the
 * page opens it from elsewhere (a menu) by increasing that number, and no button is drawn.
 */
export default function CompanyCertificateLogoPanel({ companyId, openRequest }: { companyId: string; openRequest?: number }) {
  const [open, setOpen] = useState(false);
  const [configured, setConfigured] = useState(false);
  const [file, setFile] = useState<File | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [version, setVersion] = useState(0);

  async function load() {
    setOpen(true); setBusy(true); setError(''); setNotice(''); setFile(null);
    try { setConfigured((await getCompanyCertificateLogo(companyId)).configured); }
    catch (failure) { setError(getErrorMessage(failure, 'Não foi possível carregar a logo.')); }
    finally { setBusy(false); }
  }
  async function save() {
    if (!file) return;
    setBusy(true); setError(''); setNotice('');
    try {
      await saveCompanyCertificateLogo(companyId, file);
      setConfigured(true); setVersion(value => value + 1); setFile(null);
      setNotice('Logo salva. Os próximos certificados usarão a identidade desta empresa. Documentos já emitidos não mudam.');
    } catch (failure) { setError(getErrorMessage(failure, 'Não foi possível salvar a logo.')); }
    finally { setBusy(false); }
  }
  // only a new request opens it; load reads the current company when it runs
  const openFromElsewhere = useEffectEvent(() => void load());
  const handledRequest = useRef(openRequest ?? 0);
  useEffect(() => {
    if (openRequest === undefined || openRequest === handledRequest.current) return;
    handledRequest.current = openRequest;
    openFromElsewhere();
  }, [openRequest]);

  return <>
    {openRequest === undefined && <button className={classicButton({ variant: 'secondary' })} onClick={() => void load()} type="button">Logo do certificado</button>}
    {open && <CourseDialog busy={busy} onClose={() => setOpen(false)} title="Logo da empresa no certificado">
      <p>Envie a logo oficial da empresa contratante. Ela será incorporada ao PDF, sem depender de links externos.</p>
      {configured && <figure className="mx-0 my-[20px] rounded-[12px] border border-edge bg-white p-[20px]"><img
        alt="Logo da empresa cadastrada para os certificados"
        className="block h-[96px] w-full max-w-[260px] object-contain object-left"
        src={companyCertificateLogoUrl(companyId, version)}
        onError={() => setError('Não foi possível exibir a logo cadastrada. Tente recarregar ou enviar o arquivo novamente.')} /></figure>}
      {busy && <LoadingState compact>Processando logo...</LoadingState>}
      {error && <ErrorNote framed><p>{error}</p>
        <button className={classicButton({ variant: 'quiet' })} onClick={() => void load()} disabled={busy} type="button">Recarregar logo</button></ErrorNote>}
      {notice && <p role="status">{notice}</p>}
      <form className="mt-[1.4375rem] grid grid-cols-[1fr] gap-x-[1.125rem] gap-y-[0.9375rem]" onSubmit={event => { event.preventDefault(); void save(); }}>
        <div className="grid content-start gap-1.5 max-[681px]:col-start-1"><label className="m-0 text-[0.8125rem] font-semibold text-foreground" htmlFor="certificate-company-logo">Arquivo da logo (PNG)</label>
          <input accept=".png,image/png" className={fileInput} disabled={busy} id="certificate-company-logo" key={version}
            onChange={event => {
              const selected = event.target.files?.[0] ?? null;
              setNotice(''); setError(''); setFile(null);
              if (!selected) return;
              if (selected.type !== 'image/png' || selected.size < 1 || selected.size > limits.logoBytes) {
                setError('Selecione uma imagem PNG de até 256 KB.'); return;
              }
              setFile(selected);
            }} type="file" aria-describedby="certificate-logo-hint" />
          <p className="text-[0.75rem] leading-[1.4] text-muted-foreground" id="certificate-logo-hint">Até 256 KB e 2000 × 2000 pixels. Prefira fundo transparente e espaço livre ao redor da marca.</p>
        </div>
        <button className={classicButton({ variant: 'primary' })} disabled={busy || !file} type="submit">Salvar logo do certificado</button>
      </form>
    </CourseDialog>}
  </>;
}
