import { ArrowLeft } from 'lucide-react';
import { useCallback, useState, type FormEvent } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import type { TenantBranding } from '@/api';
import { cn } from '@/lib/utils';
import { BuildingBadge } from './badge/BuildingBadge';
import { emptyDraft, forget, keepDraft, markSharedDevice, readDraft, readSent, type Draft, type Sent } from './draft';
import { OpeningSignup } from './OpeningSignup';
import type { PictureSource } from './PictureStep';
import { SignupFormActions } from './SignupFormActions';
import { Company, Stage } from './SignupStage';
import { SignupStepFields } from './SignupStepFields';
import { checkSubmit, doorSlot, stepOf, titles, type Errors } from './signupSteps';
import TypeKey from './TypeKey';
import { useLeftHalfway } from './useLeftHalfway';
import { useSignupOpening } from './useSignupOpening';
import { useSignupSending } from './useSignupSending';
import { useSignupSteps } from './useSignupSteps';
import WaitingScreen from './WaitingScreen';

export default function SignupForm({ linkKey, tenant, onEnter }: {
  /** Null is who came from the login page, without a key. */
  linkKey: string | null; tenant: TenantBranding; onEnter: (login: string, password: string) => Promise<void>;
}) {
  const location = useLocation();
  const navigate = useNavigate();
  const slot = linkKey ?? doorSlot;
  const [draft, setDraft] = useState<Draft>(() => readDraft(slot));
  const [source, setSource] = useState<PictureSource | null>(null);
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<Errors>({});
  const [sent, setSent] = useState<Sent | null>(() => readSent(slot));
  const { opening, closed, setClosed, doorless, links, unreachable, openAgain } = useSignupOpening(linkKey, sent);
  const { steps, index, step, direction, go, back } = useSignupSteps(opening, draft);

  /** What the server did not take, beside the field it is about, on the step that has it. */
  const show = (wrong: Errors) => {
    setErrors(wrong);
    const place = steps.findIndex(item => Object.keys(wrong).some(name => stepOf[name as keyof Errors] === item));
    if (place >= 0 && place !== index) go(place);
  };
  const { busy, note, setNote, send, reset } = useSignupSending({ linkKey, slot, opening, draft, password, steps, onSent: setSent, onClosed: setClosed, onWrong: show });

  const change = useCallback((part: Partial<Draft>) => {
    setDraft(current => { const next = { ...current, ...part }; keepDraft(slot, next); return next; });
    setErrors({});
    setNote('');
  }, [slot, setNote]);

  const startOver = () => {
    forget(slot);
    reset();
    setDraft(emptyDraft); setSource(null); setPassword(''); setErrors({}); setSent(null);
    go(0, true);
  };
  useLeftHalfway(draft, password, sent, startOver);

  if (sent) {
    return <WaitingScreen atLogin={linkKey === null} draft={draft} onAnother={() => { markSharedDevice(); startOver(); }} onEnter={login => (password ? onEnter(login, password) : Promise.resolve(navigate('/login', { state: { login } })))}
      onStartOver={startOver} password={password !== ''} sent={sent} tenant={tenant} />;
  }
  if (closed || doorless) {
    return <TypeKey onKey={typed => { setClosed(''); navigate({ pathname: location.pathname, hash: `#${typed}` }); openAgain(); }} problem={closed || undefined} tenant={tenant}
      title={linkKey === null ? 'O cadastro por aqui foi encerrado' : undefined} />;
  }
  if (!opening || !step) {
    return <Stage title={unreachable ? 'Não foi possível abrir o cadastro' : 'Vamos criar o seu acesso'} top={<Company tenant={tenant} />}>
      <OpeningSignup onRetry={openAgain} unreachable={unreachable} />
    </Stage>;
  }

  function submit(event: FormEvent) {
    event.preventDefault();
    if (busy || !opening || !step) return;
    const wrong = checkSubmit(step, draft, opening, password);
    setErrors(wrong);
    if (Object.keys(wrong).length > 0) return;
    if (step === 'password') void send();
    else go(index + 1);
  }

  return <Stage aside={<BuildingBadge draft={draft} opening={opening} tenant={tenant} />} progress={{ step: index + 1, of: steps.length }} title={titles[step]}
    top={index === 0 ? <Company tenant={tenant} /> : <button className="m-0 -ml-2 inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-xl border-0 bg-transparent px-2 text-[1.0625rem] font-medium text-moss-58 hover:text-white focus-visible:outline-3 focus-visible:outline-signal" onClick={back} type="button"><ArrowLeft aria-hidden="true" className="size-5" />Voltar</button>}>
    <form className="flex flex-1 flex-col gap-6" noValidate onSubmit={submit}>
      <div className={cn('grid gap-5', direction === 'next' ? 'motion-safe:*:animate-step-next' : 'motion-safe:*:animate-step-back',
        '*:nth-2:[animation-delay:45ms] *:nth-3:[animation-delay:90ms] *:nth-4:[animation-delay:135ms]')} key={step}>
        <SignupStepFields draft={draft} errors={errors} onChange={change} onPassword={value => { setPassword(value); setErrors({}); setNote(''); }} onSource={setSource}
          opening={opening} password={password} source={source} step={step} />
      </div>
      <SignupFormActions busy={busy} links={links} note={note} onRemovePicture={() => { change({ picture: null }); setSource(null); }} onSkip={() => go(index + 1)}
        opening={opening} picture={draft.picture} step={step} />
    </form>
  </Stage>;
}
