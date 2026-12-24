import { ExternalLink } from 'lucide-react';
import type { MouseEvent } from 'react';
import { companyFileAddress, getCompanyAdministrationId, type TenantBranding } from './api';
import CertificatePreview from './certificate/CertificatePreview';
import CertificateSlotCard from './certificate/CertificateSlotCard';
import { slots } from './certificate/certificateSlots';
import { useCertificateDraft } from './certificate/useCertificateDraft';
import LoadingState from './LoadingState';
import { Button } from '@/components/ui/button';
import { Page, PageHeader, PageContent } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import { getErrorMessage } from '@/lib/errorMessage';

const samplePdf = '/api/tenant/certificate-template/preview';

/** `embedded`: inside the Certificado tab of the Identidade visual page, which has the header. */
export default function CertificateTemplatePage({ tenant, embedded = false }: { tenant: TenantBranding; embedded?: boolean }) {
  const certificate = useCertificateDraft();
  const { saved, busy, reading, error, setError, notice, preview, changed, working, reset, save } = certificate;

  // the operator inside a company: the link alone cannot say which company, so the PDF is fetched and then opened
  async function openSample(event: MouseEvent<HTMLAnchorElement>) {
    if (!getCompanyAdministrationId()) return;
    event.preventDefault();
    const tab = window.open('', '_blank');
    try {
      const address = await companyFileAddress(samplePdf);
      if (tab) tab.location.href = address; else window.location.href = address;
    } catch (failure) {
      tab?.close();
      setError(getErrorMessage(failure, 'Não foi possível abrir o PDF de exemplo.'));
    }
  }

  const content = <>
        {saved === null && !error && <LoadingState>Carregando certificado...</LoadingState>}
        {saved === null && error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}

        {saved !== null && (
          <form data-write className="grid items-start gap-5 xl:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]" onSubmit={(event) => void save(event)}>
            <div className="grid min-w-0 gap-4">
              {slots.map((definition) => <CertificateSlotCard certificate={certificate} definition={definition} key={definition.slot} />)}

              <div className="grid gap-3">
                {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
                {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
                <p className={cn('m-0 inline-flex items-center gap-2 text-sm text-muted-foreground', changed && 'text-warning')} role="status">
                  <span aria-hidden="true">{changed ? '●' : '✓'}</span>
                  {changed ? 'Alterações não publicadas' : 'Certificado publicado'}
                </p>
                {changed && (
                  <div className="flex flex-wrap gap-2">
                    <Button data-write aria-busy={working} disabled={working} type="submit">
                      {busy ? 'Salvando...' : reading ? 'Lendo arquivo...' : 'Salvar certificado'}
                    </Button>
                    <Button data-write disabled={working} onClick={reset} variant="outline">Descartar alterações</Button>
                  </div>
                )}
              </div>
            </div>

            <aside aria-label="Prévia do certificado" className="grid min-w-0 gap-3 xl:sticky xl:top-24">
              <div className="flex items-start justify-between gap-3">
                <div className="grid gap-1">
                  <h2 className="m-0 text-base font-semibold">Prévia ao vivo</h2>
                  <p className="m-0 text-sm text-muted-foreground">O certificado como o colaborador recebe, com dados de exemplo.</p>
                </div>
                <span className="inline-flex items-center gap-1.5 rounded-full border border-border bg-card px-2.5 py-1 text-[0.6875rem] font-bold tracking-wider text-primary">
                  <span aria-hidden="true" className="size-1.5 rounded-full bg-primary" />AO VIVO
                </span>
              </div>
              {/* the sheet itself, as it is issued: A4 standing, with its own edges, on the background of the page */}
              <div className="mx-auto aspect-[595/842] w-full max-w-[26rem] overflow-hidden rounded-sm border border-border bg-white shadow-card-hover" data-testid="certificate-sheet">
                <CertificatePreview
                  companyName={tenant.tenantName}
                  cover={preview('cover')}
                  emblem={preview('emblem')}
                  footer={preview('footer')}
                  logo={saved.logoReference}
                />
              </div>
              {changed
                ? <p className="m-0 text-xs text-muted-foreground">Salve para abrir o PDF de exemplo com este modelo.</p>
                : <a className="inline-flex w-fit items-center gap-1.5 text-sm font-semibold text-primary" href={samplePdf} onClick={(event) => void openSample(event)} rel="noreferrer" target="_blank">
                  <ExternalLink aria-hidden="true" className="size-4" /> Abrir PDF de exemplo
                </a>}
              <p className="m-0 text-xs text-muted-foreground">Os certificados já emitidos mantêm as imagens que tinham. As que faltavam aparecem neles ao baixar de novo.</p>
            </aside>
          </form>
        )}
  </>;
  if (embedded) return content;
  return (
    <PageContent>
      <Page>
        <PageHeader
          description="Personalize o certificado que os colaboradores recebem ao concluir um treinamento."
          eyebrow="PORTAL DA EMPRESA"
          title="Modelo do certificado"
        />
        {content}
      </Page>
    </PageContent>
  );
}
