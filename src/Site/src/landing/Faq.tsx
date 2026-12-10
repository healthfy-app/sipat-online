import { Plus } from 'lucide-react';
import { Signature } from '../components/Signature';
import { container, display, eyebrow } from '../components/ui';
import { cn } from '../lib/cn';
import { whatsapp } from '../lib/contact';
import { Reveal, Words } from '../lib/motion';

const questions = [
  { q: 'Como recebo o acesso?', a: 'Assim que o pagamento é aprovado, quem vai administrar recebe um e-mail com o endereço da empresa (suaempresa.sipatonline.com), o usuário e uma senha temporária.' },
  { q: 'Quais são as formas de pagamento?', a: 'Pix e cartão liberam na hora. O boleto libera quando o banco confirmar o pagamento.' },
  { q: 'Por quanto tempo vale o plano?', a: 'Cada compra vale uma SIPAT, para até o número de pessoas da faixa escolhida, com 30 dias de acesso à plataforma.' },
  { q: 'Vocês têm conteúdo pronto?', a: 'Temos: mais de 300 vídeos organizados por assunto e mais de 200 jogos. No Bronze você publica um treinamento pronto da SIPAT Online; do Prata em diante, monta o seu.' },
  { q: 'Posso usar os vídeos da minha empresa?', a: 'Pode, no plano Diamante: envie o arquivo (até 20 GB no total) ou cole o link do YouTube ou do Vimeo. Dá para criar jogos com as perguntas da empresa também.' },
  { q: 'Tem legenda, espanhol e Libras?', a: 'Tem. A legenda em português sai da fala do vídeo e a tradução para o espanhol vem em seguida, com componentes de IA aplicada. O vídeo também tem dublagem em espanhol, com voz feminina ou masculina, e a Libras entra no player pelo VLibras, o tradutor do governo.' },
  { q: 'Preciso instalar alguma coisa?', a: 'Não. A plataforma abre no navegador do computador e do celular.' },
  { q: 'Como as pessoas entram?', a: 'Você cadastra pela planilha do RH ou abre o autocadastro pelo link da empresa. Ninguém entra sem alguém liberar.' },
  { q: 'Tem certificado?', a: 'Tem. Cada pessoa recebe o certificado em PDF, que fica guardado na plataforma. No Ouro e no Diamante, com a cara da empresa.' },
  { q: 'Posso mudar de plano depois?', a: 'Pode. O que é de um plano acima aparece na plataforma com um cadeado e o caminho para mudar.' },
];

/** The questions, each opening smoothly where the browser can animate to the height of its answer. */
export function Faq() {
  return (
    <section id="duvidas" className="bg-surface py-24 lg:py-32">
      <div className={cn(container, 'grid gap-12 lg:grid-cols-[minmax(0,0.75fr)_minmax(0,1.6fr)]')}>
        <div className="flex flex-col gap-4">
          <p className={cn(eyebrow, 'text-ink-soft')}><Signature />Dúvidas frequentes</p>
          <h2 className={cn(display, 'mt-1')}><Words parts="O que perguntam antes de contratar." /></h2>
          <p className="text-[17px] leading-relaxed text-muted">
            Não achou o que queria? <a href={whatsapp()} target="_blank" rel="noopener noreferrer" className="font-bold text-brand underline underline-offset-4 hover:text-ink">Chame no WhatsApp</a>.
          </p>
        </div>
        <Reveal delay={120} className="flex flex-col border-t border-line">
          {questions.map(item => (
            <details key={item.q}
              className="group border-b border-line [interpolate-size:allow-keywords] [&::details-content]:h-0 [&::details-content]:overflow-clip open:[&::details-content]:h-auto motion-safe:[&::details-content]:transition-[height,content-visibility] motion-safe:[&::details-content]:transition-discrete motion-safe:[&::details-content]:duration-300 motion-safe:[&::details-content]:ease-out">
              <summary className="flex cursor-pointer list-none items-center justify-between gap-4 rounded-lg py-5 text-[17px] font-bold sm:text-lg focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand [&::-webkit-details-marker]:hidden">
                {item.q}
                <Plus aria-hidden="true" className="size-5 shrink-0 text-muted transition-[rotate,color] duration-200 ease-out group-open:rotate-45 group-open:text-ink" />
              </summary>
              <p className="max-w-[680px] pb-5 text-base leading-relaxed text-muted">{item.a}</p>
            </details>
          ))}
        </Reveal>
      </div>
    </section>
  );
}
