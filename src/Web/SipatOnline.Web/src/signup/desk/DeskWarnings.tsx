import type { SignupDesk } from '@/api';
import { Button } from '@/components/ui/button';
import { WarningNote } from '@/components/ui/note';
import { whole } from '@/lib/format';

/** What is keeping people out: no room left, a link on guard, a full line at the login page. */
export function DeskWarnings({ desk, onShowLinks }: { desk: SignupDesk; onShowLinks: () => void }) {
  const guarded = desk.links.filter(link => link.guarded && link.state === 'open');
  const full = desk.maxPeople !== null && desk.people >= (desk.maxPeople ?? Infinity);
  return <>
    {full && <WarningNote role="note">A empresa chegou ao limite de acessos contratados. Quem se cadastrar fica esperando até abrir vaga: inative alguém ou fale com a SIPAT Online.</WarningNote>}
    {guarded.length > 0 && <div className="flex flex-wrap items-center gap-x-4 gap-y-2 rounded-md bg-warning-soft px-3 py-2 text-warning" role="alert">
      <p className="m-0 min-w-0 flex-1 basis-72 text-sm font-medium">Muitas tentativas com dados que não batem {guarded.length === 1 ? `no link “${guarded[0].name}”` : `em ${whole(guarded.length)} links`}. Por segurança, ninguém entra direto: todos esperam você liberar.</p>
      <Button className="xl:hidden" onClick={onShowLinks} size="sm" variant="outline">Ver o link</Button>
    </div>}

    {desk.door?.full && <div className="flex flex-wrap items-center gap-x-4 gap-y-2 rounded-md bg-warning-soft px-3 py-2 text-warning" role="alert">
      <p className="m-0 min-w-0 flex-1 basis-72 text-sm font-medium">A fila da tela de login está cheia: ninguém mais consegue pedir por ali até você decidir quem já está nela.</p>
    </div>}
  </>;
}
