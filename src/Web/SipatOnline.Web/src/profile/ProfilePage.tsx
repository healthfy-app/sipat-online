import { Camera, Download, FileDown, IdCard, RefreshCw, Trash2, UserRound } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { getMyDataPdf, getMyProfile, removeProfilePicture, saveProfilePicture, type MyProfile } from '@/api';
import { stageColors } from '@/branding';
import { saveFile } from '@/lib/saveFile';
import { cn } from '@/lib/utils';
import { MyBuddy } from '@/ranking/MyBuddy';
import { Eyebrow } from '@/ranking/Stage';
import { pageArrival } from '@/ui/motion';
import { Avatar } from './Avatar';
import { profilePictureBase64 } from './profilePicture';
import { getErrorMessage } from '@/lib/errorMessage';

const say = (error: unknown): string => getErrorMessage(error, 'Não foi possível concluir. Tente de novo.');

// in the participant's area a button inherits the font of the page (styles.css): family, size and weight are said with !
const button = 'm-0 inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-full border-0 px-5 font-display! text-[0.9375rem]! font-bold! transition-[transform,background-color] duration-150 active:scale-[0.97] disabled:cursor-default disabled:opacity-55 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)';
/** The first thing to do on the page. */
const primary = cn(button, 'bg-white text-(--rank-ink) shadow-[0_10px_24px_-12px_rgb(0_0_0/70%)]');
/** What stands beside it, on the glass of the green. */
const quiet = cn(button, 'bg-white/10 text-white ring-1 ring-white/20 ring-inset hover:bg-white/16');
/** A part of the page, on the glass of the green like the one the character stands in, as wide as the block. */
const panel = 'grid gap-4 rounded-[2rem] bg-white/6 p-5 ring-1 ring-white/12 ring-inset sm:p-6 md:col-span-2';
const panelTitle = 'm-0 flex items-center gap-2.5 font-display text-xl leading-tight font-bold tracking-[-0.01em] text-white';
const title = 'm-0 font-display text-[clamp(1.625rem,3vw,2.25rem)] leading-[1.1] font-bold tracking-[-0.02em] text-balance text-white wrap-anywhere';
const pulse = 'animate-pulse bg-white/8 motion-reduce:animate-none';

/**
 * Each person's own page, all of it on one block in the company's colours, like the games ranking: the picture they
 * choose and their name, their own character, what the company filled in about them, and everything the platform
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

  return <section aria-label="Meu perfil"
    className="relative isolate mx-auto w-full max-w-5xl overflow-hidden rounded-[2rem] bg-(--rank-deep) font-rank text-base leading-normal text-white shadow-[0_24px_60px_-32px_rgb(0_0_0/60%)] max-sm:rounded-3xl"
    style={stageColors(brandColor)}>
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(110%_70%_at_15%_0%,var(--rank-glow)_0%,var(--rank-mid)_50%,var(--rank-deep)_100%)]" />
    <div aria-hidden="true" className="pointer-events-none absolute inset-x-0 top-0 -z-10 h-px bg-linear-to-r from-transparent via-white/25 to-transparent" />
    {/* the person beside their character; under the two, what the company wrote about them and what the platform keeps */}
    <div className={cn('grid gap-5 p-5 sm:p-7 md:grid-cols-[minmax(0,1fr)_17rem] md:gap-6 lg:grid-cols-[minmax(0,1fr)_19rem] lg:p-8', pageArrival)}>
      {profile
        ? <>
            <Identity onChanged={picture => setProfile({ ...profile, picture })} profile={profile} />
            {/* the character keeps its own height: beside a long name it stands in the middle, not stretched */}
            <div className="self-center"><MyBuddy avatar={profile.avatar ?? null} brandColor={brandColor} compact from="/perfil" live={live3d} name={profile.name} /></div>
            <Registration profile={profile} />
            <MyData />
          </>
        : failure
          ? <Failed failure={failure} onRetry={() => setAttempt(value => value + 1)} />
          : <Waiting />}
    </div>
  </section>;
}

/** While the profile comes: the block is already there, in its shape, so nothing jumps when it arrives. */
function Waiting() {
  return <>
    <div className="grid content-center justify-items-start gap-5 max-md:justify-items-center max-md:text-center">
      <Eyebrow icon={UserRound}>Meu perfil</Eyebrow>
      <div className="flex items-center gap-5 max-sm:flex-col">
        <span aria-hidden="true" className={cn(pulse, 'size-28 shrink-0 rounded-full sm:size-32')} />
        <div className="grid gap-1.5">
          <h1 className={title}>Meu perfil</h1>
          <p className="m-0 font-bold text-(--rank-tint)" role="status">Carregando o seu perfil…</p>
        </div>
      </div>
    </div>
    <span aria-hidden="true" className={cn(pulse, 'h-[19rem] rounded-[2rem] sm:h-[21rem]')} />
    <span aria-hidden="true" className={cn(pulse, 'h-52 rounded-[2rem] md:col-span-2')} />
    <span aria-hidden="true" className={cn(pulse, 'h-32 rounded-[2rem] md:col-span-2')} />
  </>;
}

function Failed({ failure, onRetry }: { failure: string; onRetry: () => void }) {
  return <div className="col-span-full grid justify-items-start gap-5">
    <Eyebrow icon={UserRound}>Meu perfil</Eyebrow>
    <h1 className={title}>Meu perfil</h1>
    <div className="grid justify-items-start gap-4 rounded-[2rem] bg-white/8 p-5 ring-1 ring-white/14 ring-inset sm:p-6" role="alert">
      <p className="m-0 text-[0.9375rem] leading-relaxed text-white/85">Não foi possível abrir o seu perfil. {failure}</p>
      <button className={primary} onClick={onRetry} type="button"><RefreshCw aria-hidden="true" className="size-4" />Tentar de novo</button>
    </div>
  </div>;
}

/** Who the person is: the photo they chose and their name, with the way to change the photo. */
function Identity({ profile, onChanged }: { profile: MyProfile; onChanged: (picture: string | null) => void }) {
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
  return <div className="grid content-center justify-items-start gap-5 max-md:justify-items-center max-md:text-center">
    <Eyebrow icon={UserRound}>Meu perfil</Eyebrow>
    <div className="flex items-center gap-5 max-sm:flex-col">
      <Avatar className="size-28 shrink-0 text-3xl font-extrabold ring-4 ring-white/15 sm:size-32" key={profile.picture} name={profile.name} picture={profile.picture} />
      <div className="grid min-w-0 gap-1.5">
        <h1 className={title} data-no-translate>{profile.name}</h1>
        {profile.company && <p className="m-0 font-bold text-(--rank-tint) wrap-anywhere" data-no-translate>{profile.company}</p>}
        {place && <p className="m-0 text-sm text-white/70 wrap-anywhere" data-no-translate>{place}</p>}
      </div>
    </div>
    <input accept="image/*" aria-label="Escolher a foto de perfil" className="sr-only" ref={input} tabIndex={-1} type="file"
      onChange={event => {
        const file = event.target.files?.[0];
        event.target.value = '';
        if (file) void run(async () => (await saveProfilePicture(await profilePictureBase64(file))).picture, 'Foto atualizada.');
      }} />
    <div className="flex flex-wrap gap-2 max-md:justify-center">
      <button className={primary} disabled={busy} onClick={() => input.current?.click()} type="button">
        <Camera aria-hidden="true" className="size-4" />{busy ? 'Aguarde…' : profile.picture ? 'Trocar foto' : 'Escolher foto'}
      </button>
      {profile.picture && <button className={quiet} disabled={busy} onClick={() => void run(async () => { await removeProfilePicture(); return null; }, 'Foto removida.')} type="button">
        <Trash2 aria-hidden="true" className="size-4" />Remover
      </button>}
    </div>
    {note && <p className={cn('m-0 text-sm font-bold', note.failed ? 'text-red-200' : 'text-(--rank-tint)')} role={note.failed ? 'alert' : 'status'}>{note.text}</p>}
    <p className="m-0 max-w-[34rem] text-sm leading-relaxed text-white/65">
      A foto é opcional. Ela aparece ao lado do seu nome para os colegas da sua empresa, nos comentários dos vídeos, no chat e no ranking dos jogos.
    </p>
  </div>;
}

/** What the company filled in about the person. Only they can change it. */
function Registration({ profile }: { profile: MyProfile }) {
  const lines: [string, string | null][] = [
    ['Nome', profile.name], ['Login', profile.login], ['Matrícula', profile.registration], ['E-mail', profile.email],
    ['Telefone', profile.phone], ['Unidade', profile.unit], ['Setor', profile.sector], ['Coordena', profile.coordinates?.join(', ') || null],
  ];
  return <section aria-label="Cadastro" className={panel}>
    <h2 className={panelTitle}><IdCard aria-hidden="true" className="size-5 shrink-0 text-(--rank-tint)" />Cadastro</h2>
    {/* a line for each thing, in two columns where there is room; on a phone the name of the thing goes above it */}
    <dl className="m-0 grid md:grid-cols-2 md:gap-x-10">
      {lines.filter(([, value]) => value).map(([label, value]) => (
        <div className={cn('grid min-w-0 gap-0.5 border-t border-white/10 py-3 first:border-t-0 first:pt-0 sm:grid-cols-[6.5rem_minmax(0,1fr)] sm:items-baseline sm:gap-3 md:nth-2:border-t-0 md:nth-2:pt-0',
          label === 'Coordena' && 'md:col-span-2')} key={label}>
          <dt className="text-sm font-semibold text-white/60">{label}</dt>
          <dd className="m-0 text-[0.9375rem] leading-snug font-bold text-white wrap-anywhere" data-no-translate>{value}</dd>
        </div>
      ))}
    </dl>
    <p className="m-0 text-sm leading-relaxed text-white/65">Algo errado? Quem corrige é a administração ou o RH da sua empresa: peça em “Pedir ajuda”, no chat.</p>
  </section>;
}

/** Everything the platform keeps about the person, to take as a file. */
function MyData() {
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState<{ text: string; failed: boolean } | null>(null);
  const download = async () => {
    setBusy(true);
    setNote(null);
    try {
      saveFile(await getMyDataPdf(), 'meus-dados-sipat-online.pdf');
      setNote({ text: 'Arquivo baixado.', failed: false });
    } catch (error) { setNote({ text: say(error), failed: true }); } finally { setBusy(false); }
  };
  return <section aria-label="Meus dados" className={cn(panel, 'md:grid-cols-[minmax(0,1fr)_auto] md:items-center md:gap-x-8')}>
    <div className="grid gap-2">
      <h2 className={panelTitle}><FileDown aria-hidden="true" className="size-5 shrink-0 text-(--rank-tint)" />Meus dados</h2>
      <p className="m-0 max-w-[40rem] text-[0.9375rem] leading-relaxed text-white/75">
        Baixe um PDF com o que a plataforma guarda sobre você: cadastro, avatar, treinamentos, jogos, sorteios, comentários, mensagens do chat e pedidos de ajuda.
      </p>
    </div>
    <div className="grid justify-items-start gap-1 md:justify-items-end">
      <div className="flex flex-wrap items-center gap-x-5 gap-y-1">
        <button className={quiet} disabled={busy} onClick={() => void download()} type="button">
          <Download aria-hidden="true" className="size-4" />{busy ? 'Preparando…' : 'Baixar meus dados'}
        </button>
        <Link className="inline-flex min-h-11 items-center rounded-full text-sm font-bold text-white underline decoration-white/40 underline-offset-4 transition-colors hover:decoration-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)"
          to="/privacidade">Aviso de privacidade</Link>
      </div>
      {note && <p className={cn('m-0 text-sm font-bold', note.failed ? 'text-red-200' : 'text-(--rank-tint)')} role={note.failed ? 'alert' : 'status'}>{note.text}</p>}
    </div>
  </section>;
}
