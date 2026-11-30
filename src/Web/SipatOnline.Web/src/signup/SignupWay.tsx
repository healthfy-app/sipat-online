import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { isSignupAvailable } from '@/api';

/** On the login page, while the company has a link taking people: the way in for who has its key and no access yet. */
export function SignupWay() {
  const [open, setOpen] = useState(false);
  useEffect(() => {
    let current = true;
    isSignupAvailable().then(value => { if (current) setOpen(value); }, () => undefined);
    return () => { current = false; };
  }, []);
  if (!open) return null;
  return <p className="m-0 text-center text-[0.9375rem] text-muted-foreground motion-safe:animate-arrive">
    Primeiro acesso? <Link className="rounded-sm font-bold text-(--green) underline-offset-4 hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring" to="/cadastro">Cadastre-se aqui</Link>
  </p>;
}
