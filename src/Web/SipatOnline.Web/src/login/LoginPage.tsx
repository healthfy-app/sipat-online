import { useState, type CSSProperties, type FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import type { IdentitySession, TenantBranding } from '@/api';
import { usePortalAhead } from '@/app/portals';
import LanguageSwitch from '@/i18n/LanguageSwitch';
import { cn } from '@/lib/utils';
import { LoginHelp } from '@/passwords/LoginHelp';
import TenantIdentity from '@/shell/TenantIdentity';
import { SignupWay } from '@/signup/SignupWay';
import { signInReason } from '@/stagePages';
import { coverStrip, readCoverEdge, type CoverEdge } from './coverEdge';

// a low window (a notebook at 1280×593) keeps everything on screen by giving up room between the parts, never a part
const label = 'm-0 text-sm font-semibold text-[#30453d]';
const field = 'h-13 w-full min-w-0 rounded-xl border border-[#8b9a92] bg-white px-4 font-[inherit] text-[0.95rem] text-(--ink) transition-[border-color,box-shadow] duration-150 placeholder:text-[#5d6f67] hover:border-[#667a70] focus:border-(--green) focus:shadow-[0_0_0_4px_color-mix(in_srgb,var(--green)_13%,transparent)] focus:outline-none motion-reduce:transition-none';
const quiet = 'rounded-sm text-inherit underline-offset-4 transition-colors hover:text-(--green) hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--green)';

/**
 * The way in. The company's cover is a finished piece: it shows whole, with nothing over it, and the page takes the
 * colour of its edge, so the white sheet of the form lies on the piece itself. With no cover, and for the operation,
 * the sheet lies on the brand panel.
 */
export default function LoginPage({
  tenant,
  onSignIn,
  landing,
  version,
}: {
  tenant: TenantBranding;
  onSignIn: (loginIdentifier: string, password: string) => Promise<IdentitySession>;
  landing: (session: IdentitySession) => string;
  /** The version of this deploy; empty when run locally. */
  version: string;
}) {
  const navigate = useNavigate();
  // who comes from the signup page arrives with the login already written
  const arrived = useLocation().state as { login?: string } | null;
  const [loginIdentifier, setLoginIdentifier] = useState(arrived?.login ?? '');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError('');
    setIsSubmitting(true);
    try {
      const session = await onSignIn(loginIdentifier.trim(), password);
      navigate(landing(session), { replace: true });
    } catch (submitError) {
      setError(submitError instanceof Error ? submitError.message : 'Ocorreu um erro inesperado. Tente novamente.');
    } finally {
      setIsSubmitting(false);
    }
  }

  const platform = tenant.tenantKey === 'platform';
  usePortalAhead(platform ? 'management' : tenant.partnerPortal ? null : 'learner');
  const art = platform ? null : tenant.bannerReference || null;
  const [edge, setEdge] = useState<CoverEdge | null>(null);
  // a piece wider than tall is shorter than the square it sits in: the phone's strip follows the piece
  const [ratio, setRatio] = useState(1);
  const strip = coverStrip(edge);

  return (
    <section
      aria-label={platform ? 'Acesso à plataforma' : 'Acesso ao portal da empresa'}
      className={cn(
        'grid min-h-[calc(100svh-0.25rem)] font-learner max-[760px]:grid-cols-1 max-[760px]:grid-rows-[auto_1fr]',
        art ? 'grid-cols-[min(calc(100svh-0.25rem),56vw)_minmax(0,1fr)]' : 'grid-cols-[minmax(0,1.04fr)_minmax(25rem,0.96fr)]',
      )}
      style={{ background: art ? edge?.color ?? 'var(--surface-soft)' : '#0b241f' }}
    >
      {art ? (
        <div
          className="relative grid min-h-0 place-items-center overflow-hidden max-[760px]:block max-[760px]:h-[calc(var(--cover-side)*var(--cover-ratio)*var(--cover-keep))] max-[760px]:[--cover-side:min(100vw,32rem)]"
          style={{ '--cover-ratio': ratio, '--cover-keep': strip.keep, '--cover-top': strip.top } as CSSProperties}
        >
          <img
            alt={`Capa de ${tenant.tenantName}`}
            className="block aspect-square max-h-[calc(100svh-0.25rem)] w-full object-contain max-[760px]:absolute max-[760px]:top-[calc(var(--cover-side)*var(--cover-ratio)*var(--cover-top)*-1)] max-[760px]:left-1/2 max-[760px]:aspect-auto max-[760px]:h-[calc(var(--cover-side)*var(--cover-ratio))] max-[760px]:w-(--cover-side) max-[760px]:max-w-none max-[760px]:-translate-x-1/2"
            onLoad={(event) => {
              const image = event.currentTarget;
              setEdge(readCoverEdge(image));
              setRatio(image.naturalWidth > 0 ? Math.min(1, image.naturalHeight / image.naturalWidth) : 1);
            }}
            src={art}
          />
        </div>
      ) : (
        // the panel runs under the sheet, to the far side of the page: the sheet lies on it
        <div
          className={cn('login-brand-panel col-span-full row-start-1 min-h-[calc(100svh-0.25rem)] max-[760px]:min-h-0 max-[760px]:pb-14 [@media(max-height:680px)]:py-8', platform && 'has-banner')}
          style={platform ? ({ '--login-banner': 'url("/platform-login-banner.jpg")' } as CSSProperties) : undefined}
        >
          <TenantIdentity tenant={tenant} compact={false} logoAlone />
          <div className="login-intro">
            {platform ? (
              <>
                <p className="eyebrow">OPERAÇÃO DA PLATAFORMA</p>
                <h1>Gestão segura dos clientes.</h1>
                <p>Acesse a área de operação do SIPAT Online.</p>
              </>
            ) : (
              <>
                <p className="eyebrow">CONTEÚDOS DO SEU TREINAMENTO</p>
                <h1>Aprender também faz parte de cuidar.</h1>
                <p>
                  Acesse os vídeos e demais conteúdos que sua empresa preparou para
                  o treinamento.
                </p>
              </>
            )}
          </div>
          <span className="login-caption">
            {platform ? 'Acesso exclusivo para operadores' : 'Ambiente de aprendizagem da empresa'}
          </span>
        </div>
      )}
      <div
        className={cn(
          'relative z-10 col-start-2 row-start-1 m-4 ml-0 grid min-w-0 grid-rows-[1fr_auto] justify-items-center gap-4 rounded-[1.75rem] bg-white px-8 pt-6 pb-5 [@media(max-height:680px)]:gap-2 [@media(max-height:680px)]:pt-3.5 [@media(max-height:680px)]:pb-3 shadow-[0_0_0_1px_rgb(15_35_28/0.07),0_1.125rem_3rem_rgb(15_35_28/0.13)] outline-none',
          'max-[760px]:col-start-1 max-[760px]:row-start-2 max-[760px]:m-0 max-[760px]:rounded-b-none max-[760px]:px-5.5 max-[760px]:pb-4',
          !art && 'max-[760px]:-mt-7',
        )}
        id="app-content"
        tabIndex={-1}
      >
        <form aria-labelledby="login-form-title" className="grid w-full max-w-[23.75rem] content-start self-center max-[760px]:self-start" onSubmit={handleSubmit}>
          {art && (
            <h1 className="m-0 mb-7 font-[inherit] max-[760px]:mb-4 [@media(max-height:680px)]:mb-3.5 [&_.sipat-default-logo]:size-11 [&_.tenant-identity]:gap-3 [&_.tenant-logo]:h-11 [&_.tenant-logo]:w-auto [&_.tenant-logo]:max-w-40 [&_.tenant-logo]:object-contain max-[760px]:[&_.tenant-logo]:h-9 [&_.tenant-name]:text-base [&_.tenant-name]:font-bold [&_.tenant-name]:text-(--ink)">
              <TenantIdentity tenant={tenant} compact={false} logoAlone />
            </h1>
          )}
          <h2 className="m-0 mb-6 [@media(max-height:680px)]:mb-3.5 font-title text-3xl leading-[1.15] font-extrabold tracking-[-0.03em] text-balance text-(--ink) max-[760px]:mb-4 max-[760px]:text-[1.5625rem]" id="login-form-title">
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
              className="absolute top-1/2 right-1.5 min-h-10.5 min-w-18 -translate-y-1/2 cursor-pointer rounded-[0.625rem] border-0 bg-transparent px-2 font-[inherit] text-[0.8125rem] font-bold text-(--green) hover:bg-(--green-soft) focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--green)"
              onClick={() => setShowPassword((visible) => !visible)}
              type="button"
            >
              {showPassword ? 'Ocultar' : 'Mostrar'}
            </button>
          </div>
          {error && <p className="form-error m-0 mb-3 text-sm" role="alert">{error}</p>}
          <button
            aria-busy={isSubmitting}
            className="mt-1.5 flex min-h-13.5 w-full cursor-pointer items-center justify-center rounded-xl border-0 bg-(--green) px-4 font-[inherit] text-base font-bold text-white shadow-[0_0.6rem_1.25rem_color-mix(in_srgb,var(--green)_22%,transparent)] transition-[background-color,box-shadow,translate] duration-150 hover:not-disabled:-translate-y-px hover:not-disabled:bg-[color-mix(in_srgb,var(--green)_88%,#0b241f)] focus-visible:outline-3 focus-visible:outline-offset-3 focus-visible:outline-(--green) disabled:cursor-wait disabled:opacity-70 motion-reduce:transition-none motion-reduce:hover:translate-y-0"
            disabled={isSubmitting}
          >
            {isSubmitting ? 'Entrando...' : 'Entrar'}
          </button>
          {platform
            ? <p className="m-0 mt-4 text-center text-xs text-[#4a5d56]">Acesso exclusivo para a equipe de operação.</p>
            : <div className="mt-2"><SignupWay /></div>}
          {signInReason() && <p className="m-0 mt-3 text-center text-xs text-muted-foreground motion-safe:animate-arrive" role="status">{signInReason()}</p>}
        </form>
        <div className="flex flex-wrap items-center justify-center gap-x-5 gap-y-2 text-xs text-[#5d6f67]">
          <LanguageSwitch />
          <Link className={quiet} to="/privacidade">Aviso legal e privacidade (LGPD)</Link>
          {version && <Link className={quiet} title="Ver o que mudou em cada versão" to="/novidades">Versão {version} · o que mudou</Link>}
        </div>
      </div>
    </section>
  );
}
