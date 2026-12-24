import { ArrowLeft } from 'lucide-react';
import { useCallback, useEffect, useMemo, useRef, useState, type FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { ApiError, getSignupWays, openSignup, sendSignup, type SignupOpening, type TenantBranding } from '@/api';
import { limits } from '@/lib/limits';
import { cn } from '@/lib/utils';
import { Cracha } from './Cracha';
import { emptyDraft, forget, KEEP_FOR, keepDraft, keepSent, markSharedDevice, readDraft, readSent, type Draft, type Sent } from './draft';
import { field, hint, mainButton, quietOnWhite } from './look';
import PasswordStep from './PasswordStep';
import { PictureStep, type PictureSource } from './PictureStep';
import { PlaceStep } from './PlaceStep';
import Field from './SignupField';
import { drawReceipt } from './signupKey';
import { Actions, Company, Stage } from './SignupStage';
import { checkStep, doorSlot, loginOf, stepOf, stepsOf, titles, typeKeyAddress, type Errors } from './signupSteps';
import { breath, isPassing, say } from './signupTalk';
import TypeKey from './TypeKey';
import WaitingScreen from './WaitingScreen';

export default function SignupForm({ linkKey, tenant, onEnter }: {
  /** Null is who came from the login page, without a key. */
  linkKey: string | null; tenant: TenantBranding; onEnter: (login: string, password: string) => Promise<void>;
}) {
  const location = useLocation();
  const navigate = useNavigate();
  const slot = linkKey ?? doorSlot;
  const [opening, setOpening] = useState<SignupOpening | null>(null);
  const [closed, setClosed] = useState('');
  // the company takes nobody from the login page: what is left is a key
  const [doorless, setDoorless] = useState(false);
  const [links, setLinks] = useState(false);
  const [unreachable, setUnreachable] = useState('');
  const [attempt, setAttempt] = useState(0);
  const [draft, setDraft] = useState<Draft>(() => readDraft(slot));
  const [source, setSource] = useState<PictureSource | null>(null);
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<Errors>({});
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState('');
  const [sent, setSent] = useState<Sent | null>(() => readSent(slot));
  const receipt = useRef<string | null>(null);

  useEffect(() => {
    if (sent) return;
    let current = true;
    setUnreachable('');
    const load = async () => {
      for (let tries = 0; current; tries++) {
        try {
          const found = await openSignup(linkKey);
          if (current) setOpening(found);
          return;
        } catch (error) {
          if (!current) return;
          if (error instanceof ApiError && /^signup\.(link|door)\./.test(error.code ?? '')) {
            if (linkKey === null) setDoorless(true); else setClosed(error.message);
            return;
          }
          if (tries >= 3 || !isPassing(error)) { setUnreachable(say(error)); return; }
          await breath(tries);
        }
      }
    };
    void load();
    return () => { current = false; };
  }, [linkKey, attempt, sent]);
  // who came without a key is told of the keys only where there is one to have
  useEffect(() => {
    if (linkKey !== null) return;
    let current = true;
    getSignupWays().then(ways => { if (current) setLinks(ways.links); }, () => undefined);
    return () => { current = false; };
  }, [linkKey]);

  const change = useCallback((part: Partial<Draft>) => {
    setDraft(current => { const next = { ...current, ...part }; keepDraft(slot, next); return next; });
    setErrors({});
    setNote('');
  }, [slot]);

  const steps = useMemo(() => (opening ? stepsOf(opening) : []), [opening]);
  // the step is in the browser's history: its back button goes back one step, and a reload stays where it was, never
  // past something still to fill in
  const asked = Math.max(0, Number((location.state as { step?: number } | null)?.step ?? 0) || 0);
  const reach = opening ? steps.findIndex(step => step === 'password' || Object.keys(checkStep(step, draft, opening)).length > 0) : 0;
  const index = Math.min(asked, reach);
  const step = steps[index];
  // which way the person is going, so the step comes from that side
  const seen = useRef(index);
  const direction = useRef<'next' | 'back'>('next');
  if (seen.current !== index) { direction.current = index > seen.current ? 'next' : 'back'; seen.current = index; }
  const go = (to: number, replace = false) => navigate({ pathname: location.pathname, hash: location.hash }, { state: { step: to }, replace });
  const back = () => {
    const past = (window.history.state as { idx?: number } | null)?.idx ?? 0;
    if (past > 0 && asked === index) navigate(-1); else go(Math.max(0, index - 1), true);
  };

  const startOver = () => {
    forget(slot);
    receipt.current = null;
    setDraft(emptyDraft); setSource(null); setPassword(''); setErrors({}); setNote(''); setSent(null);
    go(0, true);
  };
  // left halfway, on a device that may be of everyone: the form empties itself before the next person gets to it
  const leftHalfway = useRef(startOver);
  leftHalfway.current = startOver;
  useEffect(() => {
    if (sent || (password === '' && Object.values(draft).every(value => !value))) return;
    const timer = window.setTimeout(() => leftHalfway.current(), KEEP_FOR);
    return () => window.clearTimeout(timer);
  }, [draft, password, sent]);

  if (sent) {
    return <WaitingScreen atLogin={linkKey === null} draft={draft} onAnother={() => { markSharedDevice(); startOver(); }} onEnter={login => (password ? onEnter(login, password) : Promise.resolve(navigate('/login', { state: { login } })))}
      onStartOver={startOver} password={password !== ''} sent={sent} tenant={tenant} />;
  }
  if (closed || doorless) {
    return <TypeKey onKey={typed => { setClosed(''); navigate({ pathname: location.pathname, hash: `#${typed}` }); setAttempt(value => value + 1); }} problem={closed || undefined} tenant={tenant}
      title={linkKey === null ? 'O cadastro por aqui foi encerrado' : undefined} />;
  }
  if (!opening || !step) {
    return <Stage title={unreachable ? 'Não foi possível abrir o cadastro' : 'Vamos criar o seu acesso'} top={<Company tenant={tenant} />}>
      {unreachable
        ? <><p className={cn(hint, 'text-[1.0625rem]')} role="alert">{unreachable}</p><Actions><button className={mainButton} onClick={() => setAttempt(value => value + 1)} type="button">Tentar de novo</button></Actions></>
        : <div aria-live="polite" className="grid gap-5 pb-7" role="status"><span className="sr-only">Abrindo o cadastro…</span>{[0, 1].map(item => <span aria-hidden="true" className="grid gap-2" key={item}>
          <span className="block h-4 w-32 rounded-full bg-mist-53 motion-safe:animate-pulse" /><span className="block h-14 rounded-2xl bg-mist-38 motion-safe:animate-pulse" /></span>)}</div>}
    </Stage>;
  }

  /** What the server did not take, beside the field it is about, on the step that has it. */
  const show = (wrong: Errors) => {
    setErrors(wrong);
    const place = steps.findIndex(item => Object.keys(wrong).some(name => stepOf[name as keyof Errors] === item));
    if (place >= 0 && place !== index) go(place);
  };

  async function send() {
    if (!opening) return;
    setBusy(true);
    setNote('');
    for (let tries = 0; ; tries++) {
      try {
        const answer = await sendSignup({
          key: linkKey, receipt: (receipt.current ??= drawReceipt()), name: draft.name.trim(), registration: opening.registration === 'none' ? null : draft.registration.trim() || null,
          email: opening.email === 'none' ? null : draft.email.trim() || null, phone: opening.phone === 'none' ? null : draft.phone.trim() || null,
          unitId: opening.unit?.id ?? draft.unitId, sectorId: opening.sector?.id ?? draft.sectorId, password,
          pictureBase64: draft.picture ? draft.picture.slice(draft.picture.indexOf(',') + 1) : null,
        });
        const kept: Sent = { receipt: receipt.current, login: answer.login ?? '', name: answer.name ?? draft.name, unit: answer.unit, sector: answer.sector };
        keepSent(slot, kept);
        setSent(kept);
        break;
      } catch (error) {
        const code = error instanceof ApiError ? error.code : undefined;
        // the same form goes again, and the receipt makes it the same person
        if (isPassing(error) && tries < 6) {
          setNote('Está demorando mais que o normal. Enviando de novo…');
          await breath(tries);
          continue;
        }
        const wrong = /^signup\.(name|registration|email|phone|unit|sector|picture|password)\.invalid$/.exec(code ?? '')?.[1] as keyof Errors | undefined;
        if (code?.startsWith('signup.link.') || code === 'signup.door.closed') setClosed(say(error));
        else if (wrong && steps.includes(stepOf[wrong])) show({ [wrong]: say(error) });
        else if (code === 'signup.person.exists' || code === 'signup.person.waiting' || code === 'signup.roster.unknown') show({ [opening.registration === 'none' ? 'name' : 'registration']: say(error) });
        else { setNote(say(error)); if (code === 'signup.receipt.invalid') receipt.current = null; }
        break;
      }
    }
    setBusy(false);
  }

  function submit(event: FormEvent) {
    event.preventDefault();
    if (busy || !opening || !step) return;
    const wrong = checkStep(step, draft, opening, password);
    if (step === 'picture' && !draft.picture && opening.picture === 'optional') wrong.picture = 'Tire ou escolha uma foto, ou toque em “Pular por enquanto”.';
    setErrors(wrong);
    if (Object.keys(wrong).length > 0) return;
    if (step === 'password') void send();
    else go(index + 1);
  }

  const unit = opening.units.find(item => item.id === (opening.unit?.id ?? draft.unitId));
  const sector = opening.sector ?? unit?.sectors.find(item => item.id === draft.sectorId);
  const place = [sector?.name, unit?.name].filter(Boolean).join(' · ');
  const badge = <Cracha className="origin-top motion-safe:animate-hang" company={tenant.tenantName} login={loginOf(draft.registration) || null} logo={tenant.logoReference} name={draft.name.trim()}
    picture={draft.picture} place={place} state="building" centred />;

  return <Stage aside={badge} progress={{ step: index + 1, of: steps.length }} title={titles[step]}
    top={index === 0 ? <Company tenant={tenant} /> : <button className="m-0 -ml-2 inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-xl border-0 bg-transparent px-2 text-[1.0625rem] font-medium text-moss-58 hover:text-white focus-visible:outline-3 focus-visible:outline-signal" onClick={back} type="button"><ArrowLeft aria-hidden="true" className="size-5" />Voltar</button>}>
    <form className="flex flex-1 flex-col gap-6" noValidate onSubmit={submit}>
      <div className={cn('grid gap-5', direction.current === 'next' ? 'motion-safe:*:animate-step-next' : 'motion-safe:*:animate-step-back',
        '*:nth-2:[animation-delay:45ms] *:nth-3:[animation-delay:90ms] *:nth-4:[animation-delay:135ms]')} key={step}>
        {step === 'who' && <>
          <Field error={errors.name} title="Nome completo">
            {props => <input {...props} autoCapitalize="words" autoComplete="name" autoCorrect="off" className={field} enterKeyHint="next" maxLength={limits.personName} onChange={event => change({ name: event.target.value })} spellCheck={false} value={draft.name} />}
          </Field>
          {/* the login is the registration number of the company: the word is the one they sign in with */}
          {opening.registration !== 'none' && <Field error={errors.registration} title={opening.registration === 'optional' ? 'Login (opcional)' : 'Login'}>
            {props => <input {...props} autoCapitalize="characters" autoComplete="username" autoCorrect="off" className={field} enterKeyHint="next" maxLength={limits.registration} onChange={event => change({ registration: event.target.value })} spellCheck={false} value={draft.registration} />}
          </Field>}
        </>}
        {step === 'place' && <PlaceStep errors={errors} onChange={change} opening={opening} sectorId={draft.sectorId} unitId={draft.unitId} />}
        {step === 'contact' && <>
          {opening.email !== 'none' && <Field error={errors.email} title={opening.email === 'optional' ? 'E-mail (opcional)' : 'E-mail'}>
            {props => <input {...props} autoCapitalize="none" autoComplete="email" autoCorrect="off" className={field} enterKeyHint="next" inputMode="email" maxLength={limits.email} onChange={event => change({ email: event.target.value })} spellCheck={false} type="email" value={draft.email} />}
          </Field>}
          {opening.phone !== 'none' && <Field error={errors.phone} hint="Com DDD." title={opening.phone === 'optional' ? 'Celular (opcional)' : 'Celular'}>
            {props => <input {...props} autoComplete="tel-national" className={field} enterKeyHint="next" inputMode="tel" maxLength={30} onChange={event => change({ phone: event.target.value })} type="tel" value={draft.phone} />}
          </Field>}
        </>}
        {step === 'picture' && <PictureStep error={errors.picture ?? null} onChange={picture => change({ picture })} onSource={setSource} source={source} value={draft.picture} />}
        {step === 'password' && <PasswordStep draft={draft} error={errors.password} onChange={value => { setPassword(value); setErrors({}); setNote(''); }} value={password} />}
      </div>
      <Actions>
        {note && <p aria-live="polite" className={cn('m-0 text-center text-base leading-snug font-semibold', busy ? 'text-ink-muted' : 'text-danger')} role={busy ? 'status' : 'alert'}>{note}</p>}
        <button aria-busy={busy} className={mainButton} disabled={busy} type="submit">{step !== 'password' ? 'Continuar' : busy ? 'Criando o seu cadastro…' : 'Criar meu cadastro'}</button>
        {step === 'who' && <div className="flex flex-wrap justify-center gap-x-2">
          <Link className={quietOnWhite} to="/login">Já tenho acesso</Link>
          {links && <Link className={quietOnWhite} to={typeKeyAddress}>Tenho uma chave</Link>}
        </div>}
        {step === 'picture' && (draft.picture
          ? <button className={quietOnWhite} onClick={() => { change({ picture: null }); setSource(null); }} type="button">Tirar esta foto</button>
          : opening.picture === 'optional' && <button className={quietOnWhite} onClick={() => go(index + 1)} type="button">Pular por enquanto</button>)}
      </Actions>
    </form>
  </Stage>;
}
