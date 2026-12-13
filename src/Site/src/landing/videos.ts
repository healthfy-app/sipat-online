/**
 * Real videos of the library, with their own titles and lengths. Each picture is a frame chosen by hand from the middle of
 * the video (never the opening, which is a logo on white), cut closer to the people and in its own colours.
 *
 * Each video belongs to one part of the page, so that no picture is seen twice: one that is already in a list below does
 * not go into another.
 */
export interface LibraryVideo { title: string; subject: string; cover: string; minutes: number }

const video = (title: string, subject: string, picture: string, minutes: number): LibraryVideo =>
  ({ title, subject, cover: `/videos/${picture}.webp`, minutes });

/** The two columns that rise in "Conteúdos". Neighbours differ in subject and in colour. */
export const shelf: [LibraryVideo[], LibraryVideo[]] = [
  [
    video('Riscos, acidentes e as atitudes seguras', 'Segurança no trabalho', 'riscos-acidentes', 6),
    video('Sucos verdes', 'Alimentação', 'sucos-verdes', 12),
    video('Inteligência emocional', 'Saúde mental', 'inteligencia-emocional', 7),
    video('A água e a vida', 'Meio ambiente', 'agua-e-vida', 4),
    video('Sustentabilidade na saúde e segurança', 'Comportamento seguro', 'sustentabilidade-sst', 4),
  ],
  [
    video('Eficiência energética', 'Meio ambiente', 'eficiencia-energetica', 5),
    video('Dependência digital', 'Saúde mental', 'dependencia-digital', 7),
    video('Assédio e uso de drogas', 'Assédio moral e sexual', 'assedio', 5),
    video('Gestão de resíduos e economia circular', 'Meio ambiente', 'gestao-de-residuos', 5),
  ],
];

/** The videos of the week that fills itself in "Montagem simplificada", Monday to Friday. */
export const weekVideos: LibraryVideo[] = [
  video('O que é a CIPA e a NR5', 'Segurança no trabalho', 'cipa', 4),
  video('Muitas horas sentado no trabalho', 'Ergonomia', 'muitas-horas-sentado', 3),
  video('Trabalho e gratidão', 'Saúde mental', 'trabalho-e-gratidao', 3),
  video('Atenção plena e alimentação', 'Alimentação', 'atencao-plena', 3),
  video('Empatia e trabalho em equipe', 'Hábitos de vida', 'trabalho-em-equipe', 5),
];
