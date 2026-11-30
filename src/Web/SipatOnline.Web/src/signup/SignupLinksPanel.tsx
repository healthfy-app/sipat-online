import { Check, Copy, Download, KeyRound, Link2, Lock, LockOpen, MapPin, MoreHorizontal, Pencil, Printer, QrCode, ShieldAlert, ShieldCheck, Trash2, UserCheck } from 'lucide-react';
import { useEffect, useMemo, useState, type FormEvent } from 'react';
import {
  changeSignupKey, changeSignupLink, createSignupLink, getCompanyRegistry, removeSignupLink, trustSignupLink,
  type CompanyRegistry, type SignupDesk, type SignupFieldRule, type SignupLink, type SignupLinkChange,
} from '@/api';
import { sectorsOfUnit } from '@/collaborators/unitSectors';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { EmptyState } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';
import { posterPage, printPage, qrSvg, saveQrPicture } from './poster';
import { signupAddress } from './signupKey';
import { dayOf, endOfDay, fieldText, say, stateText, whole } from './signupText';
import { plate } from './textures';

const changeOf = (link: SignupLink): SignupLinkChange => ({
  name: link.name, unitId: link.unitId, sectorId: link.sectorId, rosterOnly: link.rosterOnly, instant: link.instant, maxPeople: link.maxPeople, expiresAt: link.expiresAt, isOpen: link.isOpen,
  registration: link.registration, email: link.email, phone: link.phone, picture: link.picture,
});

/** The floor of the signup's page, under whatever of it shows here. */
const floor = <span aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(80%_120%_at_12%_-10%,rgb(127_224_166/20%),transparent_70%)]">
  <span className="absolute inset-0 opacity-[0.08]" style={plate} />
</span>;

/** The QR code of an address, as a picture of the page. */
function Code({ address, className, label }: { address: string; className?: string; label?: string }) {
  const svg = useMemo(() => qrSvg(address), [address]);
  return <span aria-hidden={label ? undefined : true} aria-label={label} className={cn('block aspect-square overflow-hidden bg-white [&_svg]:block [&_svg]:size-full', className)}
    dangerouslySetInnerHTML={{ __html: svg }} role={label ? 'img' : undefined} />;
}

const gateText = ({ rosterOnly, instant }: Pick<SignupLink, 'rosterOnly' | 'instant'>) => (instant
  ? rosterOnly ? 'Só quem está na lista do RH se cadastra, e entra na hora' : 'Quem está na lista do RH entra na hora; os outros esperam você liberar'
  : rosterOnly ? 'Só quem está na lista do RH pode pedir, e espera você liberar' : 'Todos esperam você liberar');

/** The links of the company: each with its key, how many places were taken, until when, and where it puts who signs up. */
export function SignupLinksPanel({ desk, origin, company, logo, color, creating, onCreating, onChanged }: {
  desk: SignupDesk;
  /** The company's own address, where its links open. */
  origin: string; company: string; logo: string | null; color: string | null;
  creating: boolean; onCreating: (open: boolean) => void; onChanged: () => Promise<void>;
}) {
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [editing, setEditing] = useState<SignupLink | null>(null);
  const [sharing, setSharing] = useState<SignupLink | null>(null);
  const [copied, setCopied] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  useEffect(() => { getCompanyRegistry().then(setRegistry, () => undefined); }, []);
  // what is open stays the link as it is now
  const shared = sharing && (desk.links.find(link => link.id === sharing.id) ?? sharing);

  const run = async (work: () => Promise<unknown>, said: string) => {
    setBusy(true); setError(''); setNotice('');
    try { await work(); setNotice(said); await onChanged(); } catch (failed) { setError(say(failed)); } finally { setBusy(false); }
  };
  const changeKey = (link: SignupLink) => {
    if (window.confirm(`Trocar a chave de “${link.name}”? O link e o cartaz atuais param de funcionar na hora. Quem já se cadastrou continua.`)) void run(() => changeSignupKey(link.id), 'Chave trocada. O link anterior não abre mais.');
  };
  const copy = async (link: SignupLink) => {
    if (!link.key) return;
    try {
      await navigator.clipboard.writeText(signupAddress(origin, link.key));
      setCopied(link.id);
      window.setTimeout(() => setCopied(current => (current === link.id ? '' : current)), 1800);
    } catch { setSharing(link); }
  };

  return <div className="grid gap-4">
    <p aria-live="polite" className={cn('m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success', !notice && 'sr-only')} role="status">{notice}</p>
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}

    {desk.links.length === 0
      ? <EmptyState action={<Button onClick={() => onCreating(true)}><Link2 aria-hidden="true" />Criar o primeiro link</Button>}
        description="Um link serve para muita gente. Crie um para a empresa toda, ou um para cada unidade ou turno: se um vazar, você encerra só ele." title="Nenhum link de cadastro ainda" />
      : <ul className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,24rem),1fr))] gap-3 p-0', cascade)}>
        {desk.links.map(link => {
          const unit = registry?.units.find(item => item.id === link.unitId)?.name;
          const sector = registry?.sectors.find(item => item.id === link.sectorId)?.name;
          const share = Math.min(100, Math.round((link.usedCount / link.maxPeople) * 100));
          return <li className="flex flex-col overflow-hidden rounded-xl bg-card shadow-card" key={link.id}>
            {/* the top is the link itself, as the person finds it: the green of their page, the code and the key */}
            <div className={cn('relative isolate flex items-start gap-4 p-4 text-white', link.state === 'open' ? 'bg-forest' : 'bg-[#4b5a54]')}>
              {floor}
              {link.key && <button aria-label={`Ver o QR Code de ${link.name}`} className={cn('m-0 block w-22 shrink-0 cursor-pointer overflow-hidden rounded-lg border-2 bg-white p-0 transition-transform duration-150 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal active:scale-[0.97]',
                link.state === 'open' ? 'border-signal' : 'border-white/40 opacity-60')} onClick={() => setSharing(link)} type="button">
                <Code address={signupAddress(origin, link.key)} />
              </button>}
              <div className="grid min-w-0 flex-1 gap-1.5">
                <strong className="text-base leading-snug font-semibold wrap-anywhere">{link.name}</strong>
                {link.key && <span className="font-mono text-[0.9375rem] leading-snug font-medium tracking-[0.04em] text-signal tabular-nums select-all">{link.key}</span>}
                <div className="flex flex-wrap items-center gap-1.5">
                  <Badge variant={link.state === 'open' ? 'success' : 'neutral'}>{stateText[link.state]}</Badge>
                  {link.rosterOnly && <Badge><ShieldCheck aria-hidden="true" />Só a lista do RH</Badge>}
                  {link.waiting > 0 && <Badge variant="warning">{whole(link.waiting)} esperando</Badge>}
                </div>
              </div>
              <DropdownMenu modal={false}>
                <DropdownMenuTrigger asChild><Button aria-label={`Opções do link ${link.name}`} className="-mt-1 -mr-1 rounded-full text-white/80 hover:bg-white/10 hover:text-white" disabled={busy} size="icon-sm" variant="ghost"><MoreHorizontal aria-hidden="true" /></Button></DropdownMenuTrigger>
                <DropdownMenuContent>
                  <DropdownMenuItem onSelect={() => setEditing(link)}><Pencil aria-hidden="true" />Editar</DropdownMenuItem>
                  <DropdownMenuItem onSelect={() => changeKey(link)}><KeyRound aria-hidden="true" />Trocar a chave</DropdownMenuItem>
                  <DropdownMenuItem onSelect={() => void run(() => changeSignupLink(link.id, { ...changeOf(link), isOpen: !link.isOpen }), link.isOpen ? 'Link encerrado. Ninguém mais se cadastra por ele.' : 'Link aberto de novo.')}>
                    {link.isOpen ? <><Lock aria-hidden="true" />Encerrar</> : <><LockOpen aria-hidden="true" />Abrir de novo</>}
                  </DropdownMenuItem>
                  <DropdownMenuSeparator />
                  <DropdownMenuItem onSelect={() => {
                    if (window.confirm(`Excluir o link “${link.name}”? Quem já se cadastrou por ele continua, e quem está esperando também.`)) void run(() => removeSignupLink(link.id), 'Link excluído.');
                  }} variant="destructive"><Trash2 aria-hidden="true" />Excluir</DropdownMenuItem>
                </DropdownMenuContent>
              </DropdownMenu>
            </div>

            <div className="flex flex-1 flex-col gap-4 p-5">
            {link.guarded && <div className="grid gap-2.5 rounded-md bg-warning-soft px-3 py-3 text-warning" role="alert">
              <p className="m-0 flex items-start gap-2 text-sm leading-snug font-medium"><ShieldAlert aria-hidden="true" className="mt-px size-4.5 shrink-0" />
                <span>Ninguém entra direto por este link agora. {whole(link.misses)} tentativas deram nome ou matrícula que não batem com a lista do RH: pode ser alguém adivinhando. Todos esperam você liberar.</span></p>
              <div className="flex flex-wrap gap-2">
                <Button disabled={busy} onClick={() => changeKey(link)} size="sm" variant="outline"><KeyRound aria-hidden="true" />Trocar a chave</Button>
                <Button disabled={busy} onClick={() => {
                  if (window.confirm('Conferiu quem se cadastrou por este link e são pessoas da empresa? Quem estiver na lista do RH volta a entrar na hora.')) void run(() => trustSignupLink(link.id), 'O link voltou ao normal.');
                }} size="sm" variant="ghost">São pessoas da empresa</Button>
              </div>
            </div>}
            {!link.key && <span className="rounded-md bg-warning-soft px-3 py-2 text-sm text-warning">A chave não pode mais ser mostrada. Troque a chave para ter um link novo.</span>}
            <div className="grid gap-1.5">
              <div className="flex items-baseline justify-between gap-3 text-sm">
                <span><strong className="tabular-nums">{whole(link.usedCount)}</strong> de {whole(link.maxPeople)} vagas</span>
                <span className="text-muted-foreground">até {new Date(link.expiresAt).toLocaleDateString('pt-BR')}</span>
              </div>
              <span aria-hidden="true" className="block h-1.5 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${share}%` }} /></span>
            </div>

            <p className="m-0 grid gap-1 text-[0.8125rem] leading-snug text-muted-foreground">
              {unit && <span className="flex items-start gap-1.5"><MapPin aria-hidden="true" className="mt-px size-4 shrink-0" />Entra em {[sector, unit].filter(Boolean).join(', ')}</span>}
              <span className="flex items-start gap-1.5"><UserCheck aria-hidden="true" className="mt-px size-4 shrink-0" />
                {gateText(link)}</span>
            </p>

            <div className="mt-auto grid grid-cols-2 gap-2">
              <Button disabled={!link.key} onClick={() => void copy(link)}>{copied === link.id ? <><Check aria-hidden="true" />Copiado</> : <><Copy aria-hidden="true" />Copiar link</>}</Button>
              <Button disabled={!link.key} onClick={() => setSharing(link)} variant="outline"><QrCode aria-hidden="true" />QR e cartaz</Button>
            </div>
            </div>
          </li>;
        })}
      </ul>}

    {(creating || editing) && <LinkDialog link={editing} onClose={() => { setEditing(null); onCreating(false); }} registry={registry} room={desk.maxPeople === null ? null : Math.max(1, desk.maxPeople - desk.people)}
      onSaved={async saved => {
        const fresh = !editing;
        setEditing(null); onCreating(false);
        setError(''); setNotice(fresh ? '' : 'Link atualizado.');
        await onChanged();
        if (fresh) setSharing(saved);
      }} />}
    {shared?.key && <ShareDialog address={signupAddress(origin, shared.key)} color={color} company={company} link={shared} logo={logo} onClose={() => setSharing(null)} origin={origin} />}
  </div>;
}

/** The link to hand out: the address, the QR code to show on a screen or send, and the poster for the wall. */
function ShareDialog({ link, address, origin, company, logo, color, onClose }: { link: SignupLink; address: string; origin: string; company: string; logo: string | null; color: string | null; onClose: () => void }) {
  const [copied, setCopied] = useState(false);
  const [error, setError] = useState('');
  const short = origin.replace(/^https?:\/\//, '');
  const attempt = (work: () => Promise<void>) => { setError(''); work().catch((failed: unknown) => setError(say(failed))); };
  return <Dialog description="Mande o link, mostre o QR Code ou imprima o cartaz. Ter o link não dá entrada: ele só deixa pedir o cadastro." onClose={onClose} size="lg" title={link.name}>
    <div className="grid gap-5 sm:grid-cols-[15rem_minmax(0,1fr)]">
      <div className="relative isolate mx-auto grid w-full max-w-72 place-items-center self-start overflow-hidden rounded-2xl bg-forest p-5 text-white sm:max-w-none">
        {floor}
        <Code address={address} className="w-full rounded-xl border-4 border-signal" label="QR Code do link" />
        <span className="mt-3 text-center text-sm leading-snug font-medium">Aponte a câmera do celular</span>
      </div>
      <div className="grid content-start gap-4">
        <Field htmlFor="signup-address" label="Link">
          <div className="flex gap-2">
            <Input id="signup-address" onFocus={event => event.target.select()} readOnly value={address} />
            <Button data-autofocus onClick={() => attempt(async () => { await navigator.clipboard.writeText(address); setCopied(true); window.setTimeout(() => setCopied(false), 1800); })}>
              {copied ? <><Check aria-hidden="true" />Copiado</> : <><Copy aria-hidden="true" />Copiar</>}
            </Button>
          </div>
        </Field>
        <div className="grid gap-1.5">
          <span className="text-[0.8125rem] font-semibold">Chave de acesso</span>
          <span className="rounded-md bg-muted px-3 py-2.5 text-center font-mono text-lg font-medium tracking-[0.06em] select-all">{link.key}</span>
          <span className="text-xs text-muted-foreground">Quem não tem o link abre {short}/cadastro e digita a chave.</span>
        </div>
        {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
        <div className="flex flex-wrap gap-2">
          <Button onClick={() => attempt(() => printPage(posterPage({
            company, color, logo: logo ? new URL(logo, window.location.href).href : null, name: link.name, address, shownAddress: `${short}/cadastro`, shownKey: link.key ?? '', picture: link.picture !== 'none',
          })))} variant="outline"><Printer aria-hidden="true" />Imprimir cartaz</Button>
          <Button onClick={() => attempt(() => saveQrPicture(address, `cadastro-${link.name.normalize('NFD').replace(/[^\w]+/g, '-').toLowerCase()}.png`))} variant="outline"><Download aria-hidden="true" />Baixar QR Code</Button>
        </div>
      </div>
    </div>
    <DialogActions className="mt-5"><Button onClick={onClose} variant="outline">Fechar</Button></DialogActions>
  </Dialog>;
}

const asked: [keyof Pick<SignupLinkChange, 'registration' | 'picture' | 'email' | 'phone'>, string][] = [['registration', 'Login (matrícula)'], ['picture', 'Foto'], ['email', 'E-mail'], ['phone', 'Celular']];

function Choice({ title, text, name, checked, onChange }: { title: string; text: string; name: string; checked: boolean; onChange: () => void }) {
  return <label className={cn('flex cursor-pointer items-start gap-3 rounded-lg border px-3 py-2.5 transition-colors has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-ring', checked ? 'border-primary bg-accent' : 'border-border hover:border-primary/40')}>
    <input checked={checked} className="mt-0.5 size-4 shrink-0 accent-[var(--brand-primary)]" name={name} onChange={onChange} type="radio" />
    <span className="grid gap-0.5"><strong className="text-sm font-semibold">{title}</strong><small className="text-[0.8125rem] leading-snug text-muted-foreground">{text}</small></span>
  </label>;
}

function LinkDialog({ link, registry, room, onClose, onSaved }: {
  link: SignupLink | null; registry: CompanyRegistry | null;
  /** How many more people fit in what the company bought; null is no limit. */
  room: number | null; onClose: () => void; onSaved: (link: SignupLink) => Promise<void>;
}) {
  const [form, setForm] = useState<SignupLinkChange>(() => (link ? changeOf(link) : {
    name: '', unitId: null, sectorId: null, rosterOnly: false, instant: false, maxPeople: Math.min(room ?? 100, 20_000), expiresAt: endOfDay(dayOf(new Date(Date.now() + 15 * 86_400_000))), isOpen: true,
    registration: 'required', email: 'none', phone: 'none', picture: 'optional',
  }));
  const [day, setDay] = useState(() => dayOf(new Date(link ? link.expiresAt : form.expiresAt)));
  const [places, setPlaces] = useState(String(form.maxPeople));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const change = (part: Partial<SignupLinkChange>) => setForm(current => ({ ...current, ...part }));
  const units = registry?.units.filter(unit => unit.isActive || unit.id === form.unitId) ?? [];
  const sectors = sectorsOfUnit(registry, form.unitId, form.sectorId);

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    const data = { ...form, name: form.name.trim(), maxPeople: Number(places), expiresAt: link && day === dayOf(new Date(link.expiresAt)) ? link.expiresAt : endOfDay(day) };
    try { await onSaved(link ? await changeSignupLink(link.id, data) : await createSignupLink(data)); } catch (failed) { setError(say(failed)); setBusy(false); }
  }

  return <Dialog busy={busy} description="Um link serve para muita gente, até o prazo ou as vagas acabarem." onClose={onClose} size="lg" title={link ? 'Editar link' : 'Novo link de cadastro'}>
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <div className="grid items-start gap-x-6 gap-y-4 sm:grid-cols-2">
      <div className="grid gap-4">
      <Field hint="Só a empresa vê, e sai no cartaz." htmlFor="link-name" label="Nome do link">
        <Input data-autofocus id="link-name" maxLength={80} onChange={event => change({ name: event.target.value })} placeholder="Ex.: Fábrica, turno da manhã" required value={form.name} />
      </Field>
      <div className="grid grid-cols-2 gap-4">
        <Field hint={room === null ? 'Quantas pessoas podem usar.' : `Restam ${whole(room)} acessos contratados.`} htmlFor="link-places" label="Vagas">
          <Input id="link-places" inputMode="numeric" max={20000} min={1} onChange={event => setPlaces(event.target.value)} required step={1} type="number" value={places} />
        </Field>
        <Field hint="Depois, o link fecha." htmlFor="link-day" label="Vale até">
          <Input id="link-day" max={dayOf(new Date(Date.now() + 364 * 86_400_000))} min={link ? undefined : dayOf(new Date())} onChange={event => setDay(event.target.value)} required type="date" value={day} />
        </Field>
      </div>
      {units.length > 0 && <div className="grid grid-cols-2 gap-4">
        <Field hint="Fixa para todos deste link." htmlFor="link-unit" label="Unidade">
          <NativeSelect id="link-unit" onChange={event => change({ unitId: event.target.value || null, sectorId: null })} value={form.unitId ?? ''}>
            <option value="">A pessoa escolhe</option>{units.map(unit => <option key={unit.id} value={unit.id}>{unit.name}</option>)}
          </NativeSelect>
        </Field>
        <Field htmlFor="link-sector" label="Setor">
          <NativeSelect disabled={sectors.length === 0} id="link-sector" onChange={event => change({ sectorId: event.target.value || null })} value={form.sectorId ?? ''}>
            <option value="">A pessoa escolhe</option>{sectors.map(sector => <option key={sector.id} value={sector.id}>{sector.name}</option>)}
          </NativeSelect>
        </Field>
      </div>}
      </div>

      <div className="grid gap-4">
      <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Quem pode pedir</legend>
        <Choice checked={!form.rosterOnly} name="link-gate" onChange={() => change({ rosterOnly: false })} text="Quem não está na lista do RH também pede, e você vê o aviso." title="Quem tiver o link" />
        <Choice checked={form.rosterOnly} name="link-gate" onChange={() => change({ rosterOnly: true, registration: 'required' })} text="Quem não está na lista não consegue nem pedir." title="Só quem está na lista do RH" />
      </fieldset>
      <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Quem entra</legend>
        <Choice checked={!form.instant} name="link-entry" onChange={() => change({ instant: false })} text="Ninguém entra sem uma pessoa da empresa olhar. É o mais seguro." title="Todos esperam você liberar" />
        <Choice checked={form.instant} name="link-entry" onChange={() => change({ instant: true, registration: 'required' })} text="Nome e login iguais aos da lista entram sem esperar. Os outros esperam." title="Quem está na lista do RH entra na hora" />
      </fieldset>

      <fieldset className="m-0 grid min-w-0 gap-3 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">O que pedir, além do nome e da senha</legend>
        <div className="grid grid-cols-2 gap-3">
          {asked.map(([name, title]) => <Field htmlFor={`link-${name}`} key={name} label={title}>
            <NativeSelect disabled={name === 'registration' && (form.rosterOnly || form.instant)} id={`link-${name}`} onChange={event => change({ [name]: event.target.value as SignupFieldRule })} value={form[name]}>
              {(Object.keys(fieldText) as SignupFieldRule[]).map(rule => <option key={rule} value={rule}>{fieldText[rule]}</option>)}
            </NativeSelect>
          </Field>)}
        </div>
        {form.registration !== 'required' && <p className="m-0 text-xs leading-relaxed text-muted-foreground">Sem matrícula, o login é feito do nome (maria.souza) e a lista do RH não reconhece a pessoa: ela espera você liberar.</p>}
      </fieldset>
      </div>
      </div>

      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit">{busy ? 'Salvando...' : link ? 'Salvar' : 'Criar link'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
