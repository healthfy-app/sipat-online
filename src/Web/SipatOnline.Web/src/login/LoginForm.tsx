import { useEffect, useState, type FormEvent } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { primeAntiforgeryToken, type IdentitySession, type TenantBranding } from '@/api';
import { sessionExpiredMessage } from '@/api/apiError';
import { forgetSessionEnd, sessionHadEnded } from './sessionNotice';
import { ErrorNote } from '@/components/ui/note';
import { useSending } from '@/lib/useSending';
import { cn } from '@/lib/utils';
import { LoginHelp } from '@/passwords/LoginHelp';
import TenantIdentity from '@/shell/TenantIdentity';
import { SignupWay } from '@/signup/SignupWay';
import { signInReason } from '@/app/stagePages';

// a low window (a notebook at 1280×593) keeps everything on screen by giving up room between the parts, never a part
const label = 'm-0 text-sm font-semibold text-moss-630';
const field = 'h-13 w-full min-w-0 rounded-xl border border-moss-328 bg-white px-4 font-[inherit] text-[0.95rem] text-foreground transition-[border-color,box-shadow] duration-150 placeholder:text-moss-476 hover:border-moss-440 focus:border-primary-strong focus:shadow-[0_0_0_4px_color-mix(in_srgb,var(--brand-strong)_13%,transparent)] focus:outline-none motion-reduce:transition-none';
/** Login and password, and what goes with them on the sheet. */
export function LoginForm({ tenant, platform, art, onSignIn, landing }: {
  tenant: TenantBranding; platform: boolean; art: string | null;
  onSignIn: (loginIdentifier: string, password: string) => Promise<IdentitySession>;
  landing: (session: IdentitySession) => string;
}) {
  const navigate = useNavigate();
  // who comes from the signup page arrives with the login already written
  const arrived = useLocation().state as { login?: string } | null;
  const [loginIdentifier, setLoginIdentifier] = useState(arrived?.login ?? '');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const { busy: isSubmitting, error, send } = useSending();
  const [expired] = useState(sessionHadEnded);
  useEffect(forgetSessionEnd, []);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    void send(async () => {
      const session = await onSignIn(loginIdentifier.trim(), password);
      navigate(landing(session), { replace: true });
    }, 'Ocorreu um erro inesperado. Tente novamente.');
  }

  // the token the sign-in needs comes while the person writes, instead of after the tap on "Entrar"
  return <form aria-labelledby="login-form-title" className="grid w-full max-w-[23.75rem] content-start self-center max-[760px]:self-start"
    onFocus={() => void primeAntiforgeryToken()} onSubmit={handleSubmit}>
      {art && (
        <h1 className="m-0 mb-7 font-[inherit] max-[760px]:mb-4 [@media(max-height:680px)]:mb-3.5">
          <TenantIdentity tenant={tenant} place="form" logoAlone />
        </h1>
      )}
      <h2 className="m-0 mb-6 [@media(max-height:680px)]:mb-3.5 font-title text-3xl leading-[1.15] font-extrabold tracking-[-0.03em] text-balance text-foreground max-[760px]:mb-4 max-[760px]:text-[1.5625rem]" id="login-form-title">
        {platform ? 'Acesse a plataforma' : 'Entre no seu treinamento'}
      </h2>
      <label className={cn(label, 'mb-1.5')} htmlFor="login-identifier">Login</label>
      <input
        autoComplete="username"
        className={cn(field, 'mb-4.5 max-[760px]:mb-3.5 [@media(max-height:680px)]:mb-3')}
        id="login-identifier"
        name="loginIdentifier"
        onChange={(event) => setLoginIdentifier(event.target.value)}
        placeholder="Digite seu login"
        required
        value={loginIdentifier}
      />
      <div className="mb-1.5 flex items-baseline justify-between gap-3">
        <label className={label} htmlFor="login-password">Senha</label>
        {!platform && <LoginHelp login={loginIdentifier} />}
      </div>
      <div className="relative mb-4.5 max-[760px]:mb-3.5 [@media(max-height:680px)]:mb-3">
        <input
          autoComplete="current-password"
          className={cn(field, 'pr-22')}
          id="login-password"
          name="password"
          onChange={(event) => setPassword(event.target.value)}
          placeholder="Digite sua senha"
          required
          type={showPassword ? 'text' : 'password'}
          value={password}
        />
        <button
          aria-label={showPassword ? 'Ocultar senha' : 'Mostrar senha'}
          aria-pressed={showPassword}
          className="absolute top-1/2 right-1.5 min-h-10.5 min-w-18 -translate-y-1/2 cursor-pointer rounded-[0.625rem] border-0 bg-transparent px-2 font-[inherit] text-[0.8125rem] font-bold text-primary-strong hover:bg-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary-strong"
          onClick={() => setShowPassword((visible) => !visible)}
          type="button"
        >
          {showPassword ? 'Ocultar' : 'Mostrar'}
        </button>
      </div>
      <ErrorNote className="mb-3 text-sm" framed>{error || (expired && !isSubmitting ? sessionExpiredMessage : '')}</ErrorNote>
      <button
        aria-busy={isSubmitting}
        className="mt-1.5 flex min-h-13.5 w-full cursor-pointer items-center justify-center rounded-xl border-0 bg-primary-strong px-4 font-[inherit] text-base font-bold text-white shadow-[0_0.6rem_1.25rem_color-mix(in_srgb,var(--brand-strong)_22%,transparent)] transition-[background-color,box-shadow,translate] duration-150 hover:not-disabled:-translate-y-px hover:not-disabled:bg-[color-mix(in_srgb,var(--brand-strong)_88%,var(--color-forest-deep))] focus-visible:outline-3 focus-visible:outline-offset-3 focus-visible:outline-primary-strong disabled:cursor-wait disabled:opacity-70 motion-reduce:transition-none motion-reduce:hover:translate-y-0"
        disabled={isSubmitting}
      >
        {isSubmitting ? 'Entrando...' : 'Entrar'}
      </button>
      {platform
        ? <p className="m-0 mt-4 text-center text-xs text-ink-quiet">Acesso exclusivo para a equipe de operação.</p>
        : <div className="mt-2"><SignupWay /></div>}
      {signInReason() && <p className="m-0 mt-3 text-center text-xs text-muted-foreground motion-safe:animate-arrive" role="status">{signInReason()}</p>}
    </form>;
}
