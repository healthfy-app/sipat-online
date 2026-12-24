import { Play } from 'lucide-react';

/** The company has not opened a training for this person yet. */
export function NoTrainings() {
  return <section className="grid justify-items-center gap-2 rounded-[1.5rem] bg-white px-6 py-14 text-center shadow-[0_22px_44px_-26px_--alpha(var(--color-forest-deep)/45%)]">
    <span aria-hidden="true" className="mb-2 grid size-16 place-items-center rounded-full bg-action-soft text-action-deep"><Play className="ml-1 size-6" fill="currentColor" strokeWidth={0} /></span>
    <h2 className="m-0 text-[1.375rem] leading-tight font-extrabold tracking-[-0.02em] text-balance text-forest">Você ainda não tem um treinamento disponível</h2>
    <p className="m-0 max-w-[34rem] text-base leading-normal font-medium text-ink-soft">Sua empresa ainda não abriu o próximo treinamento. Assim que ele começar, ele aparece aqui. É só voltar a esta página.</p>
  </section>;
}
