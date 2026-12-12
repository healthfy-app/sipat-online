import { container, eyebrow } from '../components/ui';
import { Reveal } from '../lib/motion';
import { speakers } from './speaker-photos';

/**
 * "Conheça nossos palestrantes": who speaks in the videos, with what each one does, as the old site listed them. It
 * closes the part about the library, on the same white. The photos came with every kind of background, so they are grey
 * until the pointer is over one. On a phone it is one row that the finger slides, fading where there is more to see.
 */
export function Speakers() {
  return (
    <section aria-labelledby="palestrantes-titulo" className="bg-surface pb-24 lg:pb-32">
      <div className={container}>
        <Reveal className="flex flex-col gap-3 lg:flex-row lg:items-end lg:justify-between lg:gap-10">
          <div className="flex flex-col gap-3">
            <p className={eyebrow}>Palestrantes</p>
            <h2 id="palestrantes-titulo" className="font-display text-[clamp(1.75rem,3vw,2.25rem)] font-extrabold leading-[1.08] tracking-[-0.02em] text-balance">Conheça nossos palestrantes.</h2>
          </div>
          <p className="max-w-[440px] text-base leading-relaxed text-muted lg:text-right">Um time de especialistas, com experiência e domínio dos assuntos abordados em cada vídeo.</p>
        </Reveal>
      </div>
      <Reveal as="ul" delay={120}
        className="mt-9 flex snap-x gap-4 overflow-x-auto px-5 pr-16 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden max-md:[mask-image:linear-gradient(90deg,black_80%,transparent)] sm:px-8 md:mx-auto md:max-w-[1240px] md:flex-wrap md:justify-center md:gap-y-9 md:overflow-visible md:pr-8 lg:mt-11">
        {speakers.map(speaker => (
          <li key={speaker.name} className="group flex w-[124px] shrink-0 snap-start flex-col items-center gap-3 text-center md:w-[calc((100%-4rem)/5-0.5px)] lg:w-[calc((100%-6rem)/7-0.5px)]">
            <img src={speaker.photo} alt="" width={240} height={240} loading="lazy" decoding="async"
              className="size-24 rounded-full object-cover ring-1 ring-hairline grayscale transition-[filter] duration-300 ease-out group-hover:grayscale-0 lg:size-[104px]" />
            <span className="flex flex-col gap-0.5">
              <span className="text-[15px] font-extrabold leading-tight text-ink">{speaker.name}</span>
              <span className="text-[13px] leading-snug text-balance text-muted">{speaker.title}</span>
            </span>
          </li>
        ))}
      </Reveal>
    </section>
  );
}
