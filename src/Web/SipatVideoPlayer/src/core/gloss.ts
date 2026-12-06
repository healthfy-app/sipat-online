/**
 * Making a sentence the avatar can sign out of plain Portuguese words. The dictionary has a sign for a word in one
 * form only (FAZER, not FEITA; PESSOA, not PESSOAS), and a word with no sign is spelled letter by letter, which takes
 * the avatar far longer than the sentence lasts. So each word without a sign gives way to the form the dictionary
 * has, and the little words Libras does not sign at all (articles, prepositions, the verb "to be") are left out.
 * It is not a translation: the order of the words stays the Portuguese one.
 */

/** Words Libras leaves out: articles, prepositions with and without article, and the forms of "ser". */
const unsigned = new Set((
  'O A OS AS UM UMA UNS UMAS DE DA DO DAS DOS DUM DUMA EM NA NO NAS NOS NUM NUMA POR PELO PELA PELOS PELAS ' +
  'AO AOS À ÀS E SOU É SÃO SOMOS ERA ERAM SEJA SEJAM'
).split(' '));

/** Verbs whose forms no rule reaches, each with the name of its sign. */
const irregular: Record<string, string> = {};
for (const [verb, forms] of Object.entries({
  ESTAR: 'ESTOU ESTÁ ESTAMOS ESTÃO ESTAVA ESTAVAM ESTEVE ESTEJA',
  TER: 'TENHO TEM TÊM TEMOS TINHA TINHAM TEVE TIVERAM TENHA HÁ HAVIA',
  IR: 'VOU VAI VAMOS VÃO FUI FOI FORAM',
  FAZER: 'FAÇO FAZ FAZEM FEZ FIZ FIZERAM FEITO FEITA FEITOS FEITAS FAÇA',
  PODER: 'POSSO PODE PODEM PÔDE PUDE POSSA POSSAM',
  QUERER: 'QUERO QUER QUEREM QUIS QUEIRA',
  DIZER: 'DIGO DIZ DIZEM DISSE DISSERAM DITO DITA DIGA',
  VER: 'VEJO VÊ VEEM VIU VI VIRAM VISTO VISTA VEJA',
  SABER: 'SEI SABE SABEM SOUBE SAIBA',
  DAR: 'DOU DÁ DÃO DEU DEI DERAM DÊ',
  VIR: 'VENHO VEM VÊM VEIO VIERAM VENHA',
  TRAZER: 'TRAGO TRAZ TRAZEM TROUXE TROUXERAM',
  COLOCAR: 'PONHO PÕE PÕEM PÔS POSTO POSTA',
  BOM: 'BOA BONS BOAS', MAU: 'MÁ MAUS MÁS', MELHOR: 'MELHORES', MAIOR: 'MAIORES', MENOR: 'MENORES',
})) for (const form of forms.split(' ')) irregular[form] = verb;

/** An ending, and what may stand in its place: names and adjectives first (number, gender), then the verb's infinitive. */
const endings: Array<[string, string[]]> = [
  ['ÕES', ['ÃO']], ['ÃES', ['ÃO']], ['AIS', ['AL']], ['ÉIS', ['EL']], ['EIS', ['EL']], ['ÓIS', ['OL']], ['NS', ['M']],
  ['MENTE', ['', 'O']],
  ['ANDO', ['AR']], ['ENDO', ['ER']], ['INDO', ['IR']],
  ['ARAM', ['AR']], ['ERAM', ['ER']], ['IRAM', ['IR']],
  ['AVAM', ['AR']], ['AVA', ['AR']], ['IAM', ['ER', 'IR']],
  ['ADOS', ['AR', 'ADO']], ['ADAS', ['AR', 'ADO']], ['ADO', ['AR']], ['ADA', ['AR', 'ADO']],
  ['IDOS', ['ER', 'IR', 'IDO']], ['IDAS', ['ER', 'IR', 'IDO']], ['IDO', ['ER', 'IR']], ['IDA', ['ER', 'IR', 'IDO']],
  ['AMOS', ['AR']], ['EMOS', ['ER', 'AR']], ['IMOS', ['IR']],
  ['ARÁ', ['AR']], ['ERÁ', ['ER']], ['IRÁ', ['IR']], ['ARÃO', ['AR']], ['ERÃO', ['ER']], ['IRÃO', ['IR']],
  ['OU', ['AR']], ['EU', ['ER']], ['IU', ['IR']], ['EI', ['AR']],
  ['ES', ['', 'E', 'ER']], ['AS', ['A', 'O', 'AR']], ['OS', ['O']],
  ['AM', ['AR']], ['EM', ['ER', 'IR', 'AR']],
  ['S', ['']], ['A', ['O', 'AR']], ['O', ['AR', 'ER', 'IR']], ['E', ['ER', 'IR', 'AR']], ['IA', ['ER', 'IR']],
];

const word = /^[A-ZÁÀÂÃÉÊÍÓÔÕÚÜÇ]+$/;

/** The sign for one word: itself when it has one, else the form the dictionary has; '' for a word Libras leaves out. */
export function signFor(name: string, has: (name: string) => boolean): string {
  if (!word.test(name)) return name;
  if (unsigned.has(name)) return '';
  if (has(name)) return name;
  const verb = irregular[name];
  if (verb && has(verb)) return verb;
  for (const [ending, others] of endings) {
    if (!name.endsWith(ending) || name.length - ending.length < 2) continue;
    const stem = name.slice(0, name.length - ending.length);
    for (const other of others) if (has(stem + other)) return stem + other;
  }
  return name;
}

/** A sentence, word by word, as the signs the dictionary has. A sentence left with nothing keeps what it had. */
export function refineGloss(text: string, has: (name: string) => boolean): string {
  const signs = text.split(' ').map(name => signFor(name, has)).filter(Boolean);
  return signs.length > 0 ? signs.join(' ') : text;
}
