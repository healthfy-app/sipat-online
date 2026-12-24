import { Link } from 'react-router-dom';

/**
 * Beside the password field of a company's login: the way back in for who forgot the password. The login already
 * typed goes along, so it is not typed twice. The operation has none here.
 */
export function LoginHelp({ login }: { login: string }) {
  return <Link className="rounded-sm text-sm font-bold text-primary-strong underline-offset-4 hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary-strong"
    state={{ login: login.trim() }} to="/esqueci-senha">Esqueci minha senha</Link>;
}
