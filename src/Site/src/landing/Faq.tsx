import { Plus } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useBoleto } from '../checkout/ways';
import { guideAddress } from '../components/SiteHeader';
import { container, display } from '../components/ui';
import { cn } from '../lib/cn';
import { contactEmail, mailTo, whatsapp } from '../lib/contact';
import { Reveal, Words } from '../lib/motion';
import { planNames, planWith, topPlan } from '../plans';

const questions = [
  { q: 'Como recebo o acesso?', a: 'Assim que o pagamento é aprovado, quem vai administrar cria a senha na própria página do pedido, e o portal da empresa entra no ar (suaempresa.sipatonline.com). O link para criar a senha também chega por e-mail.' },
  { q: 'Qual é a forma de pagamento?', a: <WaysToPay /> },
  { q: 'Vocês fazem orçamento para a aprovação da empresa?', a: 'Na hora. Em Planos, escolha o número de pessoas e clique em Orçamento em PDF no plano que quiser: sai um PDF com o valor, o que está incluído, as condições, os quatro planos lado a lado e, se quiser, os dados da sua empresa, pronto para a comissão ou para mandar por e-mail.' },
  { q: 'Por quanto tempo vale o plano?', a: 'Cada compra vale uma SIPAT, para até o número de pessoas da faixa escolhida, com 30 dias de acesso à plataforma. Depois, o administrador continua com acesso aos relatórios e certificados.' },
  { q: 'Vocês têm uma biblioteca de conteúdos?', a: `Temos: mais de 200 vídeos organizados por assunto e mais de 200 jogos. No ${planNames[0]} você publica um treinamento pronto da SIPAT Online; do ${planWith.ownWeek} em diante, monta o seu.` },
  { q: 'Posso usar os vídeos da minha empresa?', a: `Pode, no plano ${planWith.ownVideos}: envie o arquivo (até 20 GB no total) ou cole o link do YouTube ou do Vimeo. Dá para criar jogos com as perguntas da empresa também.` },
  { q: 'Tem legenda, espanhol e Libras?', a: 'Tem. A legenda em português sai da fala do vídeo e a tradução para o espanhol vem em seguida, com componentes de IA aplicada. O vídeo também tem dublagem em espanhol, com voz feminina ou masculina, e a Libras entra no player pelo VLibras, o tradutor do governo.' },
  { q: 'Preciso instalar alguma coisa?', a: 'Não. A plataforma abre no navegador do computador e do celular.' },
  { q: 'Os jogos usam a câmera?', a: 'Só se a pessoa quiser. Em quatro jogos dá para responder com gestos: os dedos, a cabeça ou a mão. A imagem é lida no próprio aparelho, sem gravar nem enviar, e quem joga no toque ganha os mesmos pontos.' },
  { q: 'Como as pessoas entram?', a: 'Você cadastra pela planilha do RH ou abre o autocadastro pelo link da empresa. Ninguém entra sem alguém liberar.' },
  { q: 'Tem certificado?', a: `Tem. Cada pessoa recebe o certificado em PDF, que fica guardado na plataforma. No ${planWith.brand} e no ${topPlan}, com a cara da empresa.` },
  { q: 'Posso mudar de plano depois?', a: 'Pode. O que é de um plano acima aparece na plataforma com um cadeado e o caminho para mudar.' },
  {
    q: 'O que é a SIPAT e quem precisa fazer?',
    a: <>É a semana anual de prevenção que a NR-5 pede à CIPA. O que diz a lei, quais empresas precisam fazer e como organizar estão no <Link to={guideAddress} className="font-bold text-brand underline underline-offset-4 hover:text-ink">guia da SIPAT</Link>.</>,
  },
];

/** How a purchase is paid. The boleto enters the answer the day the platform takes it. */
function WaysToPay() {
  return useBoleto()
    ? 'Pix, cartão de crédito ou boleto, sempre à vista. No Pix e no cartão, a confirmação costuma sair em segundos, e o acesso é criado logo em seguida. No boleto, que sai no CNPJ da empresa, você cria a senha na hora e a nossa equipe libera o portal sem esperar o banco.'
    : 'Pix ou cartão de crédito, sempre à vista. A confirmação costuma sair em segundos, e o acesso é criado logo em seguida.';
}

/** The questions, each opening smoothly where the browser can animate to the height of its answer. */
export function Faq() {
  return (
    <section id="duvidas" className="bg-surface py-16 lg:py-20">
      <div className={cn(container, 'grid gap-12 lg:grid-cols-[minmax(0,0.6fr)_minmax(0,1.75fr)]')}>
        <div className="flex flex-col gap-4">
          <h2 className={display}><Words parts="Dúvidas" /></h2>
          <Reveal as="p" delay={120} className="text-[17px] leading-relaxed text-muted">
            Não achou o que queria? <a href={whatsapp()} target="_blank" rel="noopener noreferrer" className="font-bold text-brand underline underline-offset-4 hover:text-ink">Chame no WhatsApp</a> ou escreva para <a href={mailTo()} className="font-bold text-brand underline underline-offset-4 [overflow-wrap:anywhere] hover:text-ink">{contactEmail}</a>.
          </Reveal>
        </div>
        <Reveal delay={120} className="flex flex-col lg:grid lg:grid-cols-2 lg:items-start lg:gap-x-10">
          {questions.map(item => (
            <details key={item.q}
              className="group border-b border-line [interpolate-size:allow-keywords] [&::details-content]:h-0 [&::details-content]:overflow-clip open:[&::details-content]:h-auto motion-safe:[&::details-content]:transition-[height,content-visibility] motion-safe:[&::details-content]:transition-discrete motion-safe:[&::details-content]:duration-300 motion-safe:[&::details-content]:ease-out">
              <summary className="flex cursor-pointer list-none items-center justify-between gap-4 rounded-lg py-4 text-base font-extrabold sm:text-[17px] focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-brand [&::-webkit-details-marker]:hidden">
                {item.q}
                <span className="grid size-8 shrink-0 place-items-center rounded-full bg-canvas text-ink transition-[rotate,background-color] duration-300 ease-out group-open:rotate-45 group-open:bg-signal">
                  <Plus aria-hidden="true" className="size-5" />
                </span>
              </summary>
              <p className="max-w-[720px] pb-5 text-[15px] leading-relaxed text-muted">{item.a}</p>
            </details>
          ))}
        </Reveal>
      </div>
    </section>
  );
}
