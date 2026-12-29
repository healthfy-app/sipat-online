import { ArrowLeft } from 'lucide-react';
import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';

/** The date the text below was last changed; change both together. */
const UPDATED = '29/12/2026';

function Part({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="grid gap-2">
      <h2 className="m-0 text-lg font-semibold tracking-tight text-foreground">{title}</h2>
      <div className="grid gap-2 text-[0.9375rem] leading-relaxed text-foreground/85 [&_li]:ml-5 [&_li]:list-disc [&_p]:m-0 [&_ul]:m-0 [&_ul]:grid [&_ul]:gap-1 [&_ul]:p-0">{children}</div>
    </section>
  );
}

/**
 * The legal notice: what the platform keeps about a person, why, who sees it, for how long, and how to ask for it.
 * It says only what the system really does. Open to anyone, signed in or not.
 */
export default function LegalPage({ tenantName, back }: { tenantName: string; back: string }) {
  return (
    <div className="min-h-dvh bg-background font-sans text-foreground">
      <div className="mx-auto grid max-w-3xl gap-6 px-5 py-8 motion-safe:animate-arrive">
        <Link className="inline-flex w-fit items-center gap-1.5 rounded-md text-sm font-semibold text-primary no-underline hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring" to={back}>
          <ArrowLeft aria-hidden="true" className="size-4" />Voltar
        </Link>
        <header className="grid gap-1.5">
          <p className="m-0 text-[0.6875rem] font-bold uppercase tracking-[0.08em] text-primary">SIPAT Online</p>
          <h1 className="m-0 text-[clamp(1.625rem,4vw,2.125rem)] font-semibold leading-tight tracking-[-0.025em]">Aviso legal e de privacidade</h1>
          <p className="m-0 text-sm text-muted-foreground">Como tratamos os seus dados pessoais, de acordo com a Lei Geral de Proteção de Dados (Lei nº 13.709/2018). Atualizado em {UPDATED}.</p>
        </header>
        <div className="grid gap-6 rounded-xl bg-card p-6 shadow-card max-sm:p-5">
          <Part title="Quem cuida dos seus dados">
            <p><strong data-no-translate>{tenantName}</strong> decide quais treinamentos você recebe e quais dados seus são cadastrados: é a controladora. A SIPAT Online fornece a plataforma e trata os dados em nome dela: é a operadora.</p>
          </Part>
          <Part title="O que guardamos">
            <ul>
              <li><strong>Cadastro:</strong> nome e login. Se a sua empresa informar: matrícula, e-mail, telefone, unidade e setor.</li>
              <li><strong>Autocadastro</strong> (onde a sua empresa usar): o que você preenche na tela de login ou no link da empresa (nome, login, unidade, setor e, se ela pedir, e-mail, telefone e foto) e a senha que você cria.</li>
              <li><strong>Treinamentos:</strong> quais vídeos você assistiu e até onde, respostas e pontos nos jogos, e os certificados emitidos.</li>
              <li><strong>Perfil:</strong> a foto, se você escolher uma.</li>
              <li><strong>Comentários nos vídeos</strong> (onde estiverem ligados): o que você escreve embaixo dos vídeos e as suas respostas.</li>
              <li><strong>Chat</strong> (onde estiver ligado): as mensagens que você escreve e a data em que você confirmou o aviso do chat.</li>
              <li><strong>Pedidos de ajuda:</strong> o que você escreve ao pedir ajuda no chat, as respostas, a página em que você estava e o tipo do aparelho (navegador, sistema e tamanho da tela).</li>
              <li><strong>Acesso:</strong> data e hora das ações feitas na sua conta e registros técnicos de funcionamento, sem a sua senha.</li>
            </ul>
            <p><strong>Câmera nos jogos:</strong> alguns jogos também podem ser jogados com a câmera, se você quiser. A imagem é lida no seu próprio aparelho: não é gravada, não é enviada e não serve para identificar você.</p>
            <p>Não pedimos dados de saúde, biometria, religião nem outros dados sensíveis. Não os escreva nos comentários nem no chat. Também não escreva ali senha nem número de documento.</p>
          </Part>
          <Part title="Para que usamos">
            <ul>
              <li>Entregar os treinamentos de segurança do trabalho e comprovar a sua participação.</li>
              <li>Mostrar o seu andamento a você e à sua empresa.</li>
              <li>Permitir que colegas comentem os vídeos e conversem, com respeito.</li>
              <li>Manter a plataforma segura e corrigir falhas.</li>
            </ul>
            <p>Não vendemos seus dados, não mostramos publicidade e não os usamos para outra finalidade.</p>
          </Part>
          <Part title="Quem vê">
            <ul>
              <li>A administração da sua empresa vê o seu cadastro, o seu andamento e os seus certificados. “Administração”, neste aviso, é quem administra a empresa inteira e, onde houver, quem coordena a sua unidade: o coordenador só vê as pessoas da unidade dele. Se a sua empresa contratou por um parceiro da SIPAT Online, a equipe desse parceiro também vê.</li>
              <li>No autocadastro, até a empresa liberar, só a administração dela e a equipe da SIPAT Online veem o seu pedido e a sua foto. Quem ainda não foi liberado não vê dado nem foto de ninguém. Se a sua empresa contratou por um parceiro da SIPAT Online, a equipe desse parceiro também vê.</li>
              <li>No ranking dos jogos, os colegas veem o seu nome, a sua foto e os seus pontos, se a sua empresa deixar o ranking visível.</li>
              <li>Nos comentários de um vídeo, os colegas da sua empresa que têm o mesmo treinamento leem o seu nome, a sua foto e o que você escreveu. A administração da sua empresa e a equipe da SIPAT Online moderam e podem ler todos. Se a sua empresa contratou por um parceiro da SIPAT Online, a equipe desse parceiro também lê.</li>
              <li>Se você curtir um vídeo e contar o que achou, quem administra a empresa inteira e a equipe da SIPAT Online leem o texto com o seu nome. Os colegas e quem coordena a sua unidade não veem o que você escreveu ali. Se a sua empresa contratou por um parceiro da SIPAT Online, a equipe desse parceiro também lê.</li>
              <li>No chat, os colegas do grupo leem as suas mensagens. A administração da sua empresa e a equipe da SIPAT Online moderam e podem ler todos os grupos. As entradas da equipe da SIPAT Online nos grupos ficam registradas. Para apurar um caso, a pedido da sua empresa ou de autoridade, a equipe pode exportar as conversas de um período; toda exportação fica registrada com o motivo. Se a sua empresa contratou por um parceiro da SIPAT Online, a equipe desse parceiro também lê.</li>
              <li>Um pedido de ajuda é lido por você, pela administração da sua empresa e pela equipe da SIPAT Online. Os colegas não veem. Para responder, a administração pode repassar o assunto à equipe da SIPAT Online. Perguntas frequentes nascem desses pedidos sem o nome nem os dados de ninguém. Se a sua empresa contratou por um parceiro da SIPAT Online, a equipe desse parceiro também lê.</li>
              <li>Quem denuncia um comentário ou uma mensagem não é identificado para a empresa nem para os colegas.</li>
              <li>Fora a equipe desse parceiro, quando houver um, pessoas de outras empresas nunca veem os seus dados.</li>
            </ul>
          </Part>
          <Part title="Por quanto tempo">
            <ul>
              <li><strong>Mensagens do chat:</strong> 180 dias; depois são apagadas. Uma mensagem removida some do grupo na hora, e a moderação ainda a vê nesse prazo. Mensagens de um caso em apuração (por exemplo, denúncia de racismo ou assédio) são preservadas até ele terminar.</li>
              <li><strong>Comentários nos vídeos:</strong> 180 dias, contados do comentário; as respostas saem junto com ele. Um comentário apagado ou removido some na hora, e a moderação ainda o vê nesse prazo. Comentários de um caso em apuração são preservados até ele terminar.</li>
              <li><strong>Pedidos de ajuda:</strong> 12 meses, contados da última mensagem; depois são apagados com toda a conversa.</li>
              <li><strong>Pedido de autocadastro:</strong> recusado, os seus dados e a foto são apagados na hora; sem resposta, em 60 dias. Liberado, ele vira o seu cadastro.</li>
              <li><strong>Foto de perfil:</strong> até você remover. A administração da sua empresa também pode remover uma foto imprópria.</li>
              <li><strong>Cadastro, andamento e certificados:</strong> enquanto a sua empresa usar a plataforma, porque comprovam o treinamento. Depois disso, a exclusão é feita a pedido da empresa.</li>
              <li><strong>Cópias de segurança:</strong> 30 dias.</li>
            </ul>
          </Part>
          <Part title="Como protegemos">
            <ul>
              <li>Conexão criptografada (HTTPS) em todas as páginas.</li>
              <li>Senhas guardadas de forma que nem a nossa equipe consegue ler.</li>
              <li>Os dados de cada empresa ficam separados dos das outras.</li>
              <li>Vídeos e certificados ficam em armazenamento fechado, entregues só a quem tem acesso.</li>
              <li>As ações de administração e de moderação ficam registradas.</li>
              <li>A foto de perfil é guardada sem os dados de local e de aparelho.</li>
            </ul>
          </Part>
          <Part title="Seus direitos">
            <p>Você pode pedir para confirmar, ver, corrigir ou excluir os seus dados, e saber com quem eles foram compartilhados.</p>
            <ul>
              <li><strong>Ver e baixar:</strong> abra “Meu perfil” no menu e toque em “Baixar meus dados”.</li>
              <li><strong>Corrigir ou excluir:</strong> peça à administração ou ao RH da sua empresa, que é quem mantém o seu cadastro. Excluir um cadastro com treinamentos concluídos depende da obrigação da empresa de comprovar esses treinamentos.</li>
              <li><strong>Foto, comentários e mensagens:</strong> você mesmo troca ou remove a sua foto em “Meu perfil” e apaga os seus comentários e as suas mensagens.</li>
            </ul>
            <p>Se não for atendido, você pode procurar a Autoridade Nacional de Proteção de Dados (ANPD).</p>
          </Part>
          <Part title="Contato">
            <p>Fale primeiro com a administração ou o RH de <span data-no-translate>{tenantName}</span>, por exemplo em “Pedir ajuda”, no chat. Para falar com a SIPAT Online sobre privacidade, escreva para <a className="font-semibold text-primary" href="mailto:contato@sipatonline.com.br">contato@sipatonline.com.br</a>, aos cuidados do encarregado de dados, Rafael Abreu Palma.</p>
          </Part>
        </div>
      </div>
    </div>
  );
}
