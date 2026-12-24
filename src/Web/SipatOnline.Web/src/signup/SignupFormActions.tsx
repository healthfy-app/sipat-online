import { Link } from 'react-router-dom';
import type { SignupOpening } from '@/api';
import { cn } from '@/lib/utils';
import { mainButton, quietOnWhite } from './look';
import { Actions } from './SignupStage';
import { typeKeyAddress, type Step } from './signupSteps';

/** What there is to do in a step: go on (at the end, create), and the ways out that step has. */
export function SignupFormActions({ step, opening, picture, note, busy, links, onRemovePicture, onSkip }: {
  step: Step; opening: SignupOpening; picture: string | null; note: string; busy: boolean; links: boolean;
  onRemovePicture: () => void; onSkip: () => void;
}) {
  return <Actions>
    {note && <p aria-live="polite" className={cn('m-0 text-center text-base leading-snug font-semibold', busy ? 'text-ink-muted' : 'text-danger')} role={busy ? 'status' : 'alert'}>{note}</p>}
    <button aria-busy={busy} className={mainButton} disabled={busy} type="submit">{step !== 'password' ? 'Continuar' : busy ? 'Criando o seu cadastro…' : 'Criar meu cadastro'}</button>
    {step === 'who' && <div className="flex flex-wrap justify-center gap-x-2">
      <Link className={quietOnWhite} to="/login">Já tenho acesso</Link>
      {links && <Link className={quietOnWhite} to={typeKeyAddress}>Tenho uma chave</Link>}
    </div>}
    {step === 'picture' && (picture
      ? <button className={quietOnWhite} onClick={onRemovePicture} type="button">Tirar esta foto</button>
      : opening.picture === 'optional' && <button className={quietOnWhite} onClick={onSkip} type="button">Pular por enquanto</button>)}
  </Actions>;
}
