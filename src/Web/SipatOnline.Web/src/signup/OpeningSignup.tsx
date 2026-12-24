import { cn } from '@/lib/utils';
import { hint, mainButton } from './look';
import { Actions } from './SignupStage';

/** While the signup opens: the shape of the fields to come, or why it could not be opened and the way to ask again. */
export function OpeningSignup({ unreachable, onRetry }: { unreachable: string; onRetry: () => void }) {
  return unreachable
    ? <><p className={cn(hint, 'text-[1.0625rem]')} role="alert">{unreachable}</p><Actions><button className={mainButton} onClick={onRetry} type="button">Tentar de novo</button></Actions></>
    : <div aria-live="polite" className="grid gap-5 pb-7" role="status"><span className="sr-only">Abrindo o cadastro…</span>{[0, 1].map(item => <span aria-hidden="true" className="grid gap-2" key={item}>
      <span className="block h-4 w-32 rounded-full bg-mist-53 motion-safe:animate-pulse" /><span className="block h-14 rounded-2xl bg-mist-38 motion-safe:animate-pulse" /></span>)}</div>;
}
