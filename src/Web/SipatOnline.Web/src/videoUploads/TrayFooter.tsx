import { RotateCw } from 'lucide-react';
import { Button } from '@/components/ui/button';
import type { TrayView } from './trayView';
import { cancelAllUploads, retryFailedUploads } from './uploadQueue';

/** The foot of the list: what can be done with the whole queue. */
export default function TrayFooter({ view }: { view: TrayView }) {
  const { active, done, failed, counted } = view;
  return (
    <footer className="flex flex-wrap items-center justify-between gap-2 border-t border-border bg-background/60 px-4 py-2.5">
      <span className="text-xs text-muted-foreground">
        {active > 0 ? 'Pode usar o sistema. Só não feche esta aba.' : `${done} de ${counted.length} enviados`}
      </span>
      <div className="flex gap-1.5">
        {failed > 0 && (
          <Button className="max-[640px]:h-10" onClick={retryFailedUploads} size="sm" variant="outline"><RotateCw /> Tentar de novo</Button>
        )}
        {active > 0 && (
          <Button className="max-[640px]:h-10" onClick={() => {
            if (window.confirm(`Cancelar ${active === 1 ? 'o envio que falta' : `os ${active} envios que faltam`}? O que já foi enviado deles é descartado.`)) cancelAllUploads();
          }} size="sm" variant="ghost">Cancelar todos</Button>
        )}
      </div>
    </footer>
  );
}
