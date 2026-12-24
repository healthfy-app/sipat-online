import type { AudienceTarget } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';

const people = (count: number) => pluralize(count, 'pessoa', 'pessoas');

/** How many people receive it, or what is still missing to say it. */
export default function AudienceCount({ mode, said, count }: {
  mode: 'company' | 'choose' | null; said: AudienceTarget[] | null; count: { receiving: number; leftOutUnplaced: number } | null;
}) {
  return (
    <p aria-live="polite" className="m-0 min-h-5 text-sm">
      {mode === null
        ? <span className="text-muted-foreground">Escolha para quem é o treinamento.</span>
        : said === null
          ? <span className="text-muted-foreground">Marque pelo menos uma unidade ou um setor.</span>
          : count && <>
            <strong>{people(count.receiving)} {count.receiving === 1 ? 'vai' : 'vão'} receber</strong>
            {count.leftOutUnplaced > 0 && <span className="text-muted-foreground"> · {people(count.leftOutUnplaced)} sem unidade ou setor não {count.leftOutUnplaced === 1 ? 'vai' : 'vão'} receber</span>}
          </>}
    </p>
  );
}
