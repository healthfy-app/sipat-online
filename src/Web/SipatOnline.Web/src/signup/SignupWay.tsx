import { IdCardLanyard } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getSignupWays } from '@/api';

/** On the login page, while the company takes who asks to come in: the way for who has no login yet. */
export function SignupWay() {
  const [open, setOpen] = useState(false);
  useEffect(() => {
    let current = true;
    getSignupWays().then(ways => { if (current) setOpen(ways.available); }, () => undefined);
    return () => { current = false; };
  }, []);
  if (!open) return null;
  return <div className="mt-2.5 grid gap-3 motion-safe:animate-arrive">
    <p className="m-0 flex items-center gap-3 text-sm leading-snug text-[#4a5d56] before:h-px before:flex-1 before:bg-[#d8e0dc] before:content-[''] after:h-px after:flex-1 after:bg-[#d8e0dc] after:content-['']">Ainda não tem login?</p>
    <Link className="flex min-h-[3.4rem] items-center justify-center gap-2.5 rounded-xl border-[1.5px] border-(--green) bg-white px-4 text-[0.92rem] leading-tight font-bold text-(--green) no-underline transition-[background-color,translate] duration-150 ease-out hover:bg-[color-mix(in_srgb,var(--green)_7%,white)] motion-safe:hover:-translate-y-px"
      to="/cadastro"><IdCardLanyard aria-hidden="true" className="size-5 shrink-0" />Fazer meu cadastro</Link>
  </div>;
}
