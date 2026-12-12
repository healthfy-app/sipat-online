import { container } from '../components/ui';
import { Reveal } from '../lib/motion';
import { speakers } from './speaker-photos';

/**
 * Who speaks in the videos, with what each one does, as the old site listed them. It is the second half of "Sobre nós", on
 * the same ground and with no banner of its own: the team belongs to who we are. The photos are in their own colours, as the operator asked
 * (12/12/2026), each cut round around the face. On a phone it is one row that the finger slides, fading where there is
 * more to see.
 */
export function Speakers() {
  return (
    <section aria-labelledby="palestrantes-titulo" className="bg-canvas pb-16 lg:pb-20">
      <div className={container}>
        <Reveal className="flex flex-col gap-2 border-t border-line-strong pt-10">
          <h3 id="palestrantes-titulo" className="text-xl font-extrabold leading-snug">Quem fala nos vídeos</h3>
          <p className="text-base leading-relaxed text-muted">Especialistas com experiência nos assuntos de cada vídeo.</p>
        </Reveal>
      </div>
      <Reveal as="ul" delay={120}
        className="mt-9 flex snap-x gap-4 overflow-x-auto px-5 pr-16 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden max-md:[mask-image:linear-gradient(90deg,black_80%,transparent)] sm:px-8 md:mx-auto md:max-w-[1240px] md:flex-wrap md:justify-center md:gap-y-9 md:overflow-visible md:pr-8 lg:mt-10">
        {speakers.map(speaker => (
          <li key={speaker.name} className="flex w-[124px] shrink-0 snap-start flex-col items-center gap-3 text-center md:w-[calc((100%-4rem)/5-0.5px)] lg:w-[calc((100%-6rem)/7-0.5px)]">
            <img src={speaker.photo} alt="" width={240} height={240} loading="lazy" decoding="async"
              className="size-24 rounded-full object-cover ring-1 ring-hairline lg:size-[104px]" />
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
