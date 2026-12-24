import { Upload } from 'lucide-react';
import { uploadGameImage } from '@/api';
import { buttonVariants } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import { useSending } from '@/lib/useSending';
import { cn } from '@/lib/utils';

/** The picture of a game: sent from the computer or said by its address. */
export default function GameImageField({ imageUrl, preview, onImage }: {
  imageUrl: string | null | undefined;
  /** The risk game shows the picture below, where its areas are placed. */
  preview: boolean;
  onImage: (imageUrl: string) => void;
}) {
  const { busy: uploading, error, setError, send } = useSending();
  function sendImage(image: File | undefined) {
    if (!image) return;
    if (image.size > limits.coverBytes) { setError('Escolha uma imagem de até 2 MB.'); return; }
    void send(async () => onImage(await uploadGameImage(image)));
  }

  return (
    <div className="grid gap-3">
      <div className="flex flex-wrap items-center gap-3">
        {imageUrl && preview && (
          <img alt="Imagem do jogo" className="size-20 rounded-md object-cover" src={imageUrl} />
        )}
        <label className={cn(buttonVariants({ variant: 'outline' }), 'cursor-pointer focus-within:ring-2 focus-within:ring-ring', uploading && 'pointer-events-none opacity-60')}>
          <Upload /> {uploading ? 'Enviando...' : imageUrl ? 'Trocar foto' : 'Enviar foto do computador'}
          <input accept="image/png,image/jpeg,image/webp" aria-label="Enviar foto do computador" className="sr-only" disabled={uploading}
            onChange={(event) => { sendImage(event.target.files?.[0]); event.target.value = ''; }} type="file" />
        </label>
        <span className="text-xs text-muted-foreground">PNG, JPEG ou WebP, até 2 MB.</span>
      </div>
      {error && <p className="m-0 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <Field hint="Preenchido ao enviar a foto. Também aceita um endereço HTTPS de uma imagem autorizada."
        htmlFor="game-image-url" label="Endereço da imagem">
        <Input id="game-image-url" maxLength={limits.gameImageAddress} required value={imageUrl ?? ''}
          onChange={(event) => onImage(event.target.value)} />
      </Field>
    </div>
  );
}
