import andorinha from './andorinha.webp?no-inline';
import ball from './ball.webp?no-inline';
import centroflora from './centroflora.webp?no-inline';
import cgg from './cgg.webp?no-inline';
import damare from './damare.webp?no-inline';
import disbral from './disbral.webp?no-inline';
import fertion from './fertion.webp?no-inline';
import gaucha from './gaucha.webp?no-inline';
import gestamp from './gestamp.webp?no-inline';
import ilha from './ilha.webp?no-inline';
import leal from './leal.webp?no-inline';
import lycra from './lycra.webp?no-inline';
import marquise from './marquise.webp?no-inline';
import nordson from './nordson.webp?no-inline';
import nuclep from './nuclep.webp?no-inline';
import pasquini from './pasquini.webp?no-inline';
import portonave from './portonave.webp?no-inline';
import silvestre from './silvestre.webp?no-inline';
import sptrans from './sptrans.webp?no-inline';
import tecnosulfur from './tecnosulfur.webp?no-inline';
import transul from './transul.webp?no-inline';
import valmet from './valmet.webp?no-inline';
import vetnil from './vetnil.webp?no-inline';
import vitapart from './vitapart.webp?no-inline';

export interface Client { name: string; logo: string }

/**
 * Some of the clients, as the old site (sipatonline.com.br, "Conheça alguns dos nossos clientes") shows them. Every
 * logo is on a clear canvas of the same size (320x128), each sized by its area so that none looks bigger than the rest;
 * the order mixes the wide ones with the square ones. They are imported, so the build breaks if one goes away, and
 * none is written into the JavaScript.
 */
export const clients: Client[] = [
  { name: 'Nordson', logo: nordson }, { name: 'Ball', logo: ball }, { name: 'Gestamp', logo: gestamp }, { name: 'Lycra', logo: lycra },
  { name: 'Valmet', logo: valmet }, { name: 'Portonave', logo: portonave }, { name: 'SPTrans', logo: sptrans }, { name: 'CGG', logo: cgg },
  { name: 'Nuclep', logo: nuclep }, { name: 'Vetnil', logo: vetnil }, { name: 'Grupo Centroflora', logo: centroflora }, { name: 'Grupo Marquise', logo: marquise },
  { name: 'Damare', logo: damare }, { name: 'Leal Embalagens de Papel', logo: leal }, { name: 'Transul', logo: transul }, { name: 'Tecnosulfur', logo: tecnosulfur },
  { name: 'Rede Adventista Silvestre de Saúde', logo: silvestre }, { name: 'Ilha Hospital e Maternidade', logo: ilha }, { name: 'Vitapart', logo: vitapart }, { name: 'Instituto Pasquini', logo: pasquini },
  { name: 'Fertion', logo: fertion }, { name: 'Andorinha Farma', logo: andorinha }, { name: 'Grupo Disbral', logo: disbral }, { name: 'Gaúcha', logo: gaucha },
];

/** The ones the strip under the top of the page shows, a few of them; the whole wall is at the end. */
export const stripClients = ['Ball', 'Lycra', 'SPTrans', 'Gestamp', 'Portonave', 'Nuclep'].flatMap(name => clients.filter(client => client.name === name));
