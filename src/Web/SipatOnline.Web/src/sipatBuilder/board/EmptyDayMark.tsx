import { Film, Layers } from 'lucide-react';

/** What a day with nothing on it says, on the computer. */
export default function EmptyDayMark({ locked, editable }: { locked: boolean; editable: boolean }) {
  return <>
    {editable ? <Film aria-hidden="true" className="mx-auto size-6 text-muted-foreground max-[760px]:hidden" /> : <Layers aria-hidden="true" className="mx-auto size-6 text-muted-foreground max-[760px]:hidden" />}
    <p className="m-0 text-xs text-muted-foreground max-[760px]:hidden">{locked ? 'Este dia ainda não tem vídeos' : editable ? 'Arraste vídeos da lista para este dia' : 'Arraste um assunto para este dia'}</p>
  </>;
}
