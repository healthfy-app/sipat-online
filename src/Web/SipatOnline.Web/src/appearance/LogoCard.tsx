import { Trash2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Dropzone } from './Dropzone';
import type { useAppearanceDraft } from './useAppearanceDraft';

/** The company's logo: the preview, the file and taking it off. */
export default function LogoCard({ draft, previewLogo, working }: { draft: ReturnType<typeof useAppearanceDraft>; previewLogo: string | null; working: boolean }) {
  const { logoName, logoBase64, fileVersion, readLogo, setRemoveLogo, setLogoBase64, setLogoName, setFileVersion, setNotice } = draft;

  return (
    <Card aria-labelledby="appearance-logo-title" role="region">
      <CardHeader>
        <CardTitle id="appearance-logo-title">Logo da empresa</CardTitle>
        <CardDescription>Aparece na entrada e na navegação. Os certificados já emitidos não são alterados.</CardDescription>
      </CardHeader>
      <CardContent>
        <div className="grid gap-4 sm:grid-cols-[8rem_minmax(0,1fr)]">
          <div className="relative grid aspect-square place-items-center overflow-hidden rounded-lg border border-border bg-[conic-gradient(var(--color-mist-36)_25%,var(--color-white)_0_50%,var(--color-mist-36)_0_75%,var(--color-white)_0)] bg-[length:14px_14px]">
            <img alt="Prévia da logo da empresa" className="max-h-[70%] max-w-[70%] object-contain" src={previewLogo ?? '/favicon.svg'} />
            <span className="absolute bottom-1.5 right-1.5 rounded bg-card/90 px-1.5 text-[0.625rem] font-bold tracking-wider text-muted-foreground">PRÉVIA</span>
          </div>
          <div className="grid content-start gap-2">
            <Dropzone
              accept=".png,image/png"
              ariaLabel="Selecionar logo PNG"
              disabled={working}
              fileName={logoName}
              hint="Solte aqui ou procure no dispositivo · PNG até 256 KB"
              id="appearance-logo"
              onFile={(file) => void readLogo(file)}
              resetKey={fileVersion}
              title="Escolher arquivo PNG"
            />
            {(previewLogo || logoBase64) && (
              <Button data-write className="justify-self-start" disabled={working} size="sm" variant="ghost"
                onClick={() => { setRemoveLogo(true); setLogoBase64(null); setLogoName(''); setFileVersion((value) => value + 1); setNotice(''); }}>
                <Trash2 /> Remover logo
              </Button>
            )}
          </div>
        </div>
        <p className="m-0 text-xs text-muted-foreground" id="appearance-logo-help">PNG de até 2000 × 2000 px. Para melhores resultados, use fundo transparente.</p>
      </CardContent>
    </Card>
  );
}
