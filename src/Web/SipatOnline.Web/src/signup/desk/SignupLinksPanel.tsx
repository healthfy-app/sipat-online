import { Check, Copy, KeyRound, Link2, Lock, LockOpen, MapPin, MoreHorizontal, Pencil, QrCode, ShieldAlert, ShieldCheck, Trash2, UserCheck } from 'lucide-react';
import { useEffect, useState } from 'react';
import {
  changeSignupKey, changeSignupLink, removeSignupLink, trustSignupLink,
  type CompanyRegistry, type SignupDesk, type SignupLink,
} from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { EmptyState } from '@/components/ui/page';
import { DrillNumber, DrillText } from '@/drill/DrillNumber';
import { useBriefly } from '@/lib/useBriefly';
import { useSending } from '@/lib/useSending';
import { cn } from '@/lib/utils';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { cascade } from '@/ui/motion';
import { floor } from '@/signup/formPieces';
import Code from './LinkCode';
import LinkDialog from './LinkDialog';
import { changeOf, gateText } from './linkText';
import { OnlyThese } from './OnlyThese';
import ShareDialog from './ShareLinkDialog';
import { signupAddress } from '@/signup/signupKey';
import { say, stateText } from '@/signup/signupText';
import { companyRegistry } from '@/collaborators/companyPeople';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { whole } from '@/lib/format';
import { brasiliaDay } from '@/lib/format';

/**
 * The ways in of the company: the door of its login page, and its links, each with its key, how many places were taken,
 * until when, and where it puts who signs up. A coordinator has the links of their units, and no door.
 */
export function SignupLinksPanel({ desk, origin, company, logo, color, creating, onCreating, onChanged, onlyOpen, onAll, onWaiting, onPlaces }: {
  desk: SignupDesk;
  /** The company's own address, where its links open. */
  origin: string; company: string; logo: string | null; color: string | null;
  creating: boolean; onCreating: (open: boolean) => void; onChanged: () => Promise<void>;
  /** Only the open ones, and the way back to them all. */
  onlyOpen: boolean; onAll: () => void;
  /** Shows who is waiting by a link, and who took its places. */
  onWaiting: (link: SignupLink) => void; onPlaces?: (link: SignupLink) => void;
}) {
  // entering at once is of the company's administration; a coordinator's links always wait
  const { mine } = useUnitScope();
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [editing, setEditing] = useState<SignupLink | null>(null);
  const [sharing, setSharing] = useState<SignupLink | null>(null);
  const [copied, setCopied] = useBriefly('', 1800);
  const { busy, error, setError, send } = useSending(say);
  const [notice, setNotice] = useState('');
  useEffect(() => { companyRegistry().then(setRegistry, () => undefined); }, []);
  // what is open stays the link as it is now
  const shared = sharing && (desk.links.find(link => link.id === sharing.id) ?? sharing);

  const run = (work: () => Promise<unknown>, said: string) => {
    setNotice('');
    return send(async () => { await work(); setNotice(said); await onChanged(); });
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
    } catch { setSharing(link); }
  };

  return <div className="grid content-start gap-4">
    <DoneNote standing>{notice}</DoneNote>
    <ErrorNote>{error}</ErrorNote>
    {onlyOpen && <OnlyThese onAll={onAll}>Só os abertos</OnlyThese>}

    {desk.links.length === 0
      ? <EmptyState action={<Button data-write onClick={() => onCreating(true)}><Link2 aria-hidden="true" />Criar o primeiro link</Button>}
        description={desk.door ? 'Um link serve para muita gente. Crie um para a empresa toda, ou um para cada unidade ou turno: se um vazar, você encerra só ele.'
          : 'Um link serve para muita gente, e quem se cadastra por ele cai na sua unidade. Crie um por turno, se quiser: se um vazar, você encerra só ele.'} title="Nenhum link de cadastro ainda" />
      : <ul className={cn('m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(100%,24rem),1fr))] gap-3 p-0', cascade)}>
        {desk.links.filter(link => !onlyOpen || link.state === 'open').map(link => {
          const used = <strong className="tabular-nums">{whole(link.usedCount)}</strong>;
          const unit = registry?.units.find(item => item.id === link.unitId)?.name;
          const sector = registry?.sectors.find(item => item.id === link.sectorId)?.name;
          const share = Math.min(100, Math.round((link.usedCount / link.maxPeople) * 100));
          return <li className="flex flex-col overflow-hidden rounded-xl bg-card shadow-card" key={link.id}>
            {/* the top is the link itself, as the person finds it: the green of their page, the code and the key */}
            <div className={cn('relative isolate flex items-start gap-3.5 p-3.5 text-white', link.state === 'open' ? 'bg-forest' : 'bg-moss-547')}>
              {floor}
              {link.key && <button aria-label={`Ver o QR Code de ${link.name}`} className={cn('m-0 block w-20 shrink-0 cursor-pointer overflow-hidden rounded-lg border-2 bg-white p-0 transition-transform duration-150 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal active:scale-[0.97]',
                link.state === 'open' ? 'border-signal' : 'border-white/40 opacity-60')} onClick={() => setSharing(link)} type="button">
                <Code address={signupAddress(origin, link.key)} />
              </button>}
              <div className="grid min-w-0 flex-1 gap-1.5">
                <strong className="text-base leading-snug font-semibold wrap-anywhere" data-no-translate>{link.name}</strong>
                {link.key && <span className="font-mono text-[0.9375rem] leading-snug font-medium tracking-[0.04em] text-signal tabular-nums select-all">{link.key}</span>}
                <div className="flex flex-wrap items-center gap-1.5">
                  <Badge variant={link.state === 'open' ? 'success' : 'neutral'}>{stateText[link.state]}</Badge>
                  {link.direct && <Badge variant="warning"><LockOpen aria-hidden="true" />Entra direto</Badge>}
                  {link.rosterOnly && <Badge><ShieldCheck aria-hidden="true" />Só a lista do RH</Badge>}
                  {link.waiting > 0 && <Badge variant="warning"><DrillText className="text-inherit" onOpen={() => onWaiting(link)}>{`${whole(link.waiting)} esperando`}</DrillText></Badge>}
                </div>
              </div>
              <DropdownMenu modal={false}>
                <DropdownMenuTrigger asChild><Button aria-label={`Opções do link ${link.name}`} className="-mt-1 -mr-1 rounded-full text-white/80 hover:bg-white/10 hover:text-white" disabled={busy} size="icon-sm" variant="ghost"><MoreHorizontal aria-hidden="true" /></Button></DropdownMenuTrigger>
                <DropdownMenuContent>
                  <DropdownMenuItem data-write onSelect={() => setEditing(link)}><Pencil aria-hidden="true" />Editar</DropdownMenuItem>
                  <DropdownMenuItem data-write onSelect={() => changeKey(link)}><KeyRound aria-hidden="true" />Trocar a chave</DropdownMenuItem>
                  <DropdownMenuItem data-write onSelect={() => void run(() => changeSignupLink(link.id, { ...changeOf(link), isOpen: !link.isOpen }), link.isOpen ? 'Link encerrado. Ninguém mais se cadastra por ele.' : 'Link aberto de novo.')}>
                    {link.isOpen ? <><Lock aria-hidden="true" />Encerrar</> : <><LockOpen aria-hidden="true" />Abrir de novo</>}
                  </DropdownMenuItem>
                  <DropdownMenuSeparator />
                  <DropdownMenuItem data-write onSelect={() => {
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
                <Button data-write disabled={busy} onClick={() => changeKey(link)} size="sm" variant="outline"><KeyRound aria-hidden="true" />Trocar a chave</Button>
                <Button data-write disabled={busy} onClick={() => {
                  if (window.confirm('Conferiu quem se cadastrou por este link e são pessoas da empresa? Quem estiver na lista do RH volta a entrar na hora.')) void run(() => trustSignupLink(link.id), 'O link voltou ao normal.');
                }} size="sm" variant="ghost">São pessoas da empresa</Button>
              </div>
            </div>}
            {!link.key && <span className="rounded-md bg-warning-soft px-3 py-2 text-sm text-warning">A chave não pode mais ser mostrada. Troque a chave para ter um link novo.</span>}
            <div className="grid gap-1.5">
              <div className="flex items-baseline justify-between gap-3 text-sm">
                <span>{onPlaces ? <DrillNumber onOpen={() => onPlaces(link)} value={link.usedCount}>{used}</DrillNumber> : used} de {whole(link.maxPeople)} vagas</span>
                <span className="text-muted-foreground">até {brasiliaDay(link.expiresAt)}</span>
              </div>
              <span aria-hidden="true" className="block h-1.5 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-primary" style={{ width: `${share}%` }} /></span>
            </div>

            {!mine && <div aria-label={`Como entra quem se cadastra por ${link.name}`} className="grid grid-cols-2 gap-1 rounded-lg bg-muted p-1" role="group">
              {([[true, 'Entra direto'], [false, 'Pedido de espera']] as const).map(([direct, label]) =>
                <button data-write aria-pressed={link.direct === direct} className={cn('m-0 min-h-9 cursor-pointer rounded-md border-0 px-2 text-[0.8125rem] font-semibold transition-colors disabled:cursor-default',
                  link.direct === direct ? 'bg-card text-foreground shadow-card' : 'bg-transparent text-muted-foreground hover:text-foreground')}
                  disabled={busy} key={label} onClick={() => setDirect(link, direct)} type="button">{label}</button>)}
            </div>}

            <p className="m-0 grid gap-1 text-[0.8125rem] leading-snug text-muted-foreground">
              {unit && <span className="flex items-start gap-1.5"><MapPin aria-hidden="true" className="mt-px size-4 shrink-0" /><span>Entra em <span data-no-translate>{[sector, unit].filter(Boolean).join(', ')}</span></span></span>}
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
