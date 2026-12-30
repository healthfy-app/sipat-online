import { ImagePlus, X } from 'lucide-react';
import { uploadGameImage } from '@/api';
import { limits } from '@/lib/limits';
import { useSending } from '@/lib/useSending';
import { cn } from '@/lib/utils';
import { squarePicture } from '@/pictures/squarePicture';

/** The picture of a pair of the memory game: one card shows it and the other the text. It is kept as the square the card shows. */
export default function PairPhoto({ imageUrl, row, onImage }: {
  imageUrl: string | null | undefined; /** Which pair it is, counted from 1. */ row: number; onImage: (imageUrl: string | null) => void;
}) {
  const { busy, error, setError, send } = useSending();
  function sendPicture(chosen: File | undefined) {
    if (!chosen) return;
    void send(async () => {
      const picture = await squarePicture(chosen);
      if (picture.size > limits.coverBytes) { setError('Escolha uma imagem de até 2 MB.'); return; }
      onImage(await uploadGameImage(picture));
    });
  }

  return <>
    <div className="relative">
      <label className={cn('grid size-9 cursor-pointer place-items-center overflow-hidden rounded-md border border-dashed border-input bg-background text-muted-foreground transition-colors',
        'hover:border-ring hover:text-foreground focus-within:ring-2 focus-within:ring-ring', imageUrl && 'border-solid', busy && 'pointer-events-none opacity-60')}
        title={imageUrl ? 'Trocar a foto' : 'Enviar uma foto'}>
        {imageUrl ? <img alt="" className="size-full object-cover" src={imageUrl} /> : <ImagePlus aria-hidden="true" className="size-4" />}
        <input accept="image/png,image/jpeg,image/webp" aria-label={`Foto da carta ${row}`} className="sr-only" disabled={busy}
          onChange={(event) => { sendPicture(event.target.files?.[0]); event.target.value = ''; }} type="file" />
      </label>
      {imageUrl && <button aria-label={`Tirar a foto da carta ${row}`} className="absolute -top-1.5 -right-1.5 grid size-4 cursor-pointer place-items-center rounded-full border-0 bg-foreground p-0 text-background focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-ring"
        onClick={() => onImage(null)} type="button"><X aria-hidden="true" className="size-3" /></button>}
    </div>
    {error && <p className="order-last col-span-full m-0 text-xs font-medium text-destructive" role="alert">{error}</p>}
  </>;
}
