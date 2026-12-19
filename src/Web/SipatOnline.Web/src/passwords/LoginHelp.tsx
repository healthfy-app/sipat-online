import { Link } from 'react-router-dom';

/**
 * Under the login form: the way back in for who forgot the password (a company's people only; the operation has none
 * here) and who to turn to. The login already typed goes along, so it is not typed twice.
 */
export function LoginHelp({ platform, login }: { platform: boolean; login: string }) {
  if (platform) return <p className="login-help">Acesso exclusivo para a equipe de operação.</p>;
  return <>
    <p className="m-0 mt-1 text-center text-sm">
      <Link className="rounded-sm font-bold text-(--green) underline-offset-4 hover:underline" state={{ login: login.trim() }} to="/esqueci-senha">Esqueci minha senha</Link>
    </p>
    <p className="login-help">Precisa de ajuda? Fale com o administrador da sua empresa.</p>
  </>;
}
