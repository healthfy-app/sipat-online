import { container } from '../components/ui';
import { Reveal } from '../lib/motion';
import { clients } from './client-logos';

/**
 * "Conheça alguns dos nossos clientes": the logos the old site passed in a carousel, here as a still wall, the last
 * thing before the closing. All are in one tone, so that no brand shouts over the others, and a logo takes its colours back under
 * the pointer. On the dark theme they are turned light, since most are dark ink on clear. On a phone the wall is two
 * rows that the finger slides, fading where there is more to see.
 */
export function Clients() {
  return (
    <section aria-labelledby="clientes-titulo" className="bg-surface pb-24 lg:pb-32">
      <div className={container}>
        <Reveal><h2 id="clientes-titulo" className="text-center text-sm font-extrabold uppercase tracking-[0.08em] text-balance text-muted">Conheça alguns dos nossos clientes</h2></Reveal>
      </div>
      <Reveal as="ul" delay={120}
        className="mt-8 grid snap-x grid-flow-col grid-rows-2 auto-cols-[132px] gap-x-6 gap-y-5 overflow-x-auto px-5 pr-16 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden max-sm:[mask-image:linear-gradient(90deg,black_80%,transparent)] sm:mx-auto sm:max-w-[1240px] sm:grid-flow-row sm:grid-cols-6 sm:grid-rows-none sm:gap-x-8 sm:gap-y-7 sm:overflow-visible sm:px-8 lg:mt-10 lg:grid-cols-8">
        {clients.map(client => (
          <li key={client.name} className="snap-start">
            <img src={client.logo} alt={client.name} width={320} height={128} loading="lazy" decoding="async"
              className="h-auto w-full opacity-75 grayscale transition-[filter,opacity] duration-300 ease-out hover:opacity-100 hover:grayscale-0 dark:opacity-80 dark:invert dark:hover:opacity-100 dark:hover:grayscale" />
          </li>
        ))}
      </Reveal>
    </section>
  );
}
