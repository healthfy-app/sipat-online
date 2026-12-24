import type { CSSProperties, ReactNode } from 'react';
import { cn } from '@/lib/utils';

/** How the login and the participant's portal look with what is chosen, before saving. */
export default function AppearancePreview({ tenantName, theme, previewLogo, previewBanner, bannerBackdrop }: {
  tenantName: string; theme: CSSProperties; previewLogo: string | null; previewBanner: string | null; bannerBackdrop: CSSProperties | undefined;
}) {
  return (
    <aside aria-label="Prévia da identidade visual" className="grid min-w-0 gap-4 xl:sticky xl:top-24">
      <div className="flex items-start justify-between gap-3">
        <div className="grid gap-1">
          <h2 className="m-0 text-base font-semibold">Prévia ao vivo</h2>
          <p className="m-0 text-sm text-muted-foreground">Veja como a identidade aparece para os participantes.</p>
        </div>
        <span className="inline-flex items-center gap-1.5 rounded-full border border-border bg-card px-2.5 py-1 text-[0.6875rem] font-bold tracking-wider text-primary">
          <span aria-hidden="true" className="size-1.5 rounded-full bg-primary" />AO VIVO
        </span>
      </div>

      <div className="grid min-w-0 gap-3" style={theme}>
        <PreviewFrame label="Entrada (login)">
          <div className={cn('grid h-44', previewBanner ? 'grid-cols-[11rem_1fr]' : 'grid-cols-[1.1fr_1fr]')}>
            {previewBanner ? (
              // the cover shows whole, as it was sent: no blur, nothing written over it
              <div className="grid place-items-center overflow-hidden bg-forest-deep" style={bannerBackdrop}>
                <img alt="" className="size-full object-contain" data-testid="login-preview-banner" src={previewBanner} />
              </div>
            ) : (
              <div
                className="flex flex-col justify-between gap-4 overflow-hidden p-4 text-white"
                style={{ background: 'linear-gradient(145deg, color-mix(in srgb, var(--brand-primary) 22%, var(--color-forest-deep)), var(--color-forest-deep))' }}
              >
                <span className="flex items-center gap-2 text-xs font-semibold">
                  <img alt="" className="size-6 object-contain" src={previewLogo ?? '/favicon.svg'} />
                  <span data-no-translate>{tenantName}</span>
                </span>
                <span className="text-base font-bold leading-tight">Aprender também faz parte de cuidar.</span>
              </div>
            )}
            <div className="grid content-center gap-2 bg-card p-4">
              {previewBanner && (
                <span className="flex items-center gap-2 text-xs font-semibold">
                  <img alt="" className="h-5 max-w-16 object-contain" src={previewLogo ?? '/favicon.svg'} />
                  <span data-no-translate>{tenantName}</span>
                </span>
              )}
              <span className="text-[0.625rem] font-bold tracking-wider text-primary">ACESSO SEGURO</span>
              <span className="h-6 rounded border border-border" />
              <span className="h-6 rounded border border-border" />
              <span className="grid h-7 place-items-center rounded text-[0.6875rem] font-semibold"
                style={{ background: 'var(--brand-primary)', color: 'var(--brand-secondary)' }}>Entrar no portal</span>
            </div>
          </div>
        </PreviewFrame>

        <PreviewFrame label="Portal do participante">
          <div className="flex items-center gap-2 border-b border-border px-4 py-3">
            <img alt="" className="size-6 object-contain" src={previewLogo ?? '/favicon.svg'} />
            <strong className="text-sm" data-no-translate>{tenantName}</strong>
          </div>
          <div className="grid gap-2 p-4">
            <span className="text-xs font-semibold text-primary">Meus treinamentos</span>
            <h3 className="m-0 text-xl font-semibold leading-tight">Aprender também faz parte de cuidar.</h3>
            <p className="m-0 text-sm text-muted-foreground">Os vídeos dos treinamentos da sua empresa, em um só lugar.</p>
            <span className="mt-1 inline-flex w-fit items-center gap-2 rounded-md px-3.5 py-2 text-sm font-semibold"
              style={{ background: 'var(--brand-primary)', color: 'var(--brand-secondary)' }}>
              Continuar treinamento <span aria-hidden="true">→</span>
            </span>
          </div>
        </PreviewFrame>
      </div>
      <p className="m-0 text-xs text-muted-foreground">Nome, dados e certificados não mudam. As imagens do certificado ficam na aba Certificado.</p>
    </aside>
  );
}

function PreviewFrame({ label, children }: { label: string; children: ReactNode }) {
  return (
    <figure className="m-0 grid gap-1.5">
      <figcaption className="text-[0.6875rem] font-bold uppercase tracking-wider text-muted-foreground">{label}</figcaption>
      <div className="overflow-hidden rounded-lg border border-border bg-card shadow-card">{children}</div>
    </figure>
  );
}
