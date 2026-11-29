import { Camera, Download, Trash2 } from 'lucide-react';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { getMyData, getMyProfile, removeProfilePicture, saveProfilePicture, type MyProfile } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { saveFile } from '@/lib/saveFile';
import LoadingState from '@/LoadingState';
import { Avatar } from './Avatar';
import { profilePictureBase64 } from './profilePicture';

const say = (error: unknown): string => (error instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
  : error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');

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

  return <div className="page-content">
    {/* in the participant's area every button inherits the weight of the page (styles.css): here they keep their own */}
    <Page className="mx-auto w-full max-w-2xl [&_[data-slot=button]]:font-semibold!">
      <PageHeader description="Sua foto e os seus dados na plataforma." eyebrow="SUA CONTA" title="Meu perfil" />
      {failure && <EmptyState action={<Button onClick={() => setAttempt(value => value + 1)} size="lg" variant="outline">Tentar de novo</Button>} description={failure} title="Não foi possível abrir o seu perfil" />}
      {!profile && !failure && <LoadingState className="list-state">Carregando o seu perfil...</LoadingState>}
      {profile && <>
        <Picture onChanged={picture => setProfile({ ...profile, picture })} profile={profile} />
        <Registration profile={profile} />
        <MyData />
      </>}
    </Page>
  </div>;
}

function Card({ title, children }: { title: string; children: ReactNode }) {
  return <section aria-label={title} className="grid gap-4 rounded-xl bg-card p-5 shadow-card sm:p-6">
    <h2 className="m-0 text-lg font-semibold tracking-tight">{title}</h2>
    {children}
  </section>;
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
      <Avatar className="size-28 text-3xl" key={profile.picture} name={profile.name} picture={profile.picture} />
      <div className="grid min-w-0 flex-1 gap-3 max-sm:justify-items-center">
        <div className="grid gap-0.5">
          <strong className="text-lg leading-tight font-semibold wrap-anywhere">{profile.name}</strong>
          {profile.company && <span className="text-sm text-muted-foreground wrap-anywhere">{profile.company}</span>}
        </div>
        <input accept="image/*" aria-label="Escolher a foto de perfil" className="sr-only" ref={input} tabIndex={-1} type="file"
          onChange={event => {
            const file = event.target.files?.[0];
            event.target.value = '';
            if (file) void run(async () => (await saveProfilePicture(await profilePictureBase64(file))).picture, 'Foto atualizada.');
          }} />
        <div className="flex flex-wrap gap-2 max-sm:justify-center">
          <Button disabled={busy} onClick={() => input.current?.click()} size="lg"><Camera aria-hidden="true" />{busy ? 'Aguarde…' : profile.picture ? 'Trocar foto' : 'Escolher foto'}</Button>
          {profile.picture && <Button disabled={busy} onClick={() => void run(async () => { await removeProfilePicture(); return null; }, 'Foto removida.')} size="lg" variant="outline"><Trash2 aria-hidden="true" />Remover</Button>}
        </div>
      </div>
    </div>
    {note && <p className={note.failed ? 'm-0 text-sm font-medium text-destructive' : 'm-0 text-sm font-medium text-success'} role={note.failed ? 'alert' : 'status'}>{note.text}</p>}
    <p className="m-0 text-sm leading-relaxed text-muted-foreground">
      A foto é opcional. Ela aparece ao lado do seu nome para os colegas da sua empresa, nos comentários dos vídeos e no chat. Você pode trocar ou remover quando quiser.
    </p>
  </Card>;
}

function Registration({ profile }: { profile: MyProfile }) {
  const lines: [string, string | null][] = [
    ['Nome', profile.name], ['Login', profile.login], ['Matrícula', profile.registration], ['E-mail', profile.email],
    ['Telefone', profile.phone], ['Unidade', profile.unit], ['Setor', profile.sector],
  ];
  return <Card title="Cadastro">
    <dl className="m-0 grid divide-y divide-border">
      {lines.filter(([, value]) => value).map(([label, value]) => (
        <div className="grid grid-cols-[7rem_minmax(0,1fr)] gap-3 py-2.5 first:pt-0 last:pb-0" key={label}>
          <dt className="text-[0.9375rem] text-muted-foreground">{label}</dt>
          <dd className="m-0 text-[0.9375rem] font-semibold wrap-anywhere">{value}</dd>
        </div>
      ))}
    </dl>
    <p className="m-0 text-sm text-muted-foreground">Algo errado? Quem corrige é a administração ou o RH da sua empresa.</p>
  </Card>;
}

function MyData() {
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState('');
  const download = async () => {
    setBusy(true);
    setNote('');
    try {
      saveFile(new Blob([JSON.stringify(await getMyData(), null, 2)], { type: 'application/json' }), 'meus-dados-sipat-online.json');
      setNote('Arquivo baixado.');
    } catch (error) { setNote(say(error)); } finally { setBusy(false); }
  };
  return <Card title="Meus dados">
    <p className="m-0 text-sm leading-relaxed text-muted-foreground">
      Baixe um arquivo com o que a plataforma guarda sobre você: cadastro, treinamentos, comentários e mensagens do chat.
    </p>
    <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
      <Button disabled={busy} onClick={() => void download()} size="lg" variant="outline"><Download aria-hidden="true" />{busy ? 'Preparando…' : 'Baixar meus dados'}</Button>
      <Link className="text-sm font-semibold text-primary underline underline-offset-2" to="/privacidade">Aviso de privacidade</Link>
      {note && <span className="text-sm text-muted-foreground" role="status">{note}</span>}
    </div>
  </Card>;
}
