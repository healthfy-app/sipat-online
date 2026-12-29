import { Check, Hand, ScanFace, Scissors, ShieldCheck } from 'lucide-react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal } from '../lib/motion';
import { cardTitle, FromPlan, Heading } from './parts';
import cameraScreen from './games/celular-camera.webp';
import memoryScreen from './games/celular-memoria.webp';
import quizScreen from './games/celular-quiz.webp';

/** What makes a game easy to follow for somebody who rarely plays. */
const easy = ['Fotos de EPIs, placas e equipamentos nas cartas', 'Som a cada acerto, com botão para desligar', 'No fim, o jogo mostra o que vale rever'];

/** The gestures the platform reads (games/camera/cameraUses.ts in src/Web), each with what it does in a game. */
const gestures = [
  { icon: Hand, text: 'Os dedos escolhem a resposta' },
  { icon: ScanFace, text: 'A cabeça diz seguro ou arriscado' },
  { icon: Scissors, text: 'A mão corta o risco no ar' },
];

/**
 * The games for everybody: what makes them easy for who rarely plays, and the camera for who wants it. The three screens
 * are the platform's own (games in src/Web), taken on a phone: the memory game with the photos the app brings, a
 * question of the quiz, and what a game shows before it asks for the camera. What is said of the camera is what the
 * platform does: four games, the gesture drawn and tried before the match, the picture read on the device, the same
 * points as by touch.
 */
export function ForEveryone() {
  return (
    <section id="jogos-para-todos" className="overflow-clip bg-canvas py-16 lg:py-20">
      <div className={container}>
        <Heading eyebrow="Para todos os públicos" parts={[{ text: 'Todo mundo consegue jogar, ' }, { text: 'no toque ou com a câmera.', accent: true }]}
          lead="Feitos para quem trabalha na operação e joga no celular: palavras do dia a dia, letras grandes e fotos dos equipamentos. Quem quiser ainda responde com gestos, na frente da câmera." />
        <div className="mt-10 grid grid-cols-[minmax(0,1fr)] gap-5 lg:mt-12 lg:grid-cols-[minmax(0,1.12fr)_minmax(0,1fr)]">
          <Reveal><TouchCard /></Reveal>
          <Reveal delay={120}><CameraCard /></Reveal>
        </div>
        <Reveal className="mt-8"><FromPlan having="games" /></Reveal>
      </div>
    </section>
  );
}

/** Each card ends in the platform's own screens, rising from its lower edge: the taller the card, the more of them shows. */
const card = 'relative isolate flex h-full flex-col gap-6 overflow-hidden rounded-[32px] p-6 pb-0 sm:p-8 sm:pb-0';
const row = 'flex items-start gap-2.5 text-base font-semibold';

/** By touch: what makes the games easy, over two of their screens, side by side from the middle of the card. A phone has room for one, so there the quiz stays out. */
function TouchCard() {
  return (
    <div className={cn(card, 'bg-surface ring-1 ring-hairline')}>
      <div className="flex flex-col gap-4">
        <h3 className={cardTitle}>Fácil de entender na primeira vez</h3>
        <p className="text-[17px] leading-relaxed text-muted">Um toque de cada vez e botões largos, no celular ou no computador. Antes de começar, cada jogo explica o que fazer em poucos passos.</p>
      </div>
      <ul className="flex flex-col gap-3">
        {easy.map(point => <li key={point} className={row}><Check aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-brand" />{point}</li>)}
      </ul>
      <div className="relative mt-2 min-h-[320px] flex-1 sm:min-h-[340px]">
        <Phone src={memoryScreen} alt="O jogo da memória no celular: cartas com a foto do capacete, dos óculos e das luvas, e cartas com o que cada um protege." className="top-0 left-1/2 w-[68%] -translate-x-1/2 sm:right-[calc(50%+6px)] sm:left-auto sm:w-[47%] sm:translate-x-0" />
        <Phone src={quizScreen} alt="Uma pergunta do quiz no celular, com três respostas em botões largos." className="top-14 left-[calc(50%+6px)] hidden w-[47%] sm:block" />
      </div>
    </div>
  );
}

/** With the camera: the gestures, what happens to the picture, and the screen that draws the gesture before asking. */
function CameraCard() {
  return (
    <div className={cn(card, 'bg-forest-900 text-white ring-1 ring-white/10')}>
      <div aria-hidden="true" className="pointer-events-none absolute -bottom-48 left-1/2 -z-10 size-[620px] -translate-x-1/2 rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-fern-430)/45%),transparent)]" />
      <div className="flex flex-col gap-4">
        <h3 className={cardTitle}>Com a câmera, para quem quiser</h3>
        <p className="text-[17px] leading-relaxed text-moss-125">Em quatro jogos dá para responder com gestos. O jogo mostra o gesto desenhado antes de ligar a câmera, e a pessoa treina antes de valer pontos.</p>
      </div>
      <ul className="flex flex-col gap-3">
        {gestures.map(gesture => <li key={gesture.text} className={row}><gesture.icon aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-signal" />{gesture.text}</li>)}
      </ul>
      <p className="flex items-start gap-3 rounded-2xl bg-white/[0.06] p-4 text-sm leading-relaxed text-moss-89">
        <ShieldCheck aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-signal" />
        <span><strong className="text-white">A imagem não sai do aparelho.</strong> Não é gravada nem enviada, e quem joga no toque ganha os mesmos pontos.</span>
      </p>
      <div className="relative mt-2 min-h-[230px] flex-1 sm:min-h-[250px]">
        <Phone src={cameraScreen} alt="A tela que aparece antes de ligar a câmera: três mãos desenhadas, com um, dois e três dedos, e a frase Responda mostrando os dedos." className="top-0 left-1/2 w-[59%] -translate-x-1/2" />
      </div>
    </div>
  );
}

/** A screen of the platform inside the outline of a phone. Where it stands and how wide it is comes from who places it. */
function Phone({ src, alt, className }: { src: string; alt: string; className: string }) {
  return (
    <div className={cn('absolute max-w-[230px] rounded-[1.75rem] bg-moss-855 p-1.5 shadow-[0_24px_48px_-24px_--alpha(var(--color-moss-855)/80%)] ring-1 ring-white/10 sm:p-2', className)}>
      <img src={src} alt={alt} width={640} height={1346} loading="lazy" decoding="async" className="block h-auto w-full rounded-[1.35rem]" />
    </div>
  );
}
