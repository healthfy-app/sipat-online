import { Camera, Download, Pencil, Trash2 } from 'lucide-react';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { getMyDataPdf, getMyProfile, removeProfilePicture, saveProfilePicture, type MyProfile } from '@/api';
import { Button } from '@/components/ui/button';
import { figureOf } from '@/learning/buddy/catalog';
import { box, boxText, boxTitle, itemMeta, itemTitle } from '@/learning/box';
import { saveFile } from '@/lib/saveFile';
import { cn } from '@/lib/utils';
import LoadingState from '@/LoadingState';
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
export default function ProfilePage() {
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
    <header className="grid gap-[0.15rem]">
      <h1 className="m-0 text-[clamp(1.375rem,2.2vw,1.875rem)] leading-[1.15] font-extrabold">Meu perfil</h1>
      <p className={cn('m-0', itemMeta)}>Sua foto e os seus dados na plataforma.</p>
    </header>
    {failure && <div className={cn('grid justify-items-start gap-3', box)} role="alert">
      <p className={cn('m-0', boxText)}>Não foi possível abrir o seu perfil. {failure}</p>
      <Button className={action} onClick={() => setAttempt(value => value + 1)} size="lg" variant="outline">Tentar de novo</Button>
    </div>}
    {!profile && !failure && <LoadingState className="list-state">Carregando o seu perfil...</LoadingState>}
    {profile && <>
      <div className="mx-auto grid w-full max-w-2xl gap-4">
        <AvatarCard avatar={profile.avatar ?? null} />
        <Picture onChanged={picture => setProfile({ ...profile, picture })} profile={profile} />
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

/** The character that stands for the person in the games ranking, and the way to the editor. */
function AvatarCard({ avatar }: { avatar: string | null }) {
  const figure = figureOf(avatar);
  return <Card title="Avatar">
    <div className="flex flex-wrap items-center gap-5 max-sm:flex-col max-sm:text-center">
      {figure
        ? <img alt="Seu avatar" className="h-32 w-auto shrink-0 object-contain" decoding="async" src={figure} />
        : <span aria-hidden="true" className="grid size-28 shrink-0 place-items-center rounded-full bg-muted text-muted-foreground"><Pencil className="size-8" /></span>}
      <div className="grid min-w-0 flex-1 gap-3 max-sm:justify-items-center">
        <p className={cn('m-0 text-muted-foreground', boxText)}>
          {figure ? 'É assim que você aparece no ranking dos jogos.' : 'Escolha o personagem que representa você no ranking dos jogos.'}
        </p>
        <Button asChild className={action} size="lg"><Link state={{ from: '/perfil' }} to="/learning/avatar"><Pencil aria-hidden="true" />Editar avatar</Link></Button>
      </div>
    </div>
  </Card>;
}

function Picture({ profile, onChanged }: { profile: MyProfile; onChanged: (picture: string | null) => void }) {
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
  return <Card title="Foto">
    <div className="flex flex-wrap items-center gap-5 max-sm:flex-col max-sm:text-center">
      <Avatar className="size-28 text-3xl font-extrabold" key={profile.picture} name={profile.name} picture={profile.picture} />
      <div className="grid min-w-0 flex-1 gap-3 max-sm:justify-items-center">
        <div className="grid gap-[0.15rem]">
          <strong className="text-lg leading-tight font-bold wrap-anywhere">{profile.name}</strong>
          {profile.company && <span className={cn('wrap-anywhere', itemMeta)}>{profile.company}</span>}
        </div>
        <input accept="image/*" aria-label="Escolher a foto de perfil" className="sr-only" ref={input} tabIndex={-1} type="file"
          onChange={event => {
            const file = event.target.files?.[0];
            event.target.value = '';
            if (file) void run(async () => (await saveProfilePicture(await profilePictureBase64(file))).picture, 'Foto atualizada.');
          }} />
        <div className="flex flex-wrap gap-2 max-sm:justify-center">
          <Button className={action} disabled={busy} onClick={() => input.current?.click()} size="lg"><Camera aria-hidden="true" />{busy ? 'Aguarde…' : profile.picture ? 'Trocar foto' : 'Escolher foto'}</Button>
          {profile.picture && <Button className={action} disabled={busy} onClick={() => void run(async () => { await removeProfilePicture(); return null; }, 'Foto removida.')} size="lg" variant="outline"><Trash2 aria-hidden="true" />Remover</Button>}
        </div>
      </div>
    </div>
    {note && <p className={cn('m-0', boxText, 'font-bold', note.failed ? 'text-destructive' : 'text-success')} role={note.failed ? 'alert' : 'status'}>{note.text}</p>}
    <p className={cn('m-0 text-muted-foreground', boxText)}>
      A foto é opcional. Ela aparece ao lado do seu nome para os colegas da sua empresa, nos comentários dos vídeos, no chat e no ranking dos jogos. Você pode trocar ou remover quando quiser.
    </p>
  </Card>;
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
