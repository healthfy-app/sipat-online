import { BadgeCheck, Check, MousePointerClick } from 'lucide-react';
import { useState, type CSSProperties, type ReactNode } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal, useCycle, useOnScreen } from '../lib/motion';
import blueLogo from './characters/logo-azul.svg';
import orangeLogo from './characters/logo-laranja.svg';
import logoOnUniform from './characters/logo-no-uniforme.webp';
import greenLogo from './characters/logo-verde.svg';
import wineLogo from './characters/logo-vinho.svg';
import makeScreen from './characters/celular-monte.webp';
import pickScreen from './characters/celular-prontos.webp';
import blueTeam from './characters/turma-azul.webp';
import blueTeamPhone from './characters/turma-azul-celular.webp';
import orangeTeam from './characters/turma-laranja.webp';
import orangeTeamPhone from './characters/turma-laranja-celular.webp';
import greenTeam from './characters/turma-verde.webp';
import greenTeamPhone from './characters/turma-verde-celular.webp';
import wineTeam from './characters/turma-vinho.webp';
import wineTeamPhone from './characters/turma-vinho-celular.webp';
import { companyColors } from './companyColors';
import { FromPlan, Heading } from './parts';

/**
 * The same people in the clothes of four companies. The first is Boa Safra, the example of the whole page; the others
 * have a logo made up for the picture and no name. Each picture is the character the platform draws (learning/buddy in
 * src/Web), with that company's colours and logo.
 */
const companies = [
  { label: 'Verde', logo: greenLogo, team: greenTeam, phone: greenTeamPhone, colors: companyColors.green },
  { label: 'Azul', logo: blueLogo, team: blueTeam, phone: blueTeamPhone, colors: companyColors.blue },
  { label: 'Laranja', logo: orangeLogo, team: orangeTeam, phone: orangeTeamPhone, colors: companyColors.orange },
  { label: 'Vinho', logo: wineLogo, team: wineTeam, phone: wineTeamPhone, colors: companyColors.wine },
];

/** The three colours of a stage, for the classes that light it. */
const lit = ({ light, main, dark }: typeof companyColors.green) => ({ '--light': light, '--main': main, '--dark': dark }) as CSSProperties;

/** The characters of the platform: who the people of the company are in the games, in the company's own clothes. */
export function Characters() {
  return (
    <section id="personagens" className="overflow-clip bg-canvas py-16 lg:py-20">
      <div className={container}>
        <Heading eyebrow="Personagens" parts={[{ text: 'Cada pessoa ganha um personagem ' }, { text: 'com o uniforme da sua empresa.', accent: true }]}
          lead="As cores e a logo da empresa entram sozinhas no uniforme, no capacete e no crachá. É com esse personagem que a pessoa aparece no ranking dos jogos." />
        <Reveal className="mt-10 lg:mt-12"><Team /></Reveal>
        <div className="mt-5 grid grid-cols-[minmax(0,1fr)] gap-5 lg:grid-cols-[minmax(0,1.12fr)_minmax(0,1fr)]">
          <Reveal><MakeCard /></Reveal>
          <Reveal delay={120}><LogoCard /></Reveal>
        </div>
        <Reveal className="mt-8"><FromPlan having="games" /></Reveal>
      </div>
    </section>
  );
}

/**
 * The team, going from one company to the next by itself until somebody picks one. A company's picture is fetched just
 * before its turn, and it only comes on once it is here: until then the one before stays.
 */
function Team() {
  const [ref, onScreen] = useOnScreen<HTMLDivElement>();
  const [picked, setPicked] = useState<number | null>(null);
  const wanted = useCycle(companies.length, 4600, onScreen && picked === null);
  const [here, setHere] = useState<number[]>([]);
  const [shown, setShown] = useState(0);
  const next = picked ?? wanted;
  if (next !== shown && here.includes(next)) setShown(next);

  return (
    <div ref={ref} className="relative isolate overflow-clip rounded-[32px] text-white shadow-[0_50px_90px_-60px_--alpha(var(--color-forest-950)/80%)] sm:rounded-[40px]">
      {companies.map((company, index) => (
        <div key={company.label} aria-hidden="true" style={lit(company.colors)}
          className={cn('absolute inset-0 -z-10 bg-[radial-gradient(75%_85%_at_50%_22%,var(--light),var(--main)_48%,var(--dark))] transition-opacity duration-700', index !== shown && 'opacity-0')} />
      ))}
      <div aria-hidden="true" className="absolute inset-0 -z-10 [background-image:linear-gradient(rgba(255,255,255,0.06)_1px,transparent_1px),linear-gradient(90deg,rgba(255,255,255,0.06)_1px,transparent_1px)] [background-size:56px_56px] [mask-image:radial-gradient(ellipse_70%_70%_at_50%_30%,black,transparent)]" />

      <div className="relative mx-auto aspect-[1000/1060] max-w-[1080px] sm:aspect-[2000/1120]">
        {companies.map((company, index) => (index === next || index === (next + 1) % companies.length || here.includes(index)) && (
          <picture key={company.label}>
            <source media="(min-width: 40rem)" srcSet={company.team} />
            <img src={company.phone} loading="lazy" decoding="async" onLoad={() => setHere(before => before.includes(index) ? before : [...before, index])}
              alt={index === shown ? 'Sete pessoas da mesma equipe em personagens 3D, com o uniforme, o capacete e o crachá nas cores e com a logo da empresa.' : ''}
              className={cn('absolute inset-0 size-full transition-opacity duration-700', index !== shown && 'opacity-0')} />
          </picture>
        ))}
      </div>

      <Note className="top-10 left-8" icon={BadgeCheck} title="A logo em quatro lugares">capacete, peito, costas e crachá</Note>
      <Note className="top-10 right-8" icon={MousePointerClick} title="12 prontos para escolher" late>com um toque só</Note>

      <div className="flex flex-col items-center gap-3 px-5 pb-6 sm:-mt-6 sm:flex-row sm:justify-center sm:gap-4 sm:pb-8">
        <p id="outras-empresas" className="text-[15px] font-bold text-white/90">A mesma equipe em outra empresa:</p>
        <div role="group" aria-labelledby="outras-empresas" className="flex gap-2.5">
          {companies.map((company, index) => (
            <button key={company.label} type="button" aria-label={company.label} aria-pressed={index === next} onClick={() => setPicked(index)}
              className="grid size-13 cursor-pointer place-items-center rounded-2xl bg-white shadow-[0_12px_24px_-14px_rgba(0,0,0,0.7)] transition-[scale,box-shadow] duration-200 hover:scale-105 active:scale-[0.96] aria-pressed:ring-4 aria-pressed:ring-signal focus-visible:outline-3 focus-visible:outline-offset-4 focus-visible:outline-white">
              <img src={company.logo} alt="" width={32} height={32} className="size-8" />
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}

/** A small card floating over the team, where there is room for it beside them. */
function Note({ icon: Icon, title, children, className, late = false }: { icon: typeof Check; title: string; children: ReactNode; className: string; late?: boolean }) {
  return (
    <div className={cn('absolute max-lg:hidden', className)}>
      <div data-theme="light" className={cn('flex items-center gap-3 rounded-[18px] bg-surface px-4 py-3 text-ink shadow-[0_18px_40px_-18px_rgba(0,0,0,0.6)]', late ? 'motion-safe:animate-float-late' : 'motion-safe:animate-float')}>
        <span className="grid size-9 shrink-0 place-items-center rounded-xl bg-signal text-forest-900"><Icon aria-hidden="true" className="size-[18px]" /></span>
        <span><span className="block text-sm font-extrabold">{title}</span><span className="block text-xs text-muted">{children}</span></span>
      </div>
    </div>
  );
}

const cardTitle = 'font-display text-[clamp(1.75rem,3vw,2.125rem)] font-extrabold leading-[1.08] tracking-[-0.02em] text-balance';

/** How a person makes theirs: the app's own screens on the phone, the ones already made and the choices. */
function MakeCard() {
  return (
    <div className="grid h-full gap-8 overflow-hidden rounded-[32px] bg-surface p-6 pb-0 ring-1 ring-hairline sm:p-8 sm:pb-0 md:grid-cols-[minmax(0,0.84fr)_minmax(0,1.16fr)] md:pb-0">
      <div className="flex flex-col gap-4 md:pb-8">
        <h3 className={cardTitle}>Pronto com um toque</h3>
        <p className="text-[17px] leading-relaxed text-muted">Feito também para quem quase não usa computador: a pessoa toca no personagem mais parecido com ela e já tem o seu. Depois muda o que quiser.</p>
        <ul className="mt-1 flex flex-col gap-3">
          {['Pele, cabelo, rosto, barba, óculos e roupa', 'Cada opção com foto, no próprio personagem', 'No celular ou no computador'].map(point => (
            <li key={point} className="flex items-start gap-2.5 text-base font-semibold"><Check aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-brand" />{point}</li>
          ))}
        </ul>
      </div>
      <div className="relative min-h-[420px] sm:min-h-[480px]">
        <Phone src={pickScreen} alt="A tela do app com os 12 personagens prontos para escolher." className="top-0 left-0 z-10 sm:left-[10%] md:left-0" />
        <Phone src={makeScreen} alt="A tela do app onde a pessoa muda o cabelo do personagem dela." className="top-20 right-0 sm:right-[10%] md:right-0" />
      </div>
    </div>
  );
}

function Phone({ src, alt, className }: { src: string; alt: string; className: string }) {
  return (
    <div className={cn('absolute w-[59%] max-w-[250px] rounded-[1.75rem] bg-moss-855 p-1.5 shadow-[0_24px_48px_-24px_--alpha(var(--color-moss-855)/80%)] ring-1 ring-white/10 sm:p-2', className)}>
      <img src={src} alt={alt} width={640} height={1384} loading="lazy" decoding="async" className="block h-auto w-full rounded-[1.35rem]" />
    </div>
  );
}

/** Where each logo of the picture is, so its name stands beside it. */
const places = [
  { name: 'Capacete', at: 'top-[23%] left-[41%]' }, { name: 'Peito', at: 'top-[73%] left-[8%]' },
  { name: 'Crachá', at: 'top-[79%] left-[42%]' }, { name: 'Costas', at: 'top-[72%] right-[2.5%]' },
];

/** The company's logo on the clothes, seen from the front and from behind. */
function LogoCard() {
  return (
    <div style={lit(companyColors.green)} className="relative isolate flex h-full flex-col justify-between gap-6 overflow-hidden rounded-[32px] bg-[radial-gradient(80%_70%_at_50%_70%,var(--light),var(--main)_55%,var(--dark))] pt-6 text-white sm:pt-8">
      <div className="flex flex-col gap-3 px-6 sm:px-8">
        <h3 className={cardTitle}>A marca da empresa em cada detalhe</h3>
        <p className="text-[17px] leading-relaxed text-white/85">É a mesma logo do cadastro da empresa: quando ela muda no portal, muda também no uniforme.</p>
      </div>
      <div className="relative">
        <img src={logoOnUniform} width={1200} height={760} loading="lazy" decoding="async" className="block h-auto w-full"
          alt="Dois personagens, um de frente e um de costas, com a logo da empresa no capacete, no peito, no crachá e nas costas." />
        {places.map(place => <span key={place.name} aria-hidden="true" data-theme="light" className={cn('absolute rounded-full bg-surface px-2.5 py-1 text-xs font-extrabold text-ink shadow-[0_8px_18px_-8px_rgba(0,0,0,0.6)] sm:px-3 sm:text-[13px]', place.at)}>{place.name}</span>)}
      </div>
    </div>
  );
}
