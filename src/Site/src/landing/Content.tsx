import { Link2, MessageCircleQuestion, Upload } from 'lucide-react';
import { container } from '../components/ui';
import { FromPlan, Heading, Point } from './parts';

/** A few videos of the library, with the covers they have in the platform. */
const shelf = [
  { title: 'Uso correto de EPI', subject: 'Segurança no trabalho', cover: '/covers/safety.jpg', minutes: 6 },
  { title: 'Postura no trabalho', subject: 'Ergonomia', cover: '/covers/ergonomics.jpg', minutes: 6 },
  { title: 'Ansiedade no dia a dia', subject: 'Saúde mental', cover: '/covers/wellbeing.jpg', minutes: 7 },
  { title: 'Comer bem no turno', subject: 'Alimentação', cover: '/covers/nutrition.jpg', minutes: 5 },
  { title: 'Liderança que previne', subject: 'Liderança', cover: '/covers/leadership.jpg', minutes: 8 },
  { title: 'Organização do posto', subject: 'Ambiente de trabalho', cover: '/covers/workplace.jpg', minutes: 4 },
];

/** Ready content (the library of SIPAT Online) on one side, and how the company's own videos and games come in on the other. */
export function Content() {
  return (
    <section className="bg-surface py-24 lg:py-32">
      <div className={container}>
        <Heading eyebrow="Conteúdo" parts={[{ text: 'Conteúdo pronto, e o seu também.' }]}
          lead="Comece com a biblioteca da SIPAT Online, organizada por assunto, e junte os vídeos e os jogos da sua empresa no mesmo treinamento." />
        <div className="mt-12 grid grid-cols-[minmax(0,1fr)] gap-14 lg:mt-16 lg:grid-cols-[minmax(0,1.4fr)_minmax(0,1fr)] lg:gap-0">
          <div className="flex flex-col gap-6 lg:pr-14">
            <div className="flex flex-col gap-1.5">
              <h3 className="text-xl font-bold tracking-[-0.01em]">Biblioteca pronta</h3>
              <p className="text-base leading-relaxed text-muted">Mais de 300 vídeos de SIPAT, saúde e segurança, curtos e feitos para o celular.</p>
            </div>
            <ul className="grid grid-cols-2 gap-x-4 gap-y-6 sm:grid-cols-3">
              {shelf.map(video => (
                <li key={video.title} className="flex flex-col gap-2.5">
                  <img src={video.cover} alt="" loading="lazy" decoding="async" className="aspect-video w-full rounded-lg object-cover ring-1 ring-black/5" />
                  <span className="flex flex-col gap-0.5">
                    <span className="text-[15px] font-bold leading-snug">{video.title}</span>
                    <span className="text-[13px] text-muted">{video.subject} · {video.minutes} min</span>
                  </span>
                </li>
              ))}
            </ul>
          </div>
          <div className="flex flex-col gap-6 lg:border-l lg:border-hairline lg:pl-14">
            <div className="flex flex-col gap-1.5">
              <h3 className="text-xl font-bold tracking-[-0.01em]">Conteúdo próprio</h3>
              <p className="text-base leading-relaxed text-muted">Os vídeos da sua empresa entram na montagem como qualquer outro, com jogo, certificado e relatório.</p>
            </div>
            <ul className="flex flex-col gap-5">
              <Point icon={Upload} title="Envie o arquivo">O vídeo de integração, a palavra do diretor, o treinamento da unidade.</Point>
              <Point icon={Link2} title="Ou cole o link">Do YouTube ou do Vimeo, sem baixar nada.</Point>
              <Point icon={MessageCircleQuestion} title="Faça o quiz da empresa">Como “Onde fica o ponto de encontro da unidade?”.</Point>
            </ul>
            <div className="mt-auto pt-2"><FromPlan plan="Diamante" /></div>
          </div>
        </div>
      </div>
    </section>
  );
}
