import type { Ref } from 'react';
import type { SignupStanding } from '@/api';
import { cn } from '@/lib/utils';
import { heading } from '@/signup/look';
import { firstName } from '@/signup/signupSteps';

/** How the request stands, in words. */
export function WaitingWords({ standing, name, login, atLogin, headRef }: {
  standing: SignupStanding; name: string; login: string; atLogin: boolean; headRef: Ref<HTMLHeadingElement>;
}) {
  const title = standing === 'approved' ? `Tudo certo, ${firstName(name)}` : standing === 'refused' ? 'Cadastro não liberado' : `Cadastro enviado, ${firstName(name)}`;
  const text = standing === 'approved' ? 'O seu acesso está liberado. Guarde o login do crachá e a senha que você criou.'
    : standing === 'refused' ? `A empresa não liberou este cadastro. Fale com o RH${atLogin ? '' : ' ou com quem enviou o link'}.`
      : 'Você está na lista de espera. Assim que a empresa liberar, esta tela avisa sozinha.';

  return <div aria-live="polite" className="grid gap-2.5 pt-7 text-center motion-safe:*:animate-arrive *:[animation-delay:500ms] *:nth-2:[animation-delay:580ms] *:nth-3:[animation-delay:660ms]" key={standing}>
    <h1 className={cn(heading, 'text-[1.75rem] leading-[1.2] font-bold tracking-[-0.015em] text-balance text-white outline-none!')} ref={headRef} tabIndex={-1}>{title}</h1>
    <p className="m-0 text-[1.0625rem] leading-relaxed text-balance text-moss-102">{text}</p>
    {standing === 'pending' && login && <p className="m-0 text-base leading-relaxed text-balance text-moss-102">Pode fechar se quiser: depois é só entrar com o login <strong className="wrap-anywhere text-white">{login}</strong> e a sua senha.</p>}
  </div>;
}
