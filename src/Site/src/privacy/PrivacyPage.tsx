import { useEffect, type ReactNode } from 'react';
import { SiteFooter } from '../components/SiteFooter';
import { SiteHeader } from '../components/SiteHeader';
import { container, display, eyebrow, lead } from '../components/ui';
import { cn } from '../lib/cn';
import { company } from '../lib/company';
import { contactEmail, mailTo } from '../lib/contact';

/** The date the text below was last changed; change both together. */
const updated = '23/12/2026';

function Part({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-3">
      <h2 className="font-display text-2xl font-extrabold leading-tight tracking-[-0.02em]">{title}</h2>
      <div className="flex flex-col gap-3 leading-relaxed text-ink-soft [&_li]:ml-5 [&_li]:list-disc [&_ul]:flex [&_ul]:flex-col [&_ul]:gap-1.5">{children}</div>
    </section>
  );
}

/**
 * The privacy notice of the site, for whoever visits and buys. The people who take the trainings have a notice of their
 * own, on their company's portal. It says only what the site and the platform really do with what is typed here.
 */
export default function PrivacyPage() {
  useEffect(() => {
    const before = document.title;
    document.title = 'Privacidade · SIPAT Online';
    return () => { document.title = before; };
  }, []);
  return (
    <>
      <a href="#conteudo" className="sr-only z-50 rounded-xl bg-signal px-4 py-3 font-bold text-forest-900 focus:not-sr-only focus:fixed focus:top-3 focus:left-3">Pular para o conteúdo</a>
      <SiteHeader />
      <main id="conteudo" className={cn(container, 'py-16 lg:py-24')}>
        <div className="flex max-w-[760px] flex-col gap-5">
          <p className={eyebrow}>SIPAT Online</p>
          <h1 className={display}>Privacidade</h1>
          <p className={lead}>O que este site faz com os seus dados, de acordo com a Lei Geral de Proteção de Dados (Lei nº 13.709/2018). Atualizado em {updated}.</p>
          <div className="mt-4 flex flex-col gap-10 rounded-[28px] bg-surface p-6 ring-1 ring-hairline sm:p-8">
            <Part title="Quem responde pelos dados">
              <p>{company.legalName}, CNPJ {company.cnpj}, que vende e fatura a SIPAT Online.</p>
            </Part>
            <Part title="O que pedimos, e para quê">
              <ul>
                <li><strong>Orçamento:</strong> nome, e-mail, empresa, CNPJ, plano, número de pessoas e valor, para gerar o orçamento, enviá-lo a você e entrar em contato.</li>
                <li><strong>Compra:</strong> CNPJ e nome da empresa, o endereço do portal, e o nome, e-mail e celular de quem vai administrar, para criar o portal, cobrar e dar o acesso.</li>
                <li><strong>Pedido de parceria:</strong> CNPJ e nome da sua empresa, o endereço do portal, o seu nome, e-mail e celular, e a senha que você cria, para analisar o pedido, criar o portal e falar com você. A senha é guardada de um jeito que não permite lê-la.</li>
                <li><strong>Pagamento:</strong> o Asaas, que processa os pagamentos, recebe o nome da empresa, o CNPJ e o e-mail de quem compra, para fazer a cobrança.</li>
                <li><strong>Cartão:</strong> os dados do cartão e do titular são digitados na página do Asaas. Eles não passam pelos nossos servidores nem ficam guardados com a gente.</li>
                <li><strong>Consulta do CNPJ:</strong> no orçamento, na compra e no pedido de parceria, o seu navegador consulta o CNPJ na BrasilAPI para preencher o nome da empresa.</li>
              </ul>
              <p>Não vendemos os seus dados.</p>
            </Part>
            <Part title="No seu navegador">
              <p>O site guarda no próprio aparelho o tema escolhido (claro ou escuro) e a identificação do seu pedido, para você voltar a ele. As fontes das letras são carregadas do próprio site.</p>
            </Part>
            <Part title="Por quanto tempo">
              <p>Pedidos de orçamento, de compra e de parceria ficam guardados até você pedir a exclusão, salvo o que a lei obriga a guardar, como os registros de venda.</p>
            </Part>
            <Part title="Seus direitos">
              <p>Você pode pedir para confirmar, ver, corrigir ou excluir os seus dados e saber com quem eles foram compartilhados. Escreva para <a href={mailTo('Privacidade: SIPAT Online')} className="font-bold text-brand underline underline-offset-4">{contactEmail}</a>, aos cuidados do encarregado de dados, {company.privacyOfficer}. Se não for atendido, você pode procurar a Autoridade Nacional de Proteção de Dados (ANPD).</p>
            </Part>
            <Part title="Para quem faz os treinamentos">
              <p>Se a sua empresa já usa a SIPAT Online, o aviso de privacidade da plataforma está no portal dela.</p>
            </Part>
          </div>
        </div>
      </main>
      <SiteFooter />
    </>
  );
}
