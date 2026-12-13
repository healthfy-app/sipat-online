import ball from './ball.webp?no-inline';
import gestamp from './gestamp.webp?no-inline';
import lycra from './lycra.webp?no-inline';
import nuclep from './nuclep.webp?no-inline';
import portonave from './portonave.webp?no-inline';
import sptrans from './sptrans.webp?no-inline';

export interface Client { name: string; logo: string }

/**
 * Some of the clients the old site (sipatonline.com.br, "Conheça alguns dos nossos clientes") shows. Every logo is on a
 * clear canvas of the same size (320x128), each sized by its area so that none looks bigger than the rest. They are
 * imported, so the build breaks if one goes away, and none is written into the JavaScript.
 */
export const clients: Client[] = [
  { name: 'Ball', logo: ball },
  { name: 'Lycra', logo: lycra },
  { name: 'SPTrans', logo: sptrans },
  { name: 'Gestamp', logo: gestamp },
  { name: 'Portonave', logo: portonave },
  { name: 'Nuclep', logo: nuclep },
];
