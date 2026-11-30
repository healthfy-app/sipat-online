import { ArrowLeft, Check, Circle, Eye, EyeOff, KeyRound, LogIn } from 'lucide-react';
import { useCallback, useEffect, useId, useMemo, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { ApiError, getSignupStatus, getSignupWays, openSignup, sendSignup, type IdentitySession, type SignupOpening, type SignupReceipt, type SignupStanding, type TenantBranding } from '@/api';
import { cn } from '@/lib/utils';
import { cardBand, cardTheme } from './cardColors';
import { Cracha } from './Cracha';
import { emptyDraft, forget, isSharedDevice, KEEP_FOR, keepDraft, keepSent, markSharedDevice, readDraft, readSent, type Draft, type Sent } from './draft';
import { failure, field, mainButton, heading, hint, label, outlineButton, quietOnGreen, quietOnWhite, typeface, yellowButton } from './look';
import { isEasyToGuess, isLongEnough, OWN_PASSWORD_LENGTH } from './ownPassword';
import { PictureStep, type PictureSource } from './PictureStep';
import { PlaceStep } from './PlaceStep';
import { cleanKey, drawReceipt, KEY_LENGTH, keyInAddress, shownKey } from './signupKey';
import { guillocheOnColor, plate } from './textures';

type Step = 'who' | 'place' | 'contact' | 'picture' | 'password';
/** What the device keeps of a form is kept by the key it is of; without one, under this name. */
const doorSlot = 'tela-de-login';
/** The page that asks for a key, for who has one and came without it in the address. */
const typeKeyAddress = '/cadastro?chave=1';
type Errors = Partial<Record<'name' | 'registration' | 'email' | 'phone' | 'unit' | 'sector' | 'picture' | 'password', string>>;

const titles: Record<Step, string> = {
  who: 'Vamos criar o seu acesso', place: 'Onde você trabalha?', contact: 'Como falar com você?', picture: 'Agora, a sua foto', password: 'Por fim, a sua senha',
};
const stepOf: Record<keyof Errors, Step> = {
  name: 'who', registration: 'who', email: 'contact', phone: 'contact', unit: 'place', sector: 'place', picture: 'picture', password: 'password',
};
const offline = 'Sem conexão com o servidor. Confira a internet e tente de novo.';
const say = (error: unknown) => (error instanceof TypeError ? offline : error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');
const wait = (milliseconds: number) => new Promise(resolve => window.setTimeout(resolve, milliseconds));
/** The answer did not come, or the server is taking breath with everyone signing up at once: asking again is the thing to do. */
const isPassing = (error: unknown) => error instanceof TypeError ||
  (error instanceof ApiError && (error.code === 'signup.busy' || error.status >= 502 || (error.status === 429 && !error.code)));
/** Longer each time, and never the same for everyone, so a whole shift does not come back at the same instant. */
const breath = (tries: number) => wait(Math.min(14_000, 1200 * 2 ** tries) + Math.random() * 800);
const firstName = (name: string) => name.trim().split(/\s+/)[0] ?? '';
/** The login a registration becomes, as the server keeps it: "12.345-6" signs in as 123456. */
const loginOf = (registration: string) => registration.replace(/[^\p{L}\p{N}]/gu, '').toUpperCase();

/** The steps a link has: what it already says, or does not ask, is not a step. */
export function stepsOf(opening: SignupOpening): Step[] {
  const asksUnit = !opening.unit && opening.units.length > 0;
  const asksSector = !opening.sector && opening.units.some(unit => unit.sectors.length > 0);
  return ['who', ...(asksUnit || asksSector ? ['place' as const] : []), ...(opening.email !== 'none' || opening.phone !== 'none' ? ['contact' as const] : []),
    ...(opening.picture !== 'none' ? ['picture' as const] : []), 'password'];
}

/** What is missing or wrong in a step, in the words of who fills it in. The server checks everything again. */
export function checkStep(step: Step, draft: Draft, opening: SignupOpening, password = ''): Errors {
  const errors: Errors = {};
  if (step === 'who') {
    const words = draft.name.trim().split(/\s+/).filter(Boolean);
    if (words.length < 2) errors.name = 'Escreva o seu nome completo: nome e sobrenome.';
    else if (!/^[\p{Script=Latin}\p{M}'’. -]+$/u.test(words.join(' '))) errors.name = 'Escreva o nome só com letras.';
    if (opening.registration === 'required' && !draft.registration.trim()) errors.registration = 'Escreva o seu login.';
  }
  if (step === 'contact') {
    if (!draft.email.trim() ? opening.email === 'required' : !/^\S+@\S+\.\S+$/.test(draft.email.trim())) errors.email = 'Escreva um e-mail válido, como nome@empresa.com.br.';
    const digits = draft.phone.replace(/\D/g, '').replace(/^55(?=\d{10,11}$)/, '');
    if (!draft.phone.trim() ? opening.phone === 'required' : digits.length !== 10 && digits.length !== 11) errors.phone = 'Escreva o telefone com DDD.';
  }
  if (step === 'place') {
    const unit = opening.units.find(item => item.id === (opening.unit?.id ?? draft.unitId));
    if (!opening.unit && opening.units.length > 0 && !unit) errors.unit = 'Escolha a sua unidade.';
    else if (!opening.sector && unit && unit.sectors.length > 0 && !unit.sectors.some(item => item.id === draft.sectorId)) errors.sector = 'Escolha o seu setor.';
  }
  if (step === 'picture' && opening.picture === 'required' && !draft.picture) errors.picture = 'Tire ou escolha uma foto.';
  if (step === 'password') {
    if (!isLongEnough(password)) errors.password = `A senha precisa de pelo menos ${OWN_PASSWORD_LENGTH} caracteres.`;
    else if (isEasyToGuess(password, loginOf(draft.registration), draft.name)) errors.password = 'Essa senha é fácil de adivinhar. Misture letras e números, sem usar o seu nome nem o seu login.';
  }
  return errors;
}

/**
 * The signup of who is of the company and has no access yet: by its link, whose key comes in the address, or straight from
 * the login page, without one. The person puts their own badge together one thing at a time, and at the end the badge
 * waits for the company, on a screen that sees by itself when they are let in.
 */
export default function SignupPage({ tenant, session, onSignIn, onSignOut, landing }: {
  tenant: TenantBranding; session: IdentitySession | null;
  onSignIn: (login: string, password: string) => Promise<IdentitySession>; onSignOut: () => Promise<void>; landing: (session: IdentitySession) => string;
}) {
  const location = useLocation();
  const navigate = useNavigate();
  const key = keyInAddress(location.hash);
  const slot = key ?? doorSlot;
  const typing = !key && new URLSearchParams(location.search).has('chave');
  // signing in from the badge: the page goes on to the trainings, without passing by "you are already in"
  const [entering, setEntering] = useState(false);

  useEffect(() => {
    const title = document.title;
    document.title = `Cadastro · ${tenant.tenantName}`;
    // the page of a key is not for search engines, and tells no other site where the person came from
    const tags = [['robots', 'noindex, nofollow'], ['referrer', 'no-referrer']].map(([name, content]) => {
      const tag = document.createElement('meta');
      tag.name = name;
      tag.content = content;
      document.head.append(tag);
      return tag;
    });
    return () => { document.title = title; tags.forEach(tag => tag.remove()); };
  }, [tenant.tenantName]);

  const enter = async (login: string, password: string) => {
    setEntering(true);
    try {
      const signedIn = await onSignIn(login, password);
      // who comes next on this device does not find this person's badge
      forget(slot);
      navigate(landing(signedIn), { replace: true });
    } catch (error) { setEntering(false); throw error; }
  };
  const page = session && !entering
    ? <AlreadyIn landing={landing} session={session} tenant={tenant} onSignOut={async () => { await onSignOut(); forget(slot); markSharedDevice(); }} />
    : typing ? <TypeKey onKey={typed => navigate({ pathname: location.pathname, hash: `#${shownKey(typed)}` })} tenant={tenant} />
      : <Signup key={slot} linkKey={key} onEnter={enter} tenant={tenant} />;
  return <div className="contents" style={cardTheme(tenant.primaryColor)}>{page}</div>;
}

/** The checker plate of the floor, barely there on the green, with the light falling on it from above. */
function Floor() {
  return <span aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 overflow-hidden">
    <span className="absolute inset-0 bg-[radial-gradient(90%_60%_at_50%_-8%,rgb(127_224_166/17%),transparent_70%)] lg:bg-[radial-gradient(70%_90%_at_24%_-10%,rgb(127_224_166/20%),transparent_70%)]" />
    <span className="absolute inset-0 opacity-[0.07]" style={plate} />
  </span>;
}

/**
 * The page: the green above with what it is about, and the white sheet with what there is to do. On a computer it is the
 * same card, beside the badge that fills in.
 */
function Stage({ top, title, progress, aside, children }: { top: ReactNode; title: ReactNode; progress?: { step: number; of: number }; aside?: ReactNode; children: ReactNode }) {
  const head = useRef<HTMLHeadingElement>(null);
  const step = progress?.step;
  // a new step is read from its top, by the eyes and by a screen reader
  const first = useRef(true);
  useEffect(() => {
    if (first.current) { first.current = false; return; }
    head.current?.focus({ preventScroll: true });
    window.scrollTo(0, 0);
  }, [step]);
  return (
    <div className={cn('relative isolate z-[21] -mt-1 grid min-h-dvh overflow-clip bg-forest text-[#0e2a22] lg:bg-[radial-gradient(90%_120%_at_22%_0%,#1c4a3e_0%,#12332c_48%,#0b241f_100%)] lg:px-8', typeface)} id="app-content" tabIndex={-1}>
      <Floor />
      <div className={cn('mx-auto grid w-full min-w-0 max-w-lg lg:max-w-none lg:items-center lg:justify-center', aside ? 'lg:grid-cols-[22rem_28rem] lg:gap-20' : 'lg:grid-cols-[28rem]')}>
        {aside && <div className="hidden self-stretch lg:block">{aside}</div>}
        <div className="flex min-w-0 flex-col lg:relative lg:isolate lg:my-10 lg:min-h-[36rem] lg:overflow-clip lg:rounded-[36px] lg:shadow-[0_40px_90px_-30px_rgb(0_0_0/70%)] lg:ring-1 lg:ring-white/10 lg:motion-safe:animate-sheet-up">
          {/* on a computer the form is a card too, and its head is of the company's colour, as the badge's */}
          <span aria-hidden="true" className={cn('pointer-events-none absolute inset-0 -z-10 hidden lg:block', cardBand)}><span className="absolute inset-0 opacity-[0.16]" style={guillocheOnColor} /></span>
          <header className="grid gap-4 px-5 pt-[max(1.25rem,env(safe-area-inset-top))] pb-11 text-white sm:px-7">
            <div className="flex min-h-11 items-center">{top}</div>
            {progress && <div className="flex gap-2" role="presentation">
              {Array.from({ length: progress.of }, (_, index) => <span className="h-1.5 flex-1 overflow-hidden rounded-full bg-white/20" key={index}>
                <span className={cn('block size-full origin-left rounded-full bg-signal transition-transform duration-500 ease-out-soft motion-reduce:transition-none', index < progress.step ? 'scale-x-100' : 'scale-x-0')} />
              </span>)}
            </div>}
            <h1 className={cn(heading, 'text-[1.75rem] leading-[1.2] font-bold tracking-[-0.015em] text-balance text-white outline-none!')} ref={head} tabIndex={-1}>
              {progress && <span className="sr-only">Passo {progress.step} de {progress.of}: </span>}
              <span className="block motion-safe:animate-arrive" key={String(title)}>{title}</span>
            </h1>
          </header>
          <div className="-mt-6 flex flex-1 flex-col rounded-t-[28px] bg-white px-5 pt-7 shadow-[0_-14px_30px_-18px_rgb(0_0_0/55%)] max-lg:motion-safe:animate-sheet-up sm:px-7">{children}</div>
        </div>
      </div>
    </div>
  );
}

/** What there is to do next, always in sight at the foot of the page: a long list goes by under it. */
function Actions({ children }: { children: ReactNode }) {
  return <div className="sticky bottom-0 z-10 -mx-5 mt-auto grid gap-2 bg-[linear-gradient(to_top,#fff_calc(100%-1.25rem),rgb(255_255_255/0))] px-5 pt-5 pb-[max(1.25rem,env(safe-area-inset-bottom))] sm:-mx-7 sm:px-7 lg:pb-7">{children}</div>;
}

/** Whose page it is: the company's logo, or the product's mark, and the company's name. */
function Company({ tenant }: { tenant: TenantBranding }) {
  return <span className="flex min-w-0 items-center gap-3">
    <span className="flex h-11 min-w-11 shrink-0 items-center justify-center rounded-xl bg-white px-1.5">
      <img alt="" className="block h-8 w-auto max-w-32 object-contain" src={tenant.logoReference ?? '/favicon.svg'} />
    </span>
    <span className="line-clamp-2 min-w-0 text-[1.0625rem] leading-snug font-semibold wrap-anywhere">{tenant.tenantName}</span>
  </span>;
}

function Field({ title, hint: help, error, children }: { title: string; hint?: string; error?: string; children: (props: { id: string; 'aria-describedby': string | undefined; 'aria-invalid': boolean | undefined }) => ReactNode }) {
  const id = useId();
  const described = [error ? `${id}-error` : '', help ? `${id}-hint` : ''].filter(Boolean).join(' ');
  return <div className="grid gap-2">
    <label className={label} htmlFor={id}>{title}</label>
    {children({ id, 'aria-describedby': described || undefined, 'aria-invalid': error ? true : undefined })}
    {error && <p className={failure} id={`${id}-error`} role="alert">{error}</p>}
    {help && <p className={hint} id={`${id}-hint`}>{help}</p>}
  </div>;
}

/** Someone is signed in on this device: a shared tablet, or the person themselves opening the link again. */
function AlreadyIn({ tenant, session, landing, onSignOut }: { tenant: TenantBranding; session: IdentitySession; landing: (session: IdentitySession) => string; onSignOut: () => Promise<void> }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  return <Stage title="Este aparelho já tem alguém conectado" top={<Company tenant={tenant} />}>
    <p className="m-0 text-[1.0625rem] leading-relaxed">Você está usando o acesso de <strong>{session.displayName}</strong>.</p>
    {error && <p className={cn(failure, 'mt-4')} role="alert">{error}</p>}
    <Actions>
      <Link className={mainButton} to={landing(session)}>Continuar como {firstName(session.displayName)}</Link>
      <button className={quietOnWhite} disabled={busy} type="button" onClick={() => {
        setBusy(true);
        onSignOut().catch((failed: unknown) => setError(say(failed))).finally(() => setBusy(false));
      }}>{busy ? 'Saindo…' : 'Sair e cadastrar outra pessoa'}</button>
    </Actions>
  </Stage>;
}

/**
 * Who has a key on a poster or in a message types it. Who has none is not stopped by that: they go on without it, to the
 * waiting list, and where the link they came by is worth nothing any more that is the way in front of them.
 */
function TypeKey({ tenant, onKey, problem, title = 'Este link não vale mais' }: { tenant: TenantBranding; onKey: (key: string) => void; problem?: string; title?: string }) {
  const [typed, setTyped] = useState('');
  const [error, setError] = useState('');
  const [door, setDoor] = useState(false);
  useEffect(() => {
    let current = true;
    getSignupWays().then(ways => { if (current) setDoor(ways.door); }, () => undefined);
    return () => { current = false; };
  }, []);
  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (typed.length === KEY_LENGTH) onKey(typed);
    else setError(`A chave tem ${KEY_LENGTH} letras e números. Confira se falta algum.`);
  };
  const without = door && <Link className={problem ? mainButton : outlineButton} to="/cadastro">Continuar sem chave</Link>;
  const typedKey = <button className={problem && door ? outlineButton : mainButton} type="submit"><KeyRound aria-hidden="true" />{problem && door ? 'Usar esta chave' : 'Continuar'}</button>;
  return <Stage title={problem ? title : 'Qual é a sua chave de acesso?'} top={<Company tenant={tenant} />}>
    <form className="flex flex-1 flex-col gap-5" noValidate onSubmit={submit}>
      {problem && <p className="m-0 rounded-2xl bg-[#fff5d9] px-4 py-3 text-base leading-relaxed font-medium text-[#5f4700]" role="alert">{problem}</p>}
      <Field error={error} hint="Está no cartaz ou na mensagem que a sua empresa enviou." title={problem ? 'Tem outra chave? Escreva aqui' : 'Chave de acesso'}>
        {props => <input {...props} autoCapitalize="characters" autoComplete="off" autoCorrect="off" className={cn(field, 'text-center font-mono text-xl! tracking-[0.06em] uppercase')} enterKeyHint="go" inputMode="text"
          onChange={event => { setTyped(cleanKey(event.target.value)); setError(''); }} placeholder="XXXXX-XXXXX-XXXXX" spellCheck={false} value={shownKey(typed)} />}
      </Field>
      {door && <p className={cn(hint, 'motion-safe:animate-arrive')}>Sem chave, você faz o cadastro do mesmo jeito e entra na lista de espera até a empresa liberar.</p>}
      <Actions>
        {problem ? <>{without}{typedKey}</> : <>{typedKey}{without}</>}
        <Link className={quietOnWhite} to="/login">Já tenho acesso</Link>
      </Actions>
    </form>
  </Stage>;
}

function Signup({ linkKey, tenant, onEnter }: {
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
    return <Waiting atLogin={linkKey === null} draft={draft} onAnother={() => { markSharedDevice(); startOver(); }} onEnter={login => (password ? onEnter(login, password) : Promise.resolve(navigate('/login', { state: { login } })))}
      onStartOver={startOver} password={password !== ''} sent={sent} tenant={tenant} />;
  }
  if (closed || doorless) {
    return <TypeKey onKey={typed => { setClosed(''); navigate({ pathname: location.pathname, hash: `#${shownKey(typed)}` }); setAttempt(value => value + 1); }} problem={closed || undefined} tenant={tenant}
      title={linkKey === null ? 'O cadastro por aqui foi encerrado' : undefined} />;
  }
  if (!opening || !step) {
    return <Stage title={unreachable ? 'Não foi possível abrir o cadastro' : 'Vamos criar o seu acesso'} top={<Company tenant={tenant} />}>
      {unreachable
        ? <><p className={cn(hint, 'text-[1.0625rem]')} role="alert">{unreachable}</p><Actions><button className={mainButton} onClick={() => setAttempt(value => value + 1)} type="button">Tentar de novo</button></Actions></>
        : <div aria-live="polite" className="grid gap-5" role="status"><span className="sr-only">Abrindo o cadastro…</span>{[0, 1].map(item => <span aria-hidden="true" className="grid gap-2" key={item}>
          <span className="block h-4 w-32 rounded-full bg-[#e9efec] motion-safe:animate-pulse" /><span className="block h-14 rounded-2xl bg-[#eef4f1] motion-safe:animate-pulse" /></span>)}</div>}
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
    top={index === 0 ? <Company tenant={tenant} /> : <button className="m-0 -ml-2 inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-xl border-0 bg-transparent px-2 text-[1.0625rem] font-medium text-[#e4efe9] hover:text-white focus-visible:outline-3 focus-visible:outline-signal" onClick={back} type="button"><ArrowLeft aria-hidden="true" className="size-5" />Voltar</button>}>
    <form className="flex flex-1 flex-col gap-6" noValidate onSubmit={submit}>
      <div className={cn('grid gap-5', direction.current === 'next' ? 'motion-safe:*:animate-step-next' : 'motion-safe:*:animate-step-back',
        '*:nth-2:[animation-delay:45ms] *:nth-3:[animation-delay:90ms] *:nth-4:[animation-delay:135ms]')} key={step}>
        {step === 'who' && <>
          <Field error={errors.name} title="Nome completo">
            {props => <input {...props} autoCapitalize="words" autoComplete="name" autoCorrect="off" className={field} enterKeyHint="next" maxLength={150} onChange={event => change({ name: event.target.value })} spellCheck={false} value={draft.name} />}
          </Field>
          {/* the login is the registration number of the company: the word is the one they sign in with */}
          {opening.registration !== 'none' && <Field error={errors.registration} title={opening.registration === 'optional' ? 'Login (opcional)' : 'Login'}>
            {props => <input {...props} autoCapitalize="characters" autoComplete="username" autoCorrect="off" className={field} enterKeyHint="next" maxLength={64} onChange={event => change({ registration: event.target.value })} spellCheck={false} value={draft.registration} />}
          </Field>}
        </>}
        {step === 'place' && <PlaceStep errors={errors} onChange={change} opening={opening} sectorId={draft.sectorId} unitId={draft.unitId} />}
        {step === 'contact' && <>
          {opening.email !== 'none' && <Field error={errors.email} title={opening.email === 'optional' ? 'E-mail (opcional)' : 'E-mail'}>
            {props => <input {...props} autoCapitalize="none" autoComplete="email" autoCorrect="off" className={field} enterKeyHint="next" inputMode="email" maxLength={200} onChange={event => change({ email: event.target.value })} spellCheck={false} type="email" value={draft.email} />}
          </Field>}
          {opening.phone !== 'none' && <Field error={errors.phone} hint="Com DDD." title={opening.phone === 'optional' ? 'Celular (opcional)' : 'Celular'}>
            {props => <input {...props} autoComplete="tel-national" className={field} enterKeyHint="next" inputMode="tel" maxLength={30} onChange={event => change({ phone: event.target.value })} type="tel" value={draft.phone} />}
          </Field>}
        </>}
        {step === 'picture' && <PictureStep error={errors.picture ?? null} onChange={picture => change({ picture })} onSource={setSource} source={source} value={draft.picture} />}
        {step === 'password' && <PasswordStep draft={draft} error={errors.password} onChange={value => { setPassword(value); setErrors({}); setNote(''); }} value={password} />}
      </div>
      <Actions>
        {note && <p aria-live="polite" className={cn('m-0 text-center text-base leading-snug font-semibold', busy ? 'text-[#52635b]' : 'text-[#b3261e]')} role={busy ? 'status' : 'alert'}>{note}</p>}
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

function PasswordStep({ draft, value, onChange, error }: { draft: Draft; value: string; onChange: (value: string) => void; error?: string }) {
  const [visible, setVisible] = useState(false);
  const login = loginOf(draft.registration);
  const rules: [string, boolean][] = [
    [`${OWN_PASSWORD_LENGTH} caracteres ou mais`, isLongEnough(value)],
    ['Difícil de adivinhar', isLongEnough(value) && !isEasyToGuess(value, login, draft.name)],
  ];
  return <>
    <p className="m-0 text-[1.0625rem] leading-relaxed text-[#30453d]">
      {login ? <>Para entrar, você vai usar o login <strong className="wrap-anywhere text-[#0e2a22]">{login}</strong> e esta senha.</> : 'O seu login aparece no crachá, no final. A senha é você quem escolhe.'}
    </p>
    <Field error={error} title="Crie uma senha">
      {props => <div className="relative">
        {/* the browser keeps the password with the login it belongs to */}
        <input autoComplete="username" className="sr-only" readOnly tabIndex={-1} value={login} aria-hidden="true" name="username" />
        <input {...props} autoCapitalize="none" autoComplete="new-password" autoCorrect="off" className={cn(field, 'pr-14')} enterKeyHint="done" maxLength={128} name="new-password"
          onChange={event => onChange(event.target.value)} spellCheck={false} type={visible ? 'text' : 'password'} value={value} />
        <button aria-label={visible ? 'Ocultar a senha' : 'Mostrar a senha'} aria-pressed={visible} className="absolute top-1/2 right-1.5 m-0 grid size-11 -translate-y-1/2 cursor-pointer place-items-center rounded-xl border-0 bg-transparent p-0 text-[#52635b] hover:bg-(--company-soft) focus-visible:outline-3 focus-visible:outline-(--company)"
          onClick={() => setVisible(current => !current)} type="button">{visible ? <EyeOff aria-hidden="true" className="size-5.5" /> : <Eye aria-hidden="true" className="size-5.5" />}</button>
      </div>}
    </Field>
    <ul aria-label="A senha precisa ter" className="m-0 grid list-none gap-2 p-0">
      {rules.map(([text, done]) => <li className={cn('flex items-center gap-2.5 text-base leading-snug transition-colors', done ? 'font-semibold text-[#0b5a2c]' : 'text-[#52635b]')} key={text}>
        {done ? <Check aria-hidden="true" className="size-5 shrink-0" strokeWidth={3} /> : <Circle aria-hidden="true" className="size-5 shrink-0" strokeWidth={1.75} />}{text}<span className="sr-only">{done ? ': pronto' : ': falta'}</span>
      </li>)}
    </ul>
    <p className={hint}>Ao criar o cadastro, os seus dados são usados como explica o <Link className="font-semibold text-(--company) underline underline-offset-2" target="_blank" to="/privacidade">aviso de privacidade</Link>.</p>
  </>;
}

/** How long until the waiting screen asks again: often at first, when someone is probably looking at it, then less. */
const pause = (since: number) => (since < 60_000 ? 4_000 : since < 600_000 ? 8_000 : 20_000);
/** On a device several people use, the badge of one does not stay on screen for the next. */
const sharedSeconds = 60;

function Waiting({ sent, draft, tenant, password, atLogin, onEnter, onAnother, onStartOver }: {
  sent: Sent; draft: Draft; tenant: TenantBranding; password: boolean;
  /** Asked without a link, from the login page. */
  atLogin: boolean;
  onEnter: (login: string) => Promise<void>; onAnother: () => void; onStartOver: () => void;
}) {
  const [answer, setAnswer] = useState<SignupReceipt | null>(null);
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const shared = isSharedDevice();
  const [left, setLeft] = useState(sharedSeconds);
  const standing: SignupStanding = answer?.status ?? 'pending';
  const settled = answer !== null && answer.status !== 'pending';

  const ask = useCallback(async () => {
    const now = await getSignupStatus(sent.receipt);
    setAnswer(now);
    return now;
  }, [sent.receipt]);

  useEffect(() => {
    if (settled) return;
    let timer = 0;
    let over = false;
    const start = Date.now();
    const next = () => { timer = window.setTimeout(() => void look(), pause(Date.now() - start)); };
    const look = async () => {
      window.clearTimeout(timer);
      if (document.visibilityState === 'hidden') { next(); return; }
      try { await ask(); } catch (error) {
        // the request is of nobody here any more (it waited too long): the form again
        if (error instanceof ApiError && error.status === 404 && !over) { onStartOver(); return; }
      }
      if (!over) next();
    };
    const seen = () => { if (document.visibilityState === 'visible') void look(); };
    void look();
    document.addEventListener('visibilitychange', seen);
    return () => { over = true; window.clearTimeout(timer); document.removeEventListener('visibilitychange', seen); };
    // asks while it is undecided; what it does with the answer does not restart it
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [ask, settled]);

  useEffect(() => {
    if (!shared) return;
    const timer = window.setInterval(() => setLeft(value => value - 1), 1000);
    return () => window.clearInterval(timer);
  }, [shared]);
  useEffect(() => { if (shared && left <= 0) onAnother(); }, [shared, left, onAnother]);

  const press = async () => {
    setBusy(true);
    setNote('');
    try {
      const now = standing === 'pending' ? await ask() : answer;
      if (now?.status === 'approved') await onEnter(now.login ?? sent.login);
      else if (now?.status === 'pending') setNote('Ainda não liberaram. Esta tela continua olhando por você.');
    } catch (error) { setNote(say(error)); } finally { setBusy(false); }
  };

  const name = answer?.name ?? sent.name;
  const login = answer?.login ?? sent.login;
  const place = [answer?.sector ?? sent.sector, answer?.unit ?? sent.unit].filter(Boolean).join(' · ');
  const title = standing === 'approved' ? `Tudo certo, ${firstName(name)}` : standing === 'refused' ? 'Cadastro não liberado' : `Cadastro enviado, ${firstName(name)}`;
  const text = standing === 'approved' ? 'O seu acesso está liberado. Guarde o login do crachá e a senha que você criou.'
    : standing === 'refused' ? `A empresa não liberou este cadastro. Fale com o RH${atLogin ? '' : ' ou com quem enviou o link'}.`
      : 'Você está na lista de espera. Assim que a empresa liberar, esta tela avisa sozinha.';
  const head = useRef<HTMLHeadingElement>(null);
  useEffect(() => { window.scrollTo(0, 0); head.current?.focus({ preventScroll: true }); }, [standing]);

  return (
    <div className={cn('relative isolate z-[21] -mt-1 flex min-h-dvh flex-col overflow-clip bg-forest text-white lg:bg-[radial-gradient(80%_110%_at_50%_0%,#1c4a3e_0%,#12332c_48%,#0b241f_100%)]', typeface)} id="app-content" tabIndex={-1}>
      <Floor />
      <div className="mx-auto flex w-full max-w-md flex-1 flex-col px-5">
        <Cracha className="origin-top motion-safe:animate-hang" sways={standing === 'pending'} company={tenant.tenantName} login={standing === 'refused' ? null : login || null} logo={tenant.logoReference} name={name}
          picture={draft.picture} place={place} state={standing} />
        <div aria-live="polite" className="grid gap-2.5 pt-7 text-center motion-safe:*:animate-arrive *:[animation-delay:500ms] *:nth-2:[animation-delay:580ms] *:nth-3:[animation-delay:660ms]" key={standing}>
          <h1 className={cn(heading, 'text-[1.75rem] leading-[1.2] font-bold tracking-[-0.015em] text-balance text-white outline-none!')} ref={head} tabIndex={-1}>{title}</h1>
          <p className="m-0 text-[1.0625rem] leading-relaxed text-balance text-[#cfe3d8]">{text}</p>
          {standing === 'pending' && login && <p className="m-0 text-base leading-relaxed text-balance text-[#cfe3d8]">Pode fechar se quiser: depois é só entrar com o login <strong className="wrap-anywhere text-white">{login}</strong> e a sua senha.</p>}
        </div>
        {/* on a short screen the badge goes by under the button, which stays in sight */}
        <div className="sticky bottom-0 z-20 -mx-5 mt-auto grid gap-2 bg-[linear-gradient(to_top,#12332c_calc(100%-1.5rem),rgb(18_51_44/0))] px-5 pt-7 pb-[max(1.25rem,env(safe-area-inset-bottom))] lg:static lg:bg-none">
          {note && <p className="m-0 text-center text-base leading-snug font-semibold text-signal" role="status">{note}</p>}
          {standing === 'refused'
            ? <button className={yellowButton} onClick={onStartOver} type="button">Fazer outro cadastro</button>
            : <button aria-busy={busy} className={cn(yellowButton, 'relative overflow-hidden')} disabled={busy} onClick={() => void press()} type="button">
              {/* let in: a light passes over the way in, from time to time */}
              {standing === 'approved' && <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/60 to-transparent motion-safe:block motion-safe:animate-shine" />}
              {standing === 'approved' ? <><LogIn aria-hidden="true" />{busy ? 'Entrando…' : password ? 'Entrar agora' : 'Ir para o login'}</> : busy ? 'Conferindo…' : 'Entrar quando liberar'}
            </button>}
          <button className={quietOnGreen} onClick={onAnother} type="button">Cadastrar outra pessoa neste aparelho</button>
          {shared && left <= 20 && <p className="m-0 text-center text-base text-[#cfe3d8]" role="status">Esta tela volta ao início em {Math.max(0, left)} s.</p>}
        </div>
      </div>
    </div>
  );
}
