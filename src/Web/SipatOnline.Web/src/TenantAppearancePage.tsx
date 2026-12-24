import { useState } from 'react';
import { saveTenantAppearance, type TenantBranding } from './api';
import AppearancePreview from './appearance/AppearancePreview';
import BannerCard from './appearance/BannerCard';
import ColorField from './appearance/ColorField';
import LogoCard from './appearance/LogoCard';
import { useAppearanceDraft } from './appearance/useAppearanceDraft';
import { useImageRatio } from './appearance/useImageRatio';
import { shownPrimary, tenantTheme } from './branding';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Page, PageHeader, PageContent } from '@/components/ui/page';
import { cn } from '@/lib/utils';

/** `embedded`: inside a tab of the Identidade visual page, which has the header. `store`: where the look is kept (a partner keeps its own). */
export default function TenantAppearancePage({ tenant, onSaved, embedded = false, store = saveTenantAppearance }: {
  tenant: TenantBranding;
  onSaved: (tenant: TenantBranding) => void;
  embedded?: boolean; store?: typeof saveTenantAppearance;
}) {
  const draft = useAppearanceDraft(tenant, onSaved, store);
  const {
    primary, setPrimary, secondary, setSecondary, logoBase64, logoType, removeLogo, bannerBase64, bannerType, removeBanner,
    busy, reading, error, notice, colorsValid, changed, reset, save,
  } = draft;
  const previewLogo = removeLogo ? null : logoBase64 ? `data:${logoType};base64,${logoBase64}` : tenant.logoReference;
  const previewBanner = removeBanner ? null : bannerBase64 ? `data:${bannerType};base64,${bannerBase64}` : tenant.bannerReference ?? null;
  const bannerRatio = useImageRatio(previewBanner);
  // the room around a piece that is not square takes the colour of the piece's own edge, as on the login
  const [bannerEdge, setBannerEdge] = useState<string | null>(null);
  const bannerBackdrop = previewBanner && bannerEdge ? { background: bannerEdge } : undefined;

  const theme = tenantTheme(colorsValid ? primary : tenant.primaryColor, colorsValid ? secondary : tenant.secondaryColor);
  const working = busy || reading;

  const form = (
        <form data-write className="grid items-start gap-5 xl:grid-cols-[minmax(0,1.1fr)_minmax(0,0.9fr)]" onSubmit={(event) => void save(event)}>
          <div className="grid min-w-0 gap-4">
            <LogoCard draft={draft} previewLogo={previewLogo} working={working} />

            <BannerCard bannerBackdrop={bannerBackdrop} bannerRatio={bannerRatio} draft={draft} onEdge={setBannerEdge} previewBanner={previewBanner} working={working} />

            <Card aria-labelledby="appearance-colors-title" role="region">
              <CardHeader>
                <CardTitle id="appearance-colors-title">Cores do portal</CardTitle>
                <CardDescription>Defina a cor de destaque e a cor do texto dos botões. A prévia acompanha suas alterações.</CardDescription>
              </CardHeader>
              <CardContent>
                <div className="grid gap-4 sm:grid-cols-2">
                  <ColorField disabled={busy} fallback={shownPrimary(tenant.primaryColor)} id="primary" label="Cor principal" onChange={setPrimary} value={primary} />
                  <ColorField disabled={busy} fallback={tenant.secondaryColor} id="secondary" label="Texto dos botões" onChange={setSecondary} value={secondary} />
                </div>
                {!colorsValid && <p className="m-0 text-sm font-medium text-destructive" role="status">Use cores no formato #RRGGBB.</p>}
              </CardContent>
            </Card>

            <div className="grid gap-3">
              {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
              {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
              <p className={cn('m-0 inline-flex items-center gap-2 text-sm text-muted-foreground', changed && 'text-warning')} role="status">
                <span aria-hidden="true">{changed ? '●' : '✓'}</span>
                {changed ? 'Alterações não publicadas' : 'Identidade visual publicada'}
              </p>
              {changed && (
                <div className="flex flex-wrap gap-2">
                  <Button data-write aria-busy={working} disabled={working || !colorsValid} type="submit">
                    {busy ? 'Salvando...' : reading ? 'Lendo arquivo...' : 'Salvar identidade visual'}
                  </Button>
                  <Button data-write disabled={working} onClick={reset} variant="outline">Descartar alterações</Button>
                </div>
              )}
            </div>
          </div>

          <AppearancePreview bannerBackdrop={bannerBackdrop} previewBanner={previewBanner} previewLogo={previewLogo} tenantName={tenant.tenantName} theme={theme} />
        </form>
  );
  if (embedded) return form;
  return (
    <PageContent>
      <Page>
        <PageHeader
          description="Personalize o portal que os colaboradores da sua empresa veem."
          eyebrow="PORTAL DA EMPRESA"
          title="Identidade visual"
        />
        {form}
      </Page>
    </PageContent>
  );
}
