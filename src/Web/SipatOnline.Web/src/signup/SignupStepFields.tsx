import type { SignupOpening } from '@/api';
import { limits } from '@/lib/limits';
import type { Draft } from './draft';
import { field } from './look';
import PasswordStep from './PasswordStep';
import { PictureStep, type PictureSource } from './PictureStep';
import { PlaceStep } from './PlaceStep';
import Field from './SignupField';
import type { Errors, Step } from './signupSteps';

interface Filled { opening: SignupOpening; draft: Draft; errors: Errors; onChange: (part: Partial<Draft>) => void }

function WhoFields({ opening, draft, errors, onChange }: Filled) {
  return <>
    <Field error={errors.name} title="Nome completo">
      {props => <input {...props} autoCapitalize="words" autoComplete="name" autoCorrect="off" className={field} enterKeyHint="next" maxLength={limits.personName} onChange={event => onChange({ name: event.target.value })} spellCheck={false} value={draft.name} />}
    </Field>
    {/* the login is the registration number of the company: the word is the one they sign in with */}
    {opening.registration !== 'none' && <Field error={errors.registration} title={opening.registration === 'optional' ? 'Login (opcional)' : 'Login'}>
      {props => <input {...props} autoCapitalize="characters" autoComplete="username" autoCorrect="off" className={field} enterKeyHint="next" maxLength={limits.registration} onChange={event => onChange({ registration: event.target.value })} spellCheck={false} value={draft.registration} />}
    </Field>}
  </>;
}

function ContactFields({ opening, draft, errors, onChange }: Filled) {
  return <>
    {opening.email !== 'none' && <Field error={errors.email} title={opening.email === 'optional' ? 'E-mail (opcional)' : 'E-mail'}>
      {props => <input {...props} autoCapitalize="none" autoComplete="email" autoCorrect="off" className={field} enterKeyHint="next" inputMode="email" maxLength={limits.email} onChange={event => onChange({ email: event.target.value })} spellCheck={false} type="email" value={draft.email} />}
    </Field>}
    {opening.phone !== 'none' && <Field error={errors.phone} hint="Com DDD." title={opening.phone === 'optional' ? 'Celular (opcional)' : 'Celular'}>
      {props => <input {...props} autoComplete="tel-national" className={field} enterKeyHint="next" inputMode="tel" maxLength={30} onChange={event => onChange({ phone: event.target.value })} type="tel" value={draft.phone} />}
    </Field>}
  </>;
}

/** The questions of the step on screen. */
export function SignupStepFields({ step, source, onSource, password, onPassword, ...filled }: Filled & {
  step: Step; source: PictureSource | null; onSource: (source: PictureSource) => void; password: string; onPassword: (value: string) => void;
}) {
  const { opening, draft, errors, onChange } = filled;
  return <>
    {step === 'who' && <WhoFields {...filled} />}
    {step === 'place' && <PlaceStep errors={errors} onChange={onChange} opening={opening} sectorId={draft.sectorId} unitId={draft.unitId} />}
    {step === 'contact' && <ContactFields {...filled} />}
    {step === 'picture' && <PictureStep error={errors.picture ?? null} onChange={picture => onChange({ picture })} onSource={onSource} source={source} value={draft.picture} />}
    {step === 'password' && <PasswordStep draft={draft} error={errors.password} onChange={onPassword} value={password} />}
  </>;
}
