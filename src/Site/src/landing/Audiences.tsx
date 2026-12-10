import { Check } from 'lucide-react';
import { useState, type KeyboardEvent } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Heading } from './parts';

/** A real screen of the platform, from the fictitious company of the pictures: a piece of the computer, or the phone. */
interface Shot { kind: 'screen' | 'phone'; src: string; width: number; height: number; alt: string }

const chapters: { label: string; title: string; text: string; points: string[]; shot: Shot; caption: string }[] = [
  {
    label: 'RH e SESMT', title: 'Monte, publique e acompanhe sem planilha paralela.',
    text: 'Use um treinamento pronto ou monte a semana vídeo a vídeo. Cadastre as pessoas pela planilha do RH e veja quem está em dia.',
    points: ['Treinamentos prontos ou montados do zero', 'Cada dia na sua data, ou tudo aberto', 'Cadastro das pessoas por planilha', 'Relatório por dia e certificados em PDF'],
    shot: { kind: 'screen', src: '/produto/painel-colaboradores.webp', width: 1740, height: 1160, alt: 'Tela Colaboradores: 48 colaboradores, 36 em andamento e 10 que concluíram, com a unidade, o setor e o andamento de cada pessoa.' },
    caption: 'Colaboradores: até onde cada pessoa chegou, em cada treinamento.',
  },
  {
    label: 'Quem assiste', title: 'Vídeo curto, no celular, sem instalar nada.',
    text: 'A pessoa entra pelo link da empresa, assiste no tempo dela e continua de onde parou. O botão Próximo segue a ordem do dia.',
    points: ['Abre no navegador do celular', 'Continua de onde parou', 'Jogos e quiz entre os vídeos', 'Certificado no fim'],
    shot: { kind: 'phone', src: '/produto/celular-colaborador.webp', width: 780, height: 1688, alt: 'Início do colaborador no celular: a posição no ranking dos jogos e o vídeo para continuar de onde parou.' },
    caption: 'O início de quem assiste, com o vídeo para continuar.',
  },
  {
    label: 'Diretoria', title: 'A prova de que a SIPAT aconteceu.',
    text: 'Quem assistiu, quando e em qual dia, por unidade e por setor. O certificado de cada pessoa fica guardado na plataforma.',
    points: ['Quem está em dia e quem está pendente', 'Por unidade e por setor', 'Certificado de cada pessoa', 'Ranking entre setores'],
    shot: { kind: 'screen', src: '/produto/painel-unidades.webp', width: 1500, height: 995, alt: 'Presença por dia, do Dia 1 ao Dia 4, e a tabela por unidade: Fábrica, Matriz e Centro de Distribuição, com quem concluiu e quem está pendente.' },
    caption: 'Presença por dia e por unidade, na Visão geral.',
  },
  {
    label: 'A sua marca', title: 'O portal com a cara da empresa.',
    text: 'Logo, cores e a capa da campanha na entrada e na área de cada pessoa, e o certificado com o emblema da empresa.',
    points: ['Logo e cores no portal', 'Capa da campanha na entrada', 'Certificado personalizado', 'Vídeos da própria empresa'],
    shot: { kind: 'phone', src: '/produto/celular-treinamento.webp', width: 780, height: 1688, alt: 'Página do treinamento SIPAT 2026 no celular, com a logo da empresa, os dias concluídos e o botão Continuar vídeo.' },
    caption: 'A página do treinamento, com a logo da empresa.',
  },
];

/** Four ways to read the same platform: tabs over the chapter, the words on one side and a real screen on the other. */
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
    <section id="para-quem" className="bg-mint-50 py-24 lg:py-32 dark:bg-canvas">
      <div className={container}>
        <Heading eyebrow="Para quem é" parts={[{ text: 'Uma plataforma, ' }, { text: 'quatro jeitos de ganhar.', accent: true }]} />
        {/* the row of tabs scrolls inside the page on a narrow phone instead of widening it */}
        <div role="tablist" aria-label="Para quem é" onKeyDown={move} className="mt-10 flex gap-7 overflow-x-auto border-b border-line lg:mt-12 lg:gap-10">
          {chapters.map((item, index) => (
            <button key={item.label} id={`capitulo-${index}`} type="button" role="tab" aria-selected={index === current} aria-controls="capitulo-painel" tabIndex={index === current ? 0 : -1}
              onClick={() => setCurrent(index)}
              className="relative shrink-0 pt-1 pb-3.5 text-[15px] font-semibold whitespace-nowrap text-muted transition-colors duration-150 after:absolute after:inset-x-0 after:-bottom-px after:h-0.5 after:bg-transparent hover:text-ink aria-selected:text-ink aria-selected:after:bg-brand focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand sm:text-base">
              {item.label}
            </button>
          ))}
        </div>
        <div id="capitulo-painel" role="tabpanel" aria-labelledby={`capitulo-${current}`}
          className="mt-10 grid grid-cols-[minmax(0,1fr)] items-start gap-10 lg:mt-12 lg:grid-cols-[minmax(0,5fr)_minmax(0,7fr)] lg:gap-14">
          <div key={`texto-${current}`} className="flex flex-col gap-4 motion-safe:animate-caption lg:pt-2">
            <h3 className="font-display text-[clamp(1.5rem,2.4vw,1.875rem)] font-bold leading-[1.12] tracking-[-0.02em] text-balance">{chapter.title}</h3>
            <p className="text-[17px] leading-relaxed text-muted">{chapter.text}</p>
            <ul className="mt-2 flex flex-col gap-3 border-t border-hairline pt-5">
              {chapter.points.map(point => (
                <li key={point} className="flex items-start gap-2.5 text-base font-semibold"><Check aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-brand" />{point}</li>
              ))}
            </ul>
          </div>
          <figure className="flex min-w-0 flex-col gap-3">
            <div className="relative aspect-[4/3] overflow-hidden rounded-2xl bg-surface shadow-[0_30px_60px_-30px_rgba(14,42,34,0.35)] ring-1 ring-hairline sm:aspect-[3/2]">
              {chapters.map((item, index) => <ShotLayer key={item.label} shot={item.shot} shown={index === current} />)}
            </div>
            <figcaption className="text-sm text-muted">{chapter.caption}</figcaption>
          </figure>
        </div>
      </div>
    </section>
  );
}

/** One screen in the frame, faded in when its chapter is open: a computer screen bleeding off the corner, or a phone rising from the bottom. */
function ShotLayer({ shot, shown }: { shot: Shot; shown: boolean }) {
  const image = <img src={shot.src} alt={shot.alt} width={shot.width} height={shot.height} loading="lazy" decoding="async"
    className={shot.kind === 'screen' ? 'absolute top-[7%] left-[5%] w-[150%] max-w-none rounded-lg shadow-[0_1px_2px_rgba(14,42,34,0.06),0_18px_40px_-24px_rgba(14,42,34,0.4)] ring-1 ring-black/5 sm:w-[112%]' : 'block w-full rounded-[1.1rem]'} />;
  return (
    <div aria-hidden={!shown} className={cn('absolute inset-0 transition-opacity duration-300 ease-out', shown ? 'opacity-100' : 'opacity-0')}>
      {shot.kind === 'screen' ? image : (
        <div className="absolute top-[7%] left-1/2 w-[46%] -translate-x-1/2 rounded-[1.5rem] bg-[#020d0a] p-1.5 shadow-[0_24px_48px_-28px_rgba(2,13,10,0.7)] sm:w-[36%] sm:p-2">{image}</div>
      )}
    </div>
  );
}
