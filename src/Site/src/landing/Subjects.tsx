import { container } from '../components/ui';
import { cn } from '../lib/cn';

/** The subjects of the ready-made videos, as the platform groups them. */
export const subjects = ['Ergonomia', 'Saúde mental', 'Comportamento seguro', 'Hábitos de vida', 'Assédio moral e sexual', 'Liderança', 'Alimentação', 'Segurança no trabalho', 'Bem-estar', 'Ambiente de trabalho'];

/** The subjects of the library, as a still line that wraps: no band sliding by, nothing to pause. */
export function Subjects() {
  return (
    <section aria-label="Assuntos dos vídeos" className="border-b border-hairline bg-canvas">
      <div className={cn(container, 'flex flex-col gap-3 py-6 lg:flex-row lg:items-baseline lg:gap-8')}>
        <p className="shrink-0 text-sm font-semibold text-ink-soft">Assuntos da biblioteca</p>
        <ul className="flex flex-wrap gap-x-4 gap-y-1.5 text-[15px] font-semibold text-ink">
          {subjects.map(name => (
            <li key={name} className="after:ml-4 after:font-normal after:text-line-strong after:content-['/'] last:after:content-none">{name}</li>
          ))}
        </ul>
      </div>
    </section>
  );
}
