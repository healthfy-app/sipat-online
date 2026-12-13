import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { clients } from './client-logos';

const title = 'Algumas das empresas que atendemos';

/**
 * A thin strip right under the top of the page: who already hired, before anything is explained. It is the only place
 * that shows the clients (13/12/2026): a wall at the end said the same again. All logos are in one tone, so that no
 * brand shouts over the others, and a logo takes its colours back under the pointer. On the dark theme they are turned
 * light, since most are dark ink on clear.
 */
export function Clients() {
  return (
    <section aria-label={title} className="border-b border-hairline bg-surface">
      <div className={cn(container, 'flex flex-col items-center gap-5 py-8 lg:flex-row lg:gap-10 lg:py-6')}>
        <p className="shrink-0 text-[15px] font-semibold text-muted lg:max-w-[170px]">{title}</p>
        <ul className="grid w-full grid-cols-3 items-center gap-x-6 gap-y-4 sm:grid-cols-6 lg:gap-x-8">
          {clients.map(client => (
            <li key={client.name} className="mx-auto w-full max-w-[132px]">
              <img src={client.logo} alt={client.name} width={320} height={128} decoding="async"
                className="h-auto w-full opacity-75 grayscale transition-[filter,opacity] duration-300 ease-out hover:opacity-100 hover:grayscale-0 dark:opacity-80 dark:invert dark:hover:opacity-100 dark:hover:grayscale" />
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}
