import { IdCardLanyard } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getSignupWays, type SignupWays } from '@/api';

/**
 * On the login page, while the company takes who asks to come in: the way for who has no login yet. It asks for no key, and
 * who comes by it goes to the waiting list; only a company that turned that off takes nobody but who has the key of a link.
 */
export function SignupWay() {
  const [ways, setWays] = useState<SignupWays | null>(null);
  useEffect(() => {
    let current = true;
    getSignupWays().then(found => { if (current) setWays(found); }, () => undefined);
    return () => { current = false; };
  }, []);
  if (!ways?.available) return null;
  if (!ways.door) {
    return <p className="m-0 mt-2 text-center text-sm text-ink-quiet motion-safe:animate-arrive">
      Recebeu uma chave de cadastro? <Link className="rounded-sm font-bold text-primary-strong underline-offset-4 hover:underline" to="/cadastro">Use aqui</Link>
    </p>;
  }
  return <div className="mt-2.5 grid gap-3 motion-safe:animate-arrive">
    <p className="m-0 flex items-center gap-3 text-sm leading-snug text-ink-quiet before:h-px before:flex-1 before:bg-moss-101 before:content-[''] after:h-px after:flex-1 after:bg-moss-101 after:content-['']">Ainda não tem login?</p>
    <Link className="flex min-h-[3.4rem] items-center justify-center gap-2.5 rounded-xl border-[1.5px] border-primary-strong bg-white px-4 text-[0.92rem] leading-tight font-bold text-primary-strong no-underline transition-[background-color,translate] duration-150 ease-out hover:bg-[color-mix(in_srgb,var(--brand-strong)_7%,white)] motion-safe:hover:-translate-y-px"
      to="/cadastro"><IdCardLanyard aria-hidden="true" className="size-5 shrink-0" />Fazer meu cadastro</Link>
  </div>;
}
