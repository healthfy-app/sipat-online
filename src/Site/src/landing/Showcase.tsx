import { Words } from '../lib/motion';

/** A wide photo that settles into place as it scrolls in, with the promise of the product over it. */
export function Showcase() {
  return (
    <section className="bg-surface px-3 pt-8 pb-24 sm:px-8 lg:pb-32">
      <div className="relative mx-auto h-[min(540px,80vh)] min-h-[420px] max-w-[1376px] overflow-hidden rounded-2xl bg-forest-900">
        <img src="/covers/safety.jpg" alt="Faíscas de uma esmerilhadeira em obra" loading="lazy" className="absolute inset-0 size-full object-cover motion-safe:scroll-settle" />
        <div className="absolute inset-0 bg-linear-to-t from-forest-950/90 via-forest-950/55 to-forest-950/25" />
        <div className="relative flex h-full max-w-[820px] flex-col justify-end gap-4 p-7 text-white sm:p-14">
          <h2 className="font-display text-[clamp(2rem,4.4vw,3.25rem)] font-bold leading-[1.04] tracking-[-0.03em] text-balance">
            <Words parts="Prevenção que as pessoas assistem até o fim." />
          </h2>
          <p className="max-w-[560px] text-lg leading-relaxed text-[#e1ece6] sm:text-[19px]">Vídeo curto, jogo no meio, certificado no fim. E você vê quem já assistiu, dia por dia.</p>
        </div>
      </div>
    </section>
  );
}
