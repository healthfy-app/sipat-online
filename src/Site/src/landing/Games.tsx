import { Brain, Gauge, Layers, ListOrdered, MessageCircleQuestion, Puzzle, Search, Signpost } from 'lucide-react';
import { container } from '../components/ui';
import { FromPlan, Heading } from './parts';

/** The seven kinds of game of the platform (games/gameTypes.ts in src/Web), and the three levels each comes in. */
const kinds = [
  { icon: MessageCircleQuestion, name: 'Quiz', text: 'Perguntas sobre o vídeo que acabou de passar.' },
  { icon: Signpost, name: 'Simulador de cenários', text: 'Uma situação do dia a dia e a decisão certa a tomar.' },
  { icon: Search, name: 'Caça aos riscos', text: 'Encontre os perigos escondidos na cena.' },
  { icon: Brain, name: 'Jogo da memória', text: 'Pares de EPIs, placas e cuidados.' },
  { icon: Puzzle, name: 'Quebra-cabeça', text: 'Monte a capa do vídeo, peça por peça.' },
  { icon: Layers, name: 'Seguro ou arriscado?', text: 'Situação por situação, decida rápido.' },
  { icon: ListOrdered, name: 'Ordenação', text: 'Coloque os passos na ordem certa.' },
  { icon: Gauge, name: 'Três níveis', text: 'O mesmo assunto em fácil, médio e difícil.' },
];

/** The games as a plain list, and beside it the ranking itself: the real screen, with the characters on the podium. */
export function Games() {
  return (
    <section id="jogos" className="bg-forest-950 py-24 text-white lg:py-32">
      <div className={container}>
        <div className="grid grid-cols-[minmax(0,1fr)] items-center gap-14 lg:grid-cols-[minmax(0,1fr)_minmax(0,340px)] lg:gap-20">
          <div>
            <Heading light eyebrow="Gamificação" parts={[{ text: 'Jogos que fazem pensar, e um ranking que movimenta a empresa.' }]}
              lead="Mais de 200 jogos prontos entram entre os vídeos. Cada acerto vale pontos, e o ranking mostra quem está na frente: pessoas, setores e unidades." />
            <ul className="mt-10 grid gap-x-10 sm:grid-cols-2">
              {kinds.map(kind => (
                <li key={kind.name} className="flex gap-3.5 border-t border-white/10 py-4">
                  <kind.icon aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-mint-300" />
                  <span className="flex flex-col gap-0.5">
                    <span className="font-bold">{kind.name}</span>
                    <span className="text-[15px] leading-relaxed text-[#b9cfc4]">{kind.text}</span>
                  </span>
                </li>
              ))}
            </ul>
            <div className="mt-8"><FromPlan plan="Diamante" light /></div>
          </div>
          <figure className="mx-auto w-full max-w-[300px] lg:max-w-none">
            <div className="rounded-[2rem] bg-[#020d0a] p-2 shadow-[0_40px_80px_-40px_rgba(0,0,0,0.9)] ring-1 ring-white/15">
              <img src="/produto/celular-ranking.webp" width={780} height={1688} loading="lazy" decoding="async" className="block w-full rounded-[1.6rem]"
                alt="Ranking dos jogos no celular: a pessoa em 3º lugar com 840 pontos, e o pódio com os personagens de capacete na cor e com a logo da empresa." />
            </div>
            <figcaption className="mt-4 text-center text-sm text-[#9fbcae]">O ranking no celular, com o personagem de cada pessoa.</figcaption>
          </figure>
        </div>
      </div>
    </section>
  );
}
