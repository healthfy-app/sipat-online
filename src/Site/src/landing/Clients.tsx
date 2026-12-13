import { useState } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { clients } from './client-logos';

/**
 * Right under the top of the page: who already hired, before anything is explained. It is the only place that shows
 * the clients, all of them (13/12/2026): a wall at the end said the same again. Each logo has a cell of the same size,
 * parted by hairlines (the gap over the list's own colour), and stays still, because the strip of subjects slides just
 * below and two moving at once fight for the eye. All are in one tone, so that no brand shouts over the others, and a
 * logo takes its colours back under the pointer, or
 * at a tap on a phone, where there is no pointer. On the dark theme they are turned light, since most are dark ink on
 * clear. Twenty-four fill the rows of four, six, eight and, on a wide screen, two of twelve.
 */
export function Clients() {
  // the logo tapped, in colour until it is tapped again or another one is
  const [lit, setLit] = useState<string | null>(null);
  return (
    <section aria-labelledby="clientes-titulo" className="bg-surface pt-10 lg:pt-12">
      {/* wider than the rest of the page: twelve logos sit side by side and each still reads */}
      <div className={cn(container, 'flex flex-col gap-6 lg:gap-8 xl:max-w-[1760px]')}>
        <h2 id="clientes-titulo" className="text-center text-base font-semibold text-muted">Algumas das empresas que atendemos</h2>
        <ul className="grid grid-cols-4 gap-px overflow-hidden rounded-[20px] bg-line ring-1 ring-line sm:grid-cols-6 sm:rounded-[28px] lg:grid-cols-8 xl:grid-cols-12">
          {clients.map(client => (
            <li key={client.name} data-lit={lit === client.name || undefined} onClick={() => setLit(current => (current === client.name ? null : client.name))}
              className="group data-lit:bg-canvas grid h-16 place-items-center bg-surface px-2 transition-colors duration-200 hover:bg-canvas sm:h-20 sm:px-3 lg:h-[88px]">
              <img src={client.logo} alt={client.name} width={320} height={128} decoding="async"
                className="h-auto w-full max-w-[112px] opacity-75 grayscale transition-[filter,opacity] duration-300 ease-out group-hover:opacity-100 group-hover:grayscale-0 group-data-lit:opacity-100 group-data-lit:grayscale-0 dark:opacity-80 dark:invert dark:group-hover:opacity-100 dark:group-hover:grayscale dark:group-data-lit:opacity-100 dark:group-data-lit:grayscale" />
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}
