import { Check } from 'lucide-react';
import type { ReactNode } from 'react';
import { subjects } from '../landing/Subjects';

/**
 * The parts of the page "O que é a SIPAT", each with its anchor and its title in the index. What it says of the law was
 * read on 11/12/2026 in the official texts linked at the end of the page (.env, VITE_LAW_*): NR-5 as the Portaria MTP
 * 422/2021 wrote it and the Portaria MTP 4.219/2022 changed it, Lei 14.457/2022 and NR-1. Where the norm is silent
 * (format, length, theme, a SIPAT for an establishment with only a named representative) the page says so and does not
 * fill the gap.
 */
export interface Topic { id: string; title: string; body: ReactNode }

function P({ children }: { children: ReactNode }) {
  return <p className="text-[17px] leading-relaxed text-pretty text-ink-soft sm:text-lg">{children}</p>;
}

function Points({ items, ordered = false }: { items: ReactNode[]; ordered?: boolean }) {
  const List = ordered ? 'ol' : 'ul';
  return (
    <List className="flex flex-col gap-3">
      {items.map((item, index) => (
        <li key={index} className="flex items-start gap-3 text-[17px] leading-relaxed text-ink-soft sm:text-lg">
          {ordered
            ? <span className="mt-0.5 grid size-7 shrink-0 place-items-center rounded-lg bg-signal font-display text-sm font-extrabold text-forest-900">{index + 1}</span>
            : <Check aria-hidden="true" className="mt-1 size-5 shrink-0 text-brand" />}
          <span>{item}</span>
        </li>
      ))}
    </List>
  );
}

/** A passage of a norm, word for word, and where it is. */
function Norm({ children, source }: { children: ReactNode; source: string }) {
  return (
    <figure className="flex flex-col gap-3 rounded-[22px] bg-mint-50 p-6 ring-1 ring-mint-100 sm:p-7">
      <blockquote className="font-display text-xl font-bold leading-snug text-ink sm:text-[22px]">“{children}”</blockquote>
      <figcaption className="text-sm font-bold text-brand">{source}</figcaption>
    </figure>
  );
}

const start = [
  { grade: '1', from: '81 empregados' },
  { grade: '2', from: '51 empregados' },
  { grade: '3', from: '20 empregados' },
  { grade: '4', from: '20 empregados' },
];

export const topics: Topic[] = [
  {
    id: 'o-que-e', title: 'O que é a SIPAT',
    body: <>
      <P>SIPAT é a sigla de Semana Interna de Prevenção de Acidentes do Trabalho. É o período do ano em que a empresa fala de prevenção com todo mundo, com vídeos, palestras, jogos e campanhas sobre segurança, saúde e bem-estar no trabalho.</P>
      <P>O objetivo é que cada pessoa reconheça os riscos do próprio trabalho e saiba como se proteger. Para a empresa, é também uma obrigação: a NR-5 coloca a SIPAT entre as atribuições da CIPA.</P>
    </>,
  },
  {
    id: 'lei', title: 'O que diz a NR-5',
    body: <>
      <P>A SIPAT está na NR-5, a norma da CIPA, que desde 2023 se chama Comissão Interna de Prevenção de Acidentes e de Assédio, por causa da Lei 14.457/2022. Entre as atribuições da comissão, a norma diz:</P>
      <Norm source="NR-5, item 5.3.1, alínea “i”">promover, anualmente, em conjunto com o SESMT, onde houver, a Semana Interna de Prevenção de Acidentes do Trabalho - SIPAT, conforme programação definida pela CIPA.</Norm>
      <P>Daí saem as três regras da SIPAT:</P>
      <Points items={['É anual: uma vez por ano, todo ano.', 'Quem promove é a CIPA, junto com o SESMT, onde houver.', 'A programação é a CIPA quem define.']} />
      <P>Deixar de promover a SIPAT é infração prevista na NR-28, a norma das multas da inspeção do trabalho. E toda a documentação da CIPA fica no estabelecimento por, no mínimo, cinco anos (NR-5, item 5.9.2).</P>
    </>,
  },
  {
    id: 'quem', title: 'Quais empresas precisam fazer',
    body: <>
      <P>Constitui CIPA, por estabelecimento, toda organização com empregados regidos pela CLT que se enquadra no Quadro I da NR-5 (itens 5.2.1 e 5.4.1). O que decide é o número de empregados e o grau de risco da atividade, que vem do CNAE, no Quadro I da NR-4:</P>
      <div className="overflow-hidden rounded-[22px] ring-1 ring-line">
        <table className="w-full border-collapse text-left text-base sm:text-[17px]">
          <caption className="sr-only">A partir de quantos empregados o estabelecimento tem CIPA, por grau de risco</caption>
          <thead className="bg-canvas text-sm font-extrabold uppercase tracking-[0.05em] text-muted">
            <tr><th scope="col" className="px-5 py-3.5">Grau de risco</th><th scope="col" className="px-5 py-3.5">A CIPA começa em</th></tr>
          </thead>
          <tbody>
            {start.map(row => (
              <tr key={row.grade} className="border-t border-line">
                <th scope="row" className="px-5 py-3.5 font-extrabold">{row.grade}</th><td className="px-5 py-3.5 font-semibold text-ink-soft">{row.from}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <P>Abaixo do Quadro I, o estabelecimento sem SESMT nomeia um empregado como representante, para auxiliar nas ações de prevenção (item 5.4.13); o MEI está dispensado (item 5.4.13.2). Se o estabelecimento é atendido pelo SESMT, é o SESMT quem desempenha as atribuições da CIPA, e a SIPAT é uma delas (item 5.4.13.1).</P>
      <P>Para quem tem só o representante nomeado, a NR-5 não fala da SIPAT. Nada impede que a empresa faça a semana mesmo assim, como parte das ações de prevenção.</P>
    </>,
  },
  {
    id: 'assedio', title: 'O assédio entrou na pauta',
    body: <>
      <P>Desde 20 de março de 2023, a NR-5 pede que a CIPA inclua a prevenção e o combate ao assédio sexual e a outras formas de violência no trabalho nas suas atividades e práticas (item 5.3.1, alínea “j”). A mudança veio da Lei 14.457/2022, aplicada pela Portaria MTP 4.219/2022.</P>
      <P>A NR-1 completa: quem é obrigado a ter CIPA faz, no mínimo a cada 12 meses, ações de capacitação, orientação e sensibilização sobre violência, assédio, igualdade e diversidade, para os empregados de todos os níveis hierárquicos (item 1.4.1.1, alínea “c”). A SIPAT, que já acontece todo ano e chega a todo mundo, é uma boa ocasião para essa ação.</P>
    </>,
  },
  {
    id: 'online', title: 'A SIPAT pode ser online?',
    body: <>
      <P>A NR-5 não diz como a SIPAT deve ser feita: não fixa formato, duração, carga horária nem tema obrigatório. Ela pede que a SIPAT aconteça todo ano, com a programação definida pela CIPA.</P>
      <P>Em outros pontos, a própria NR-5 aceita o remoto: a participação nas reuniões da CIPA pode ser remota (item 5.6.2), e o treinamento dos membros da CIPA pode ser a distância, por inteiro no grau de risco 1 e em parte nos demais (itens 5.7.4.2 e 5.7.4.3).</P>
      <P>Na prática, a CIPA precisa aprovar a programação e conseguir mostrar o que foi feito: quem participou, de quê e quando. Numa SIPAT online, com relatório de participação e certificado para cada pessoa, esse registro fica pronto.</P>
    </>,
  },
  {
    id: 'quando', title: 'Quando fazer e quanto tempo dura',
    body: <P>Uma vez por ano, na data que a CIPA escolher. A norma não fixa a duração: o nome fala em semana, e o mais comum são cinco dias de programação. Na SIPAT Online, cada dia abre com os seus vídeos e jogos, e o conteúdo fica disponível por 30 dias, para quem trabalha em turno ou estava de folga.</P>,
  },
  {
    id: 'como', title: 'Como organizar, passo a passo',
    body: <Points ordered items={[
      <><strong className="text-ink">Programação.</strong> A CIPA define temas, datas e formato e registra a aprovação em ata, como faz com as suas reuniões (NR-5, item 5.6.3).</>,
      <><strong className="text-ink">Temas.</strong> Comece pelos riscos do trabalho de vocês, pelos acidentes e quase acidentes recentes e pelo assédio, que a NR-5 já pede. Depois, saúde e bem-estar.</>,
      <><strong className="text-ink">Divulgação.</strong> Avise com antecedência, envolva as lideranças e use o que engaja: vídeo curto, jogo e ranking entre setores.</>,
      <><strong className="text-ink">Registro.</strong> Guarde a lista de quem participou e os certificados junto com a documentação da CIPA.</>,
      <><strong className="text-ink">Retorno.</strong> Ouça as pessoas e veja quem não participou, para melhorar a próxima.</>,
    ]} />,
  },
  {
    id: 'temas', title: 'Ideias de temas',
    body: <>
      <P>Os assuntos da biblioteca de conteúdos da SIPAT Online:</P>
      <ul aria-label="Assuntos da biblioteca" className="flex flex-wrap gap-2">
        {subjects.map(name => <li key={name} className="rounded-full bg-mint-50 px-3.5 py-2 text-[15px] font-bold text-ink ring-1 ring-mint-100">{name}</li>)}
      </ul>
      <P>Outros temas comuns: uso de EPI, prevenção de incêndios, primeiros socorros e trânsito no trajeto para o trabalho.</P>
    </>,
  },
  {
    id: 'cipa-e-sipat', title: 'CIPA e SIPAT: a diferença',
    body: <P>A CIPA é a comissão, com representantes da empresa e dos empregados, que cuida da prevenção o ano todo. A SIPAT é uma das tarefas dela: a semana anual de prevenção.</P>,
  },
];
