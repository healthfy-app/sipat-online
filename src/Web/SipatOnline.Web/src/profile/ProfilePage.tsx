import { Camera, Download, Trash2, UserRound } from 'lucide-react';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { getMyDataPdf, getMyProfile, removeProfilePicture, saveProfilePicture, type MyProfile } from '@/api';
import { stageColors } from '@/branding';
import { Button } from '@/components/ui/button';
import { box, boxText, boxTitle, itemMeta, itemTitle } from '@/learning/box';
import { saveFile } from '@/lib/saveFile';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
import { MyBuddy } from '@/ranking/MyBuddy';
import { ActionButton, Eyebrow } from '@/ranking/Stage';
import { pageArrival } from '@/ui/motion';
import { Avatar } from './Avatar';
import { profilePictureBase64 } from './profilePicture';

const say = (error: unknown): string => (error instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
  : error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');
// in the participant's area a button inherits the font of the page: size and weight are said with !
const action = 'rounded-xl text-[0.9375rem]! font-bold!';

/**
 * Each person's own page: the picture they choose, what the company filled in about them, and everything the platform
 * keeps, to read and take. It stands on its own: it does not depend on the chat or on the comments being on.
 */
export default function ProfilePage({ brandColor, live3d = false }: {
  brandColor?: string | null;
  /** The company has the 3D character on: the avatar comes alive where the device draws it. */
  live3d?: boolean;
}) {
  const [profile, setProfile] = useState<MyProfile | null>(null);
  const [failure, setFailure] = useState('');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let current = true;
    setFailure('');
    getMyProfile().then(loaded => { if (current) setProfile(loaded); }, (error: unknown) => { if (current) setFailure(say(error)); });
    return () => { current = false; };
  }, [attempt]);

  return <div className={cn('mx-auto grid w-full max-w-5xl content-start gap-4 text-foreground', pageArrival)}>
    {!profile && <header className="grid gap-[0.15rem]">
      <h1 className="m-0 text-[clamp(1.375rem,2.2vw,1.875rem)] leading-[1.15] font-extrabold">Meu perfil</h1>
      <p className={cn('m-0', itemMeta)}>Sua foto e os seus dados na plataforma.</p>
    </header>}
    {failure && <div className={cn('grid justify-items-start gap-3', box)} role="alert">
      <p className={cn('m-0', boxText)}>Não foi possível abrir o seu perfil. {failure}</p>
      <Button className={action} onClick={() => setAttempt(value => value + 1)} size="lg" variant="outline">Tentar de novo</Button>
    </div>}
    {!profile && !failure && <LoadingState className="list-state">Carregando o seu perfil...</LoadingState>}
    {profile && <>
      <Hero brandColor={brandColor} live3d={live3d} onChanged={picture => setProfile({ ...profile, picture })} profile={profile} />
      <div className="grid items-start gap-4 lg:grid-cols-2">
        <Registration profile={profile} />
        <MyData />
      </div>
    </>}
  </div>;
}

function Card({ title, children }: { title: string; children: ReactNode }) {
  return <section aria-label={title} className={cn('grid gap-4', box)}>
    <h2 className={boxTitle}>{title}</h2>
    {children}
  </section>;
}

/**
 * The top of the page, in the company's colours like the games ranking: the person's photo and name on the left, with
 * the way to change the photo, and their own character on the right: its picture, alive in 3D where the company has it on.
 */
function Hero({ profile, brandColor, live3d, onChanged }: { profile: MyProfile; brandColor?: string | null; live3d: boolean; onChanged: (picture: string | null) => void }) {
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState<{ text: string; failed: boolean } | null>(null);
  const run = async (work: () => Promise<string | null>, done: string) => {
    setBusy(true);
    setNote(null);
    try { onChanged(await work()); setNote({ text: done, failed: false }); }
    catch (error) { setNote({ text: say(error), failed: true }); }
    finally { setBusy(false); }
  };
  const place = [profile.unit, profile.sector].filter(Boolean).join(' · ');
  return <section aria-label="Meu perfil" className="relative isolate overflow-hidden rounded-[2rem] bg-(--rank-deep) font-rank text-white shadow-[0_24px_60px_-32px_rgb(0_0_0/60%)]"
    style={stageColors(brandColor)}>
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(110%_90%_at_15%_0%,var(--rank-glow)_0%,var(--rank-mid)_50%,var(--rank-deep)_100%)]" />
    <div aria-hidden="true" className="pointer-events-none absolute inset-x-0 top-0 -z-10 h-px bg-linear-to-r from-transparent via-white/25 to-transparent" />
    <div className="grid gap-6 p-6 sm:p-8 md:grid-cols-[minmax(0,1fr)_17rem] md:items-stretch lg:grid-cols-[minmax(0,1fr)_19rem]">
      <div className="grid content-center justify-items-start gap-5 max-md:justify-items-center max-md:text-center">
        <Eyebrow icon={UserRound}>Meu perfil</Eyebrow>
        <div className="flex items-center gap-5 max-sm:flex-col">
          <Avatar className="size-28 shrink-0 text-3xl font-extrabold ring-4 ring-white/15 sm:size-32" key={profile.picture} name={profile.name} picture={profile.picture} />
          <div className="grid min-w-0 gap-1">
            <h1 className="m-0 font-display text-[clamp(1.625rem,3vw,2.25rem)] leading-[1.1] font-extrabold wrap-anywhere">{profile.name}</h1>
            {profile.company && <p className="m-0 font-bold text-(--rank-tint) wrap-anywhere">{profile.company}</p>}
            {place && <p className="m-0 text-sm text-white/70 wrap-anywhere">{place}</p>}
          </div>
        </div>
        <input accept="image/*" aria-label="Escolher a foto de perfil" className="sr-only" ref={input} tabIndex={-1} type="file"
          onChange={event => {
            const file = event.target.files?.[0];
            event.target.value = '';
            if (file) void run(async () => (await saveProfilePicture(await profilePictureBase64(file))).picture, 'Foto atualizada.');
          }} />
        <div className="flex flex-wrap gap-2 max-md:justify-center">
          <ActionButton disabled={busy} onClick={() => input.current?.click()}><Camera aria-hidden="true" className="size-4" />{busy ? 'Aguarde…' : profile.picture ? 'Trocar foto' : 'Escolher foto'}</ActionButton>
          {profile.picture && <button className="m-0 inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-full border-0 bg-white/10 px-5 font-display text-[0.9375rem] font-bold text-white ring-1 ring-white/20 ring-inset transition-[transform,background-color] duration-150 hover:bg-white/16 active:scale-[0.97] disabled:cursor-default disabled:opacity-55 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)"
            disabled={busy} onClick={() => void run(async () => { await removeProfilePicture(); return null; }, 'Foto removida.')} type="button"><Trash2 aria-hidden="true" className="size-4" />Remover</button>}
        </div>
        {note && <p className={cn('m-0 text-sm font-bold', note.failed ? 'text-red-200' : 'text-(--rank-tint)')} role={note.failed ? 'alert' : 'status'}>{note.text}</p>}
        <p className="m-0 max-w-[34rem] text-sm leading-relaxed text-white/65">
          A foto é opcional. Ela aparece ao lado do seu nome para os colegas da sua empresa, nos comentários dos vídeos, no chat e no ranking dos jogos.
        </p>
      </div>
      <MyBuddy avatar={profile.avatar ?? null} brandColor={brandColor} compact from="/perfil" live={live3d} />
    </div>
  </section>;
}

function Registration({ profile }: { profile: MyProfile }) {
  const lines: [string, string | null][] = [
    ['Nome', profile.name], ['Login', profile.login], ['Matrícula', profile.registration], ['E-mail', profile.email],
    ['Telefone', profile.phone], ['Unidade', profile.unit], ['Setor', profile.sector], ['Coordena', profile.coordinates?.join(', ') || null],
  ];
  return <Card title="Cadastro">
    <dl className="m-0 grid divide-y divide-border">
      {lines.filter(([, value]) => value).map(([label, value]) => (
        <div className="grid grid-cols-[7rem_minmax(0,1fr)] items-baseline gap-3 py-2.5 first:pt-0 last:pb-0" key={label}>
          <dt className={itemMeta}>{label}</dt>
          <dd className={cn('m-0', itemTitle)}>{value}</dd>
        </div>
      ))}
    </dl>
    <p className={cn('m-0 text-muted-foreground', boxText)}>Algo errado? Quem corrige é a administração ou o RH da sua empresa: peça em “Pedir ajuda”, no chat.</p>
  </Card>;
}

function MyData() {
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState('');
  const download = async () => {
    setBusy(true);
    setNote('');
    try {
      saveFile(await getMyDataPdf(), 'meus-dados-sipat-online.pdf');
      setNote('Arquivo baixado.');
    } catch (error) { setNote(say(error)); } finally { setBusy(false); }
  };
  return <Card title="Meus dados">
    <p className={cn('m-0 text-muted-foreground', boxText)}>
      Baixe um PDF com o que a plataforma guarda sobre você: cadastro, treinamentos, comentários, mensagens do chat e pedidos de ajuda.
    </p>
    <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
      <Button className={action} disabled={busy} onClick={() => void download()} size="lg" variant="outline"><Download aria-hidden="true" />{busy ? 'Preparando…' : 'Baixar meus dados'}</Button>
      <Link className="text-sm font-bold text-foreground underline underline-offset-2" to="/privacidade">Aviso de privacidade</Link>
      {note && <span className={itemMeta} role="status">{note}</span>}
    </div>
  </Card>;
}
