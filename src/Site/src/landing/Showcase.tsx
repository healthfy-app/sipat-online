import { Check, Lock } from 'lucide-react';
import { Words } from '../lib/motion';

/** What a SIPAT on the platform gives, as Rafael Palma listed it (10/12/2026). */
const gives = ['Vídeos de curta duração e jogos interativos', 'Certificado ao término da SIPAT', 'Relatórios individuais e coletivos do dia a dia e relatórios finais'];

/**
 * A frame of one of the videos ("O que é a CIPA e a NR5", mirrored) that settles into place as it scrolls in, beside the
 * promise of the product: the player does not let a participant skip ahead (seekBlocked in the platform's learning
 * screens), so the video is watched to the end. The box grows with its text.
 */
export function Showcase() {
  return (
    <section className="bg-surface px-3 pt-8 pb-6 sm:px-8">
      <div className="relative mx-auto flex min-h-[460px] max-w-[1376px] flex-col overflow-hidden rounded-[28px] bg-forest-900 sm:min-h-[min(560px,80vh)]">
        {/* the face stays clear of the words: above them on a phone, to their right on a wide screen */}
        <div className="absolute inset-x-0 top-0 h-[54%] overflow-hidden lg:inset-y-0 lg:left-auto lg:h-full lg:w-[78%]">
          <img src="/videos/capacete-tablet.webp" alt="Operador de capacete amarelo confere um tablet na fábrica" width={1920} height={1080} loading="lazy" decoding="async"
            className="size-full object-cover object-[60%_0%] lg:object-[25%_0%] motion-safe:scroll-settle" />
          <div className="absolute -inset-px bg-linear-to-t from-forest-900 via-forest-900/35 to-transparent lg:bg-linear-to-r lg:via-forest-900/30 lg:via-45%" />
        </div>
        <div className="relative mt-auto flex max-w-[720px] flex-col gap-4 p-7 pt-72 text-white sm:p-14 sm:pt-72 lg:pt-14">
          <span className="inline-flex items-center gap-2 self-start rounded-full bg-white/10 px-3.5 py-2 text-sm font-bold ring-1 ring-white/20 backdrop-blur-sm">
            <Lock aria-hidden="true" className="size-4 text-signal" />Reprodução controlada
          </span>
          <h2 className="font-display text-[clamp(2.25rem,5.4vw,3.75rem)] font-extrabold leading-none tracking-[-0.03em] text-balance">
            <Words accentClassName="text-signal" parts={[{ text: 'Prevenção que as pessoas ' }, { text: 'assistem até o fim.', accent: true }]} />
          </h2>
          <p className="max-w-[460px] text-lg leading-relaxed text-[#e1ece6] sm:text-[19px]">O sistema impede que o participante avance o vídeo, garantindo a visualização integral do conteúdo.</p>
          <ul className="flex flex-col gap-2 text-[15px] font-semibold text-[#e1ece6] sm:flex-row sm:flex-wrap sm:gap-x-6">
            {gives.map(item => (
              <li key={item} className="flex items-start gap-2"><Check aria-hidden="true" className="mt-0.5 size-[18px] shrink-0 text-mint-300" />{item}</li>
            ))}
          </ul>
        </div>
      </div>
    </section>
  );
}
