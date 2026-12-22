import { useEffect, useRef } from 'react';
import { container } from '../components/ui';
import { prefersLessMotion, useOnScreen } from '../lib/motion';

const meaning = ['Semana', 'Interna de', 'Prevenção de', 'Acidentes do', 'Trabalho'];

/**
 * The film of the brand inside the page: it plays by itself, with no sound and no player, as a moving picture, and only
 * while it is on screen. The file is asked for when the part comes near. Who prefers less motion sees its last frame.
 */
export function Reel() {
  const [ref, on] = useOnScreen<HTMLElement>();
  const film = useRef<HTMLVideoElement>(null);

  useEffect(() => {
    const video = film.current;
    if (!video || prefersLessMotion()) return;
    if (on) void video.play().catch(() => undefined);
    else video.pause();
  }, [on]);

  return (
    <section ref={ref} aria-labelledby="movimento-titulo" className="bg-forest-900 py-16 text-white lg:py-24">
      <div className={`${container} grid items-center gap-10 lg:grid-cols-[minmax(0,0.8fr)_minmax(0,1.2fr)] lg:gap-16`}>
        <div className="flex flex-col gap-5">
          <p className="text-sm font-bold uppercase tracking-[0.08em] text-mint-300">SIPAT Online</p>
          <h2 id="movimento-titulo" className="font-display text-[clamp(1.9rem,3.6vw,2.9rem)] font-extrabold leading-[1.08] tracking-[-0.03em]">
            {meaning.map(line => (
              <span key={line} className="block"><span className="text-mint-300">{line[0]}</span>{line.slice(1)}</span>
            ))}
          </h2>
        </div>
        <video ref={film} src="/filme/sipat-online.mp4" poster="/filme/capa.jpg" muted loop playsInline preload="none" aria-hidden="true"
          className="aspect-video w-full rounded-[1.75rem] bg-forest-800 object-cover ring-1 ring-white/10" />
      </div>
    </section>
  );
}
