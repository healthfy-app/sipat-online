import { Check } from 'lucide-react';
import { useState, type KeyboardEvent } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal } from '../lib/motion';
import { Heading } from './parts';

interface Shot { kind: 'screen' | 'phone'; src: string; width: number; height: number }

const chapters: { label: string; shot: Shot; chip: string; title: string; text: string; points: string[] }[] = [
  {
    label: 'Para o RH e o SESMT', shot: { kind: 'screen', src: '/produto/painel-colaboradores.webp', width: 1740, height: 1160 }, chip: 'Visão geral: quem está em dia e quem está pendente',
    title: 'Monte, publique e acompanhe sem planilha paralela.',
    text: 'Use um treinamento pronto ou monte a semana vídeo a vídeo. Cadastre as pessoas pela planilha do RH e veja quem está em dia.',
    points: ['Treinamentos prontos ou montados do zero', 'Cada dia na sua data, ou tudo aberto', 'Cadastro das pessoas por planilha', 'Relatório por dia e certificados em PDF'],
  },
  {
    label: 'Para quem assiste', shot: { kind: 'phone', src: '/produto/celular-video.webp', width: 780, height: 1688 }, chip: 'Dia 3 de 5 · o vídeo volta de onde parou',
    title: 'Vídeo curto, no celular, sem instalar nada.',
    text: 'A pessoa entra pelo link da empresa, assiste no tempo dela e continua de onde parou. O botão Próximo segue a ordem do dia.',
    points: ['Abre no navegador do celular', 'Continua de onde parou', 'Jogos e quiz entre os vídeos', 'Certificado no fim'],
  },
  {
    label: 'Para a diretoria', shot: { kind: 'screen', src: '/produto/painel-unidades.webp', width: 1500, height: 995 }, chip: 'Relatório do dia pronto para baixar',
    title: 'A prova de que a SIPAT aconteceu.',
    text: 'Quem assistiu, quando e em qual dia, por unidade e por setor. O certificado de cada pessoa fica guardado na plataforma.',
    points: ['Quem está em dia e quem está pendente', 'Por unidade e por setor', 'Certificado de cada pessoa', 'Ranking entre setores'],
  },
  {
    label: 'Para a sua marca', shot: { kind: 'phone', src: '/produto/celular-treinamento.webp', width: 780, height: 1688 }, chip: 'A sua logo, as suas cores e a capa da campanha',
    title: 'O portal com a cara da empresa.',
    text: 'Logo, cores e a capa da campanha na entrada e na área de cada pessoa, e o certificado com o emblema da empresa.',
    points: ['Logo e cores no portal', 'Capa da campanha na entrada', 'Certificado personalizado', 'Vídeos da própria empresa'],
  },
];

/** Four ways to read the same platform: tabs on the left, the chapter on the right, crossfading when it changes. */
export function Audiences() {
  const [current, setCurrent] = useState(0);
  const chapter = chapters[current];

  const move = (event: KeyboardEvent) => {
    const delta = event.key === 'ArrowDown' || event.key === 'ArrowRight' ? 1 : event.key === 'ArrowUp' || event.key === 'ArrowLeft' ? -1 : 0;
    if (!delta) return;
    event.preventDefault();
    const next = (current + delta + chapters.length) % chapters.length;
    setCurrent(next);
    document.getElementById(`capitulo-${next}`)?.focus();
  };

  return (
    <section id="para-quem" className="bg-mint-50 py-16 lg:py-20">
      <div className={container}>
        <Heading eyebrow="Para quem é" parts={[{ text: 'O que cada um ganha ' }, { text: 'com a SIPAT Online.', accent: true }]} />
        {/* one column no wider than the screen: the row of tabs scrolls inside it instead of widening the page */}
        <div className="mt-10 grid grid-cols-[minmax(0,1fr)] items-start gap-6 lg:mt-12 lg:grid-cols-[minmax(0,0.36fr)_minmax(0,1fr)] lg:gap-8">
          <Reveal>
            <div role="tablist" aria-label="Para quem é" aria-orientation="vertical" onKeyDown={move} className="flex gap-1.5 overflow-x-auto pb-1 lg:flex-col lg:overflow-visible lg:pb-0">
              {chapters.map((item, index) => (
                <button key={item.label} id={`capitulo-${index}`} type="button" role="tab" aria-selected={index === current} aria-controls="capitulo-painel" tabIndex={index === current ? 0 : -1}
                  onClick={() => setCurrent(index)}
                  className="shrink-0 rounded-[18px] px-5 py-4 text-left text-base font-extrabold text-ink-soft transition-[background-color,color,scale] duration-200 hover:bg-surface/70 active:scale-[0.98] aria-selected:bg-forest-900 aria-selected:text-white dark:aria-selected:bg-mint-300 dark:aria-selected:text-forest-950 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand lg:text-xl">
                  {item.label}
                </button>
              ))}
            </div>
          </Reveal>
          <Reveal delay={120}>
            <div id="capitulo-painel" role="tabpanel" aria-labelledby={`capitulo-${current}`} className="grid gap-8 rounded-[32px] bg-surface p-6 sm:p-8 md:grid-cols-2">
              <div key={`texto-${current}`} className="flex flex-col gap-4 motion-safe:animate-caption">
                <h3 className="font-display text-[clamp(1.75rem,3vw,2.125rem)] font-extrabold leading-[1.08] tracking-[-0.02em] text-balance">{chapter.title}</h3>
                <p className="text-[17px] leading-relaxed text-muted">{chapter.text}</p>
                <ul className="mt-1 flex flex-col gap-3">
                  {chapter.points.map(point => (
                    <li key={point} className="flex items-start gap-2.5 text-base font-semibold"><Check aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-brand" />{point}</li>
                  ))}
                </ul>
              </div>
              <div aria-hidden="true" className="relative min-h-[300px] overflow-hidden rounded-3xl bg-canvas md:min-h-[360px]">
                {chapters.map((item, index) => <ShotLayer key={item.label} shot={item.shot} shown={index === current} />)}
                <span key={`chip-${current}`} className="absolute inset-x-4 bottom-4 rounded-2xl bg-surface px-4 py-3.5 text-[15px] font-extrabold shadow-[0_18px_40px_-18px_rgba(0,0,0,0.5)] motion-safe:animate-rise">{chapter.chip}</span>
              </div>
            </div>
          </Reveal>
        </div>
      </div>
    </section>
  );
}

/** The real screen of the chapter, faded in when it is open: a computer screen bleeding off the corner, or a phone rising from the bottom. */
function ShotLayer({ shot, shown }: { shot: Shot; shown: boolean }) {
  const image = <img src={shot.src} alt="" width={shot.width} height={shot.height} loading="lazy" decoding="async"
    className={shot.kind === 'screen' ? 'absolute top-[7%] left-[6%] w-[150%] max-w-none rounded-lg shadow-[0_18px_40px_-24px_--alpha(var(--color-forest-900)/40%)] ring-1 ring-black/5 sm:w-[125%]' : 'block w-full rounded-[1.1rem]'} />;
  return (
    <div className={cn('absolute inset-0 transition-[opacity,scale] duration-700 ease-out', shown ? 'scale-100 opacity-100' : 'scale-[1.04] opacity-0')}>
      {shot.kind === 'screen' ? image : (
        <div className="absolute top-[7%] left-1/2 w-[52%] -translate-x-1/2 rounded-[1.5rem] bg-moss-855 p-1.5 shadow-[0_24px_48px_-28px_--alpha(var(--color-moss-855)/70%)] sm:w-[44%] sm:p-2">{image}</div>
      )}
    </div>
  );
}
