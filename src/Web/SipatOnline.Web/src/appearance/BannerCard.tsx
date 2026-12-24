import { Trash2 } from 'lucide-react';
import type { CSSProperties } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { WarningNote } from '@/components/ui/note';
import { imageEdgeColor } from '../imageEdgeColor';
import { Dropzone } from './Dropzone';
import type { useAppearanceDraft } from './useAppearanceDraft';

/** The piece of the login screen: the preview, the file and taking it off. */
export default function BannerCard({ draft, previewBanner, bannerBackdrop, bannerRatio, onEdge, working }: {
  draft: ReturnType<typeof useAppearanceDraft>; previewBanner: string | null; bannerBackdrop: CSSProperties | undefined;
  bannerRatio: number | null; onEdge: (color: string | null) => void; working: boolean;
}) {
  const { bannerName, fileVersion, readBanner, setRemoveBanner, setBannerBase64, setBannerName, setFileVersion, setNotice } = draft;

  return (
    <Card aria-labelledby="appearance-banner-title" role="region">
      <CardHeader>
        <CardTitle id="appearance-banner-title">Capa da entrada</CardTitle>
        <CardDescription>Peça quadrada (1:1) da tela de login da empresa. Aparece inteira, do jeito que foi enviada. Sem capa, a entrada usa o fundo padrão.</CardDescription>
      </CardHeader>
      <CardContent>
        <div className="grid gap-4 sm:grid-cols-[14rem_minmax(0,1fr)]">
          <div className="relative grid aspect-square place-items-center overflow-hidden rounded-lg border border-border bg-forest-deep" style={bannerBackdrop}>
            {previewBanner
              ? <img alt="Prévia da capa da entrada" className="absolute inset-0 size-full object-contain"
                onLoad={(event) => onEdge(imageEdgeColor(event.currentTarget))} src={previewBanner} />
              : <span className="px-4 text-center text-sm text-white/80">Nenhuma capa. A entrada usa o fundo padrão.</span>}
          </div>
          <div className="grid content-start gap-2">
            <Dropzone
              accept=".png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp"
              ariaLabel="Selecionar capa da entrada"
              disabled={working}
              fileName={bannerName}
              hint="PNG, JPEG ou WebP até 1,5 MB · quadrada, recomendado 1080 × 1080 px"
              id="appearance-banner"
              onFile={(file) => void readBanner(file)}
              resetKey={fileVersion}
              title="Escolher imagem 1:1"
            />
            {previewBanner && (
              <Button data-write className="justify-self-start" disabled={working} size="sm" variant="ghost"
                onClick={() => { setRemoveBanner(true); setBannerBase64(null); setBannerName(''); setFileVersion((value) => value + 1); setNotice(''); }}>
                <Trash2 /> Remover capa
              </Button>
            )}
          </div>
        </div>
        {bannerRatio !== null && Math.abs(bannerRatio - 1) > 0.05 && (
          <WarningNote className="font-normal">
            Esta imagem não é quadrada. Ela aparece inteira na entrada, com faixas ao redor na cor da própria borda. Para ocupar o painel todo, envie uma peça 1:1.
          </WarningNote>
        )}
      </CardContent>
    </Card>
  );
}
