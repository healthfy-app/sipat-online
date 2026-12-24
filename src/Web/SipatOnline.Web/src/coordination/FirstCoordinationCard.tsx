import { ListChecks, Users, Video, X } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { inWords } from './DelegateDialog';

const key = (personId: string) => `sipat:coordena:${personId}`;
const seen = (personId: string) => { try { return localStorage.getItem(key(personId)); } catch { return null; } };
const see = (personId: string, units: string) => { try { localStorage.setItem(key(personId), units); } catch { /* no storage: it shows again next time */ } };

/**
 * The first time someone opens the overview as a coordinator (or coordinates another unit): what changed, and the three
 * things there are to do. It is gone once closed, or once one of them was chosen.
 */
export default function FirstCoordinationCard({ personId }: { personId: string }) {
  const { mine, active, units } = useUnitScope();
  const [closed, setClosed] = useState(false);
  const of = units.map(unit => unit.id).sort().join(',');
  if (!mine || !active || units.length === 0 || closed || seen(personId) === of) return null;
  const close = () => { see(personId, of); setClosed(true); };
  const ways = [
    { to: '/admin/learning?status=not-started', icon: ListChecks, title: 'Ver quem falta', text: 'Quem ainda não começou.' },
    { to: '/admin/learning', icon: Users, title: 'Cuidar das pessoas', text: 'Cadastrar, trocar senha, liberar.' },
    { to: '/admin/treinamentos', icon: Video, title: 'Montar um treinamento', text: units.length === 1 ? 'Só para a sua unidade.' : 'Só para as suas unidades.' },
  ];
  return <section aria-label="Sua coordenação" className="relative grid gap-4 rounded-xl border border-primary/25 bg-accent p-5">
    <button aria-label="Fechar" className="absolute top-3 right-3 m-0 grid size-9 min-h-0 cursor-pointer place-items-center rounded-md border-0 bg-transparent p-0 text-muted-foreground hover:bg-card hover:text-foreground" onClick={close} type="button"><X aria-hidden="true" className="size-4" /></button>
    <div className="grid gap-1 pr-8">
      <h2 className="m-0 text-lg font-semibold tracking-tight">Agora você coordena <span data-no-translate>{inWords(units.map(unit => unit.name))}</span></h2>
      <p className="m-0 text-sm text-muted-foreground">Você acompanha e cuida de {units.length === 1 ? 'quem é desta unidade' : 'quem é destas unidades'}, e continua fazendo os seus treinamentos.</p>
    </div>
    <div className="grid grid-cols-3 gap-3 max-md:grid-cols-1">
      {ways.map(({ to, icon: Icon, title, text }) => <Link className="flex min-h-16 items-center gap-3 rounded-lg bg-card p-3 text-foreground no-underline shadow-card transition-shadow hover:shadow-overlay" key={to} onClick={close} to={to}>
        <Icon aria-hidden="true" className="size-5 shrink-0 text-primary" />
        <span className="grid leading-snug"><strong className="text-sm">{title}</strong><span className="text-xs text-muted-foreground">{text}</span></span>
      </Link>)}
    </div>
  </section>;
}
