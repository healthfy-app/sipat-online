import { useEffect, useState } from 'react';
import { ChevronLeft, ChevronRight, MousePointer2 } from 'lucide-react';
import LearnerBuddy from '@/learning/buddy/LearnerBuddy';
import {
  bodies, changeLook, labelOf, modelUrl, outfits, readLook, stepLook, tones, writeLook, type BuddyLook,
} from '@/learning/buddy/catalog';
import { cn } from '@/lib/utils';

const pill = 'm-0 inline-flex min-h-11 cursor-pointer items-center rounded-full border-0 px-5 font-display text-[0.9375rem] font-bold transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-mint';
const arrow = 'absolute top-1/2 z-10 m-0 grid size-11 -translate-y-1/2 cursor-pointer place-items-center rounded-full border-0 bg-white/10 p-0 text-white backdrop-blur-sm transition-colors hover:bg-white/20 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-mint';
const caption = 'font-display text-[0.8125rem] font-bold tracking-[0.06em] text-white/60 uppercase';

function Choices<T extends string>({ label, items, value, onPick }: {
  label: string; items: { id: T; label: string }[]; value: T; onPick: (id: T) => void;
}) {
  return <div className="grid gap-2" role="radiogroup" aria-label={label}>
    <span className={caption}>{label}</span>
    <div className="flex flex-wrap gap-2">
      {items.map(item => <button
        aria-checked={item.id === value}
        className={cn(pill, item.id === value ? 'bg-mint text-forest-deep' : 'bg-white/10 text-white/90 hover:bg-white/20 hover:text-white')}
        key={item.id}
        onClick={() => onPick(item.id)}
        role="radio"
        type="button"
      >{item.label}</button>)}
    </div>
  </div>;
}

/** The character of the person, chosen here among the library and remembered on this device. */
export default function CharacterPreview({ login }: { login: string }) {
  const [look, setLook] = useState<BuddyLook>(() => readLook(login));
  const [url, setUrl] = useState<string | null>(null);

  useEffect(() => {
    let current = true;
    void modelUrl(look.slug).then(found => { if (current && found) setUrl(found); });
    return () => { current = false; };
  }, [look.slug]);

  const pick = (next: BuddyLook) => { setLook(next); writeLook(login, next); };
  const names = labelOf(look);

  return <section
    aria-labelledby="profile-character-title"
    className="relative isolate overflow-hidden rounded-[1.75rem] bg-forest-deep px-5 py-6 text-white shadow-[0_28px_60px_-38px_rgb(11_36_31/85%)] sm:px-7 sm:py-7 lg:px-9"
  >
    <div
      aria-hidden="true"
      className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(85%_85%_at_76%_24%,#1f6754_0%,#12332c_52%,#0b241f_100%)]"
    />

    <div className="grid min-h-[21rem] items-center gap-6 md:grid-cols-[minmax(16rem,0.9fr)_minmax(20rem,1.1fr)] md:gap-4">
      <div className="grid content-center justify-items-start gap-5 md:py-6">
        <div className="grid gap-2">
          <h2
            className="m-0 max-w-md text-[clamp(1.75rem,4.2vw,2.75rem)] leading-[1.06] font-extrabold tracking-[-0.03em] text-balance"
            id="profile-character-title"
          >
            Seu personagem
          </h2>
          <p className="m-0 max-w-md text-[clamp(1rem,1.6vw,1.125rem)] leading-snug font-medium text-white/80 text-pretty">
            Monte do seu jeito quem vai com você em cada treinamento.
          </p>
        </div>

        <Choices label="Quem é" items={bodies} value={look.body} onPick={body => pick(changeLook(look, { body }))} />
        <Choices label="Roupa" items={outfits} value={look.outfit} onPick={outfit => pick(changeLook(look, { outfit }))} />

        <div className="grid gap-2" role="radiogroup" aria-label="Cor da pele">
          <span className={caption}>Cor da pele <span className="text-white normal-case tracking-normal">· {names.tone}</span></span>
          <div className="flex flex-wrap gap-2.5">
            {tones.map(tone => <button
              aria-checked={tone.id === look.tone}
              aria-label={tone.label}
              className={cn(
                'm-0 size-10 cursor-pointer rounded-full border-0 p-0 ring-2 ring-offset-2 ring-offset-forest-deep transition-[box-shadow,transform] focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-mint',
                tone.id === look.tone ? 'scale-110 ring-mint' : 'ring-white/15 hover:ring-white/40',
              )}
              key={tone.id}
              onClick={() => pick(changeLook(look, { tone: tone.id }))}
              role="radio"
              style={{ backgroundColor: tone.color }}
              title={tone.label}
              type="button"
            />)}
          </div>
        </div>
      </div>

      <div className="grid gap-2">
        <div className="relative h-[20rem] min-w-0 sm:h-[24rem] md:h-[26rem]">
          <div aria-hidden="true" className="pointer-events-none absolute inset-[13%] rounded-full bg-mint/10 blur-2xl" />
          {url && <LearnerBuddy
            className="absolute inset-0"
            done={0}
            modelUrl={url}
            stage
            storageKey={`profile:${login}`}
            total={0}
          />}
          <button aria-label="Personagem anterior" className={cn(arrow, 'left-0')} onClick={() => pick(stepLook(look.slug, -1))} type="button">
            <ChevronLeft aria-hidden="true" className="size-6" />
          </button>
          <button aria-label="Próximo personagem" className={cn(arrow, 'right-0')} onClick={() => pick(stepLook(look.slug, 1))} type="button">
            <ChevronRight aria-hidden="true" className="size-6" />
          </button>
        </div>
        <p className="m-0 flex items-center justify-center gap-2 font-display text-[0.9375rem] leading-snug font-bold text-mint">
          <MousePointer2 aria-hidden="true" className="size-4.5 shrink-0" />
          Toque nele para ele se mexer
        </p>
      </div>
    </div>
  </section>;
}
