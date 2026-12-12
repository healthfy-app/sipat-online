import andreCamelo from './andre-camelo.webp?no-inline';
import claudioDipolitto from './claudio-dipolitto.webp?no-inline';
import damienDesnos from './damien-desnos.webp?no-inline';
import gerardiPereira from './gerardi-pereira.webp?no-inline';
import giselleFelix from './giselle-felix.webp?no-inline';
import joseManuel from './jose-manuel.webp?no-inline';
import marcioMello from './marcio-mello.webp?no-inline';
import priscillaVogt from './priscilla-vogt.webp?no-inline';
import rafaelPalma from './rafael-palma.webp?no-inline';
import raquelCastro from './raquel-castro.webp?no-inline';
import renataViegas from './renata-viegas.webp?no-inline';
import seleneFranco from './selene-franco.webp?no-inline';
import vaniaMattoso from './vania-mattoso.webp?no-inline';

export interface Speaker { name: string; title: string; photo: string }

/**
 * Who speaks in the videos, each with what they do, as the old site (sipatonline.com.br, "Conheça nossos palestrantes")
 * names them. Each photo is imported, so the build breaks if one goes away, and none is written into the JavaScript.
 */
export const speakers: Speaker[] = [
  { name: 'André Camelo', title: 'Fisioterapeuta · Dr.\u00a0Osteopata', photo: andreCamelo },
  { name: 'Claudio Dipolitto', title: 'PhD. Eng. de Produção', photo: claudioDipolitto },
  { name: 'Damien Desnos', title: 'Instrutor de Mindfulness', photo: damienDesnos },
  { name: 'Gerardi Pereira', title: 'MSc. e Palestrante', photo: gerardiPereira },
  { name: 'Giselle Felix', title: 'Dra. Fisioterapeuta', photo: giselleFelix },
  { name: 'José Manuel', title: 'Consultor e Engenheiro', photo: joseManuel },
  { name: 'Márcio Mello', title: 'Técnico de Segurança do Trabalho', photo: marcioMello },
  { name: 'Priscilla Vogt', title: 'Dra. Nutricionista', photo: priscillaVogt },
  { name: 'Rafael Palma', title: 'Especialista em Ergonomia', photo: rafaelPalma },
  { name: 'Raquel Castro', title: 'Coach Analista', photo: raquelCastro },
  { name: 'Renata Viegas', title: 'Dra. em Psicologia', photo: renataViegas },
  { name: 'Selene Franco', title: 'Dra. em Psicologia', photo: seleneFranco },
  { name: 'Vânia Mattoso', title: 'MSc., ScD. Nutricionista', photo: vaniaMattoso },
];
