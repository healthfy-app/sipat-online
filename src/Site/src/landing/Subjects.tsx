import { Pause, Play } from 'lucide-react';
import { useState } from 'react';

/** The subjects of the ready-made videos, as the platform groups them. */
export const subjects = ['Ergonomia', 'Saúde mental', 'Comportamento seguro', 'Hábitos de vida', 'Assédio moral e sexual', 'Liderança', 'Alimentação', 'Segurança no trabalho', 'Bem-estar', 'Ambiente de trabalho'];

function Subject({ name }: { name: string }) {
  return (
    <span className="mr-3 inline-flex items-center gap-2.5 whitespace-nowrap rounded-full border border-line bg-surface px-5 py-3 text-base font-bold text-ink">
      <span className="size-2 rounded-full bg-brand" />{name}
    </span>
  );
}

/**
 * A band of subjects that slides on its own. It stops under the pointer and with the pause button, and with less
 * motion it is a still list that wraps.
 */
export function Subjects() {
  const [paused, setPaused] = useState(false);
  return (
    <section aria-label="Assuntos dos vídeos" className="group flex items-center gap-4 overflow-hidden bg-mint-50 py-5">
      <button type="button" onClick={() => setPaused(value => !value)} aria-label={paused ? 'Continuar a faixa de assuntos' : 'Pausar a faixa de assuntos'}
        className="ml-5 grid size-11 shrink-0 place-items-center rounded-2xl border-[1.5px] border-ink bg-surface text-ink transition-[scale,background-color] duration-150 hover:bg-canvas active:scale-[0.95] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand motion-reduce:hidden sm:ml-8">
        {paused ? <Play aria-hidden="true" className="size-[18px]" /> : <Pause aria-hidden="true" className="size-[18px]" />}
      </button>
      <div className="min-w-0 flex-1 overflow-hidden motion-safe:[mask-image:linear-gradient(90deg,transparent,black_6%,black_94%,transparent)] motion-reduce:px-5">
        <div className="flex w-max motion-safe:animate-marquee group-hover:[animation-play-state:paused] motion-reduce:w-full" style={paused ? { animationPlayState: 'paused' } : undefined}>
          <ul className="flex motion-reduce:flex-wrap motion-reduce:justify-center motion-reduce:gap-y-3">
            {subjects.map(name => <li key={name}><Subject name={name} /></li>)}
          </ul>
          <div aria-hidden="true" className="flex motion-reduce:hidden">
            {subjects.map(name => <Subject key={name} name={name} />)}
          </div>
        </div>
      </div>
    </section>
  );
}
