import { Check, Copy, Download, KeyRound, Link2, Lock, LockOpen, MapPin, MoreHorizontal, Pencil, Printer, QrCode, ShieldAlert, ShieldCheck, Trash2, UserCheck } from 'lucide-react';
import { useEffect, useMemo, useState, type FormEvent } from 'react';
import {
  changeSignupKey, changeSignupLink, createSignupLink, getCompanyRegistry, removeSignupLink, trustSignupLink,
  type CompanyRegistry, type SignupDesk, type SignupLink, type SignupLinkChange,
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
import { useUnitScope } from '@/trainings/unitScope';
import { cascade } from '@/ui/motion';
import { AskedFieldset, Choice, floor } from './formPieces';
import { posterPage, printPage, qrSvg, saveQrPicture } from './poster';
import { SignupDoorCard } from './SignupDoorCard';
import { isWholeKey, KEY_MAX, KEY_MIN, signupAddress, writtenKey } from './signupKey';
import { dayOf, endOfDay, say, stateText, whole } from './signupText';

const changeOf = (link: SignupLink): SignupLinkChange => ({
  name: link.name, unitId: link.unitId, sectorId: link.sectorId, rosterOnly: link.rosterOnly, instant: link.instant, direct: link.direct, maxPeople: link.maxPeople, expiresAt: link.expiresAt, isOpen: link.isOpen,
  registration: link.registration, email: link.email, phone: link.phone, picture: link.picture,
});

/** The QR code of an address, as a picture of the page. */
function Code({ address, className, label }: { address: string; className?: string; label?: string }) {
  const svg = useMemo(() => qrSvg(address), [address]);
  return <span aria-hidden={label ? undefined : true} aria-label={label} className={cn('block aspect-square overflow-hidden bg-white [&_svg]:block [&_svg]:size-full', className)}
    dangerouslySetInnerHTML={{ __html: svg }} role={label ? 'img' : undefined} />;
}

const gateText = ({ rosterOnly, instant, direct }: Pick<SignupLink, 'rosterOnly' | 'instant' | 'direct'>) => direct ? 'Quem tiver o link se cadastra e entra na hora, sem esperar' : (instant
  ? rosterOnly ? 'Só quem está na lista do RH se cadastra, e entra na hora' : 'Quem está na lista do RH entra na hora; os outros esperam você liberar'
  : rosterOnly ? 'Só quem está na lista do RH pode pedir, e espera você liberar' : 'Todos esperam você liberar');

/**
 * The ways in of the company: the door of its login page, and its links, each with its key, how many places were taken,
 * until when, and where it puts who signs up. A coordinator has the links of their units, and no door.
 */
export function SignupLinksPanel({ desk, origin, company, logo, color, creating, onCreating, onChanged }: {
  desk: SignupDesk;
  /** The company's own address, where its links open. */
  origin: string; company: string; logo: string | null; color: string | null;
  creating: boolean; onCreating: (open: boolean) => void; onChanged: () => Promise<void>;
}) {
  // entering at once is of the company's administration; a coordinator's links always wait
  const { mine } = useUnitScope();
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
  const setDirect = (link: SignupLink, direct: boolean) => {
    if (direct === link.direct) return;
    if (direct && !window.confirm(`Deixar “${link.name}” como cadastro direto? Quem tiver o link escreve nome, login e senha e já entra, sem você liberar.`)) return;
    void run(() => changeSignupLink(link.id, { ...changeOf(link), direct, instant: direct ? false : link.instant, rosterOnly: direct ? false : link.rosterOnly, registration: direct ? 'required' : link.registration }),
      direct ? 'Cadastro direto: quem tiver o link entra na hora.' : 'Pedido de espera: quem se cadastrar espera você liberar.');
  };
  const copy = async (link: SignupLink) => {
    if (!link.key) return;
    try {
      await navigator.clipboard.writeText(signupAddress(origin, link.key));
      setCopied(link.id);
      window.setTimeout(() => setCopied(current => (current === link.id ? '' : current)), 1800);
    } catch { setSharing(link); }
  };

  return <div className="grid content-start gap-4">
    <p aria-live="polite" className={cn('m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success', !notice && 'sr-only')} role="status">{notice}</p>
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    {desk.door && <SignupDoorCard door={desk.door} onChanged={onChanged} origin={origin} />}

    {desk.links.length === 0
      ? <EmptyState action={<Button onClick={() => onCreating(true)}><Link2 aria-hidden="true" />Criar o primeiro link</Button>}
        description={desk.door ? 'Um link serve para muita gente. Crie um para a empresa toda, ou um para cada unidade ou turno: se um vazar, você encerra só ele.'
          : 'Um link serve para muita gente, e quem se cadastra por ele cai na sua unidade. Crie um por turno, se quiser: se um vazar, você encerra só ele.'} title="Nenhum link de cadastro ainda" />
      : <ul className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,24rem),1fr))] gap-3 p-0', cascade)}>
        {desk.links.map(link => {
          const unit = registry?.units.find(item => item.id === link.unitId)?.name;
          const sector = registry?.sectors.find(item => item.id === link.sectorId)?.name;
          const share = Math.min(100, Math.round((link.usedCount / link.maxPeople) * 100));
          return <li className="flex flex-col overflow-hidden rounded-xl bg-card shadow-card" key={link.id}>
            {/* the top is the link itself, as the person finds it: the green of their page, the code and the key */}
            <div className={cn('relative isolate flex items-start gap-3.5 p-3.5 text-white', link.state === 'open' ? 'bg-forest' : 'bg-[#4b5a54]')}>
              {floor}
              {link.key && <button aria-label={`Ver o QR Code de ${link.name}`} className={cn('m-0 block w-20 shrink-0 cursor-pointer overflow-hidden rounded-lg border-2 bg-white p-0 transition-transform duration-150 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal active:scale-[0.97]',
                link.state === 'open' ? 'border-signal' : 'border-white/40 opacity-60')} onClick={() => setSharing(link)} type="button">
                <Code address={signupAddress(origin, link.key)} />
              </button>}
              <div className="grid min-w-0 flex-1 gap-1.5">
                <strong className="text-base leading-snug font-semibold wrap-anywhere">{link.name}</strong>
                {link.key && <span className="font-mono text-[0.9375rem] leading-snug font-medium tracking-[0.04em] text-signal tabular-nums select-all">{link.key}</span>}
                <div className="flex flex-wrap items-center gap-1.5">
                  <Badge variant={link.state === 'open' ? 'success' : 'neutral'}>{stateText[link.state]}</Badge>
                  {link.direct && <Badge variant="warning"><LockOpen aria-hidden="true" />Entra direto</Badge>}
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

            <div className="flex flex-1 flex-col gap-3 p-4">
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

            {!mine && <div aria-label={`Como entra quem se cadastra por ${link.name}`} className="grid grid-cols-2 gap-1 rounded-lg bg-muted p-1" role="group">
              {([[true, 'Entra direto'], [false, 'Pedido de espera']] as const).map(([direct, label]) =>
                <button aria-pressed={link.direct === direct} className={cn('m-0 min-h-9 cursor-pointer rounded-md border-0 px-2 text-[0.8125rem] font-semibold transition-colors disabled:cursor-default',
                  link.direct === direct ? 'bg-card text-foreground shadow-card' : 'bg-transparent text-muted-foreground hover:text-foreground')}
                  disabled={busy} key={label} onClick={() => setDirect(link, direct)} type="button">{label}</button>)}
            </div>}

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
    {shared?.key && <ShareDialog address={signupAddress(origin, shared.key)} atLogin={desk.door?.isOpen ?? null} color={color} company={company} link={shared} logo={logo} onClose={() => setSharing(null)}
      onKey={async key => { await changeSignupKey(shared.id, key); setError(''); setNotice('Chave trocada. O link e o cartaz anteriores não abrem mais.'); await onChanged(); }} origin={origin} />}
  </div>;
}

/** The link to hand out: the address, the QR code to show on a screen or send, and the poster for the wall. */
function ShareDialog({ link, address, origin, company, logo, color, atLogin, onClose, onKey }: {
  link: SignupLink; address: string; origin: string; company: string; logo: string | null; color: string | null;
  /** The page of the address takes who has no key, and the key is typed one touch further; null for who does not know whether it does. */
  atLogin: boolean | null; onClose: () => void;
  /** Gives the link the key written, or a drawn one without it; fails with why it cannot be that one. */
  onKey: (key?: string) => Promise<void>;
}) {
  const [copied, setCopied] = useState(false);
  const [error, setError] = useState('');
  // the key being written; null while it is only shown
  const [draft, setDraft] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [keyError, setKeyError] = useState('');
  const [saved, setSaved] = useState(false);
  const saveKey = async (key?: string) => {
    const written = key?.replace(/-$/, '');
    if (written !== undefined && !isWholeKey(written)) { setKeyError(`Use de ${KEY_MIN} a ${KEY_MAX} letras e números.`); return; }
    setSaving(true); setKeyError('');
    try {
      await onKey(written);
      setDraft(null); setSaved(true); window.setTimeout(() => setSaved(false), 2400);
    } catch (failed) { setKeyError(say(failed)); } finally { setSaving(false); }
  };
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
        {draft === null ? <div className="grid gap-1.5">
          <div className="flex items-center justify-between gap-2">
            <span className="text-[0.8125rem] font-semibold">Chave de acesso</span>
            {saved ? <span className="inline-flex items-center gap-1 text-[0.8125rem] font-medium text-success" role="status"><Check aria-hidden="true" className="size-3.5" />Chave salva</span>
              : <Button className="-my-1 h-7 px-2" onClick={() => { setDraft(link.key ?? ''); setKeyError(''); }} size="sm" variant="ghost"><Pencil aria-hidden="true" />Editar</Button>}
          </div>
          <span className="rounded-md bg-muted px-3 py-2.5 text-center font-mono text-lg font-medium tracking-[0.06em] break-all select-all">{link.key}</span>
          <span className="text-xs text-muted-foreground">Quem não tem o link abre {short}/cadastro{atLogin ? ', toca em “Tenho uma chave”' : atLogin === null ? ' (e toca em “Tenho uma chave”, se aparecer)' : ''} e digita a chave.</span>
        </div>
          : <form className="grid gap-2 rounded-lg border border-border p-3" noValidate onSubmit={event => { event.preventDefault(); void saveKey(draft); }}>
            <label className="text-[0.8125rem] font-semibold" htmlFor="signup-key">Nova chave de acesso</label>
            <Input aria-describedby="signup-key-hint" aria-invalid={keyError ? true : undefined} autoCapitalize="characters" autoComplete="off" autoCorrect="off" autoFocus
              className="text-center font-mono text-lg tracking-[0.06em] uppercase" disabled={saving} id="signup-key" maxLength={40}
              onChange={event => { setDraft(writtenKey(event.target.value)); setKeyError(''); }} onKeyDown={event => { if (event.key === 'Escape') { event.stopPropagation(); setDraft(null); } }}
              placeholder="Ex.: SEGURANCA2026" spellCheck={false} value={draft} />
            {keyError ? <p className="m-0 text-xs font-medium text-destructive" role="alert">{keyError}</p>
              : <p className="m-0 text-xs text-muted-foreground" id="signup-key-hint">De {KEY_MIN} a {KEY_MAX} letras e números, fácil de falar e de digitar. Ao salvar, o link, o QR Code e o cartaz antigos param de funcionar.</p>}
            <div className="flex flex-wrap gap-2">
              <Button disabled={saving || draft.replace(/-/g, '') === (link.key ?? '').replace(/-/g, '')} size="sm" type="submit"><Check aria-hidden="true" />{saving ? 'Salvando…' : 'Salvar chave'}</Button>
              <Button disabled={saving} onClick={() => void saveKey()} size="sm" type="button" variant="outline"><KeyRound aria-hidden="true" />Gerar uma aleatória</Button>
              <Button disabled={saving} onClick={() => setDraft(null)} size="sm" type="button" variant="ghost">Cancelar</Button>
            </div>
          </form>}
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

function LinkDialog({ link, registry, room, onClose, onSaved }: {
  link: SignupLink | null; registry: CompanyRegistry | null;
  /** How many more people fit in what the company bought; null is no limit. */
  room: number | null; onClose: () => void; onSaved: (link: SignupLink) => Promise<void>;
}) {
  // a coordinator's link is always of a unit of theirs, and lets nobody in by itself
  const { mine, unitId: own } = useUnitScope();
  const [form, setForm] = useState<SignupLinkChange>(() => (link ? changeOf(link) : {
    name: '', unitId: mine ? own : null, sectorId: null, rosterOnly: false, instant: false, direct: false, maxPeople: Math.min(room ?? 100, 20_000), expiresAt: endOfDay(dayOf(new Date(Date.now() + 15 * 86_400_000))), isOpen: true,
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
          <NativeSelect id="link-unit" onChange={event => change({ unitId: event.target.value || null, sectorId: null })} required={mine} value={form.unitId ?? ''}>
            <option value="">{mine ? 'Escolha a unidade' : 'A pessoa escolhe'}</option>{units.map(unit => <option key={unit.id} value={unit.id}>{unit.name}</option>)}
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
      {mine && <p className="m-0 flex items-start gap-2 rounded-md bg-accent px-3 py-2.5 text-[0.8125rem] leading-snug text-accent-foreground">
        <UserCheck aria-hidden="true" className="mt-px size-4 shrink-0" />Todos os que se cadastrarem por este link esperam você ou o administrador liberar.
      </p>}
      {!mine && <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Quem pode pedir</legend>
        <Choice checked={!form.rosterOnly} name="link-gate" onChange={() => change({ rosterOnly: false })} text="Quem não está na lista do RH também pede, e você vê o aviso." title="Quem tiver o link" />
        <Choice checked={form.rosterOnly} name="link-gate" onChange={() => change({ rosterOnly: true, direct: false, registration: 'required' })} text="Quem não está na lista não consegue nem pedir." title="Só quem está na lista do RH" />
      </fieldset>}
      {!mine && <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Quem entra</legend>
        <Choice checked={!form.instant && !form.direct} name="link-entry" onChange={() => change({ instant: false, direct: false })} text="Ninguém entra sem uma pessoa da empresa olhar. É o mais seguro." title="Todos esperam você liberar" />
        <Choice checked={form.instant && !form.direct} name="link-entry" onChange={() => change({ instant: true, direct: false, registration: 'required' })} text="Nome e login iguais aos da lista entram sem esperar. Os outros esperam." title="Quem está na lista do RH entra na hora" />
        <Choice checked={form.direct} name="link-entry" onChange={() => change({ direct: true, instant: false, rosterOnly: false, registration: 'required' })} text="A pessoa escreve nome, login e senha e já entra. Ninguém confere: entregue o link só a quem é da empresa." title="Cadastro direto: todos entram na hora" />
      </fieldset>}

      <AskedFieldset onChange={change} prefix="link" registrationFixed={form.rosterOnly || form.instant || form.direct} values={form} />
      </div>
      </div>

      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit">{busy ? 'Salvando...' : link ? 'Salvar' : 'Criar link'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
