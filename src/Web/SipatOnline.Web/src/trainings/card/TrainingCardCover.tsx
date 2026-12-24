import { ImagePlus, Lock } from 'lucide-react';
import { cn } from '@/lib/utils';
import { whereItIs } from '@/plans/offers';
import type { TrainingCardProps } from './TrainingCard';

/** The cover is changed right on the card: a quiet button over the picture, in view on the card under the pointer. */
export default function TrainingCardCover({ title, cover, busy, shut, onCover, onLocked, onShut }: Pick<TrainingCardProps, 'title' | 'cover' | 'onCover' | 'onLocked' | 'onShut'> & {
  busy: boolean;
  /** The SIPAT's end froze the cover. */
  shut: boolean;
}) {
  return (
    <>
    {shut && onCover && <button aria-label={`${cover ? 'Trocar' : 'Adicionar'} capa de ${title}, bloqueado: a SIPAT terminou`} className={cn('absolute top-3 right-3 z-10 m-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 rounded-full border-0 bg-black/55 px-3 text-xs font-semibold text-white/80 backdrop-blur-sm transition-opacity hover:bg-black/75 focus-visible:opacity-100 group-hover:opacity-100 max-[760px]:opacity-100', cover ? 'opacity-0' : 'opacity-100')} onClick={() => onShut?.()} type="button">
      <Lock aria-hidden="true" className="size-3.5" /> {cover ? 'Trocar capa' : 'Adicionar capa'}
    </button>}
    {onLocked && !shut && <button aria-label={`${cover ? 'Trocar' : 'Adicionar'} capa de ${title}, disponível ${whereItIs('cover')}`} className={cn('absolute top-3 right-3 z-10 m-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 rounded-full border-0 bg-black/55 px-3 text-xs font-semibold text-white backdrop-blur-sm transition-opacity hover:bg-black/75 focus-visible:opacity-100 group-hover:opacity-100 max-[760px]:opacity-100',
      cover ? 'opacity-0' : 'opacity-100')} onClick={() => onLocked('cover')} type="button">
      <Lock aria-hidden="true" className="size-3.5 text-signal" /> {cover ? 'Trocar capa' : 'Adicionar capa'}
    </button>}
    {onCover && !onLocked && !shut && <label className={cn('absolute top-3 right-3 z-10 m-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 rounded-full bg-black/55 px-3 text-xs font-semibold text-white backdrop-blur-sm transition-opacity hover:bg-black/75 focus-within:opacity-100 group-hover:opacity-100 max-[760px]:opacity-100',
      cover ? 'opacity-0' : 'opacity-100', busy && 'pointer-events-none opacity-50')}>
      <ImagePlus aria-hidden="true" className="size-3.5" /> {cover ? 'Trocar capa' : 'Adicionar capa'}
      <input accept="image/png,image/jpeg,image/webp" aria-label={`Capa de ${title}`} className="sr-only"
        onChange={input => { const file = input.target.files?.[0]; input.target.value = ''; if (file) onCover(file); }} type="file" />
    </label>}
    </>
  );
}
