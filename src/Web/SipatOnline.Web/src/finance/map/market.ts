// Made by scripts/market-required.mjs: do not edit by hand. The IBGE's count of business establishments by size, state by
// state (Cadastro Central de Empresas, SIDRA table 9529, "unidades locais", "entidades empresariais", year 2024), and
// how many of them the NR-5 obliges to keep a CIPA, by the risk grade the NR-4 gives each activity. The addresses of
// the queries are in sources.json. The IBGE publishes a new year once a year: run the script again.

/** The year the numbers are of. */
export const marketYear = 2024;

/** One state's market. Small has 20 to 99 people at work, medium 100 to 499. */
export interface StateMarket {
  small: number; medium: number;
  /** The ones the NR-5 obliges to keep a CIPA: grades 3 and 4 from 20 people, grade 2 from 50, grade 1 from 100. */
  obliged: { small: number; medium: number };
  /** The three activities with the most obliged establishments. */
  top: { name: string; count: number }[];
}

export const market: Record<string, StateMarket> = {
  AC: { small: 594, medium: 101, obliged: { small: 275, medium: 101 }, top: [{ name: "Comércio varejista", count: 63 }, { name: "Produtos alimentícios", count: 39 }, { name: "Comércio por atacado", count: 29 }] },
  AL: { small: 2520, medium: 352, obliged: { small: 1090, medium: 352 }, top: [{ name: "Comércio varejista", count: 166 }, { name: "Transporte terrestre", count: 120 }, { name: "Comércio por atacado", count: 104 }] },
  AM: { small: 2905, medium: 630, obliged: { small: 1360, medium: 630 }, top: [{ name: "Comércio varejista", count: 266 }, { name: "Transporte terrestre", count: 157 }, { name: "Serviços para edifícios e atividades paisagísticas", count: 126 }] },
  AP: { small: 576, medium: 101, obliged: { small: 266, medium: 101 }, top: [{ name: "Comércio varejista", count: 46 }, { name: "Construção de edifícios", count: 34 }, { name: "Comércio por atacado", count: 23 }] },
  BA: { small: 11349, medium: 1551, obliged: { small: 5412, medium: 1551 }, top: [{ name: "Transporte terrestre", count: 725 }, { name: "Atividades de atenção à saúde humana", count: 556 }, { name: "Comércio varejista", count: 546 }] },
  CE: { small: 8019, medium: 1196, obliged: { small: 3591, medium: 1196 }, top: [{ name: "Comércio varejista", count: 568 }, { name: "Comércio por atacado", count: 310 }, { name: "Produtos alimentícios", count: 309 }] },
  DF: { small: 4633, medium: 719, obliged: { small: 1938, medium: 719 }, top: [{ name: "Comércio varejista", count: 336 }, { name: "Atividades de atenção à saúde humana", count: 277 }, { name: "Comércio por atacado", count: 195 }] },
  ES: { small: 5447, medium: 847, obliged: { small: 2811, medium: 847 }, top: [{ name: "Transporte terrestre", count: 420 }, { name: "Comércio varejista", count: 349 }, { name: "Comércio por atacado", count: 320 }] },
  GO: { small: 9029, medium: 1142, obliged: { small: 4283, medium: 1142 }, top: [{ name: "Transporte terrestre", count: 543 }, { name: "Produtos alimentícios", count: 397 }, { name: "Comércio varejista", count: 397 }] },
  MA: { small: 3539, medium: 524, obliged: { small: 1651, medium: 524 }, top: [{ name: "Comércio varejista", count: 242 }, { name: "Comércio por atacado", count: 215 }, { name: "Transporte terrestre", count: 190 }] },
  MG: { small: 26912, medium: 4131, obliged: { small: 13489, medium: 4131 }, top: [{ name: "Comércio varejista", count: 1869 }, { name: "Transporte terrestre", count: 1841 }, { name: "Produtos alimentícios", count: 1324 }] },
  MS: { small: 3673, medium: 471, obliged: { small: 1774, medium: 471 }, top: [{ name: "Transporte terrestre", count: 260 }, { name: "Comércio varejista", count: 223 }, { name: "Agricultura, pecuária e serviços relacionados", count: 182 }] },
  MT: { small: 5681, medium: 735, obliged: { small: 2965, medium: 735 }, top: [{ name: "Transporte terrestre", count: 434 }, { name: "Comércio varejista", count: 397 }, { name: "Agricultura, pecuária e serviços relacionados", count: 386 }] },
  PA: { small: 5532, medium: 831, obliged: { small: 2636, medium: 831 }, top: [{ name: "Comércio varejista", count: 325 }, { name: "Transporte terrestre", count: 268 }, { name: "Comércio por atacado", count: 245 }] },
  PB: { small: 2969, medium: 407, obliged: { small: 1323, medium: 407 }, top: [{ name: "Comércio varejista", count: 158 }, { name: "Comércio por atacado", count: 151 }, { name: "Construção de edifícios", count: 125 }] },
  PE: { small: 8543, medium: 1263, obliged: { small: 3899, medium: 1263 }, top: [{ name: "Comércio varejista", count: 536 }, { name: "Transporte terrestre", count: 442 }, { name: "Comércio por atacado", count: 347 }] },
  PI: { small: 2177, medium: 303, obliged: { small: 1021, medium: 303 }, top: [{ name: "Comércio varejista", count: 147 }, { name: "Produtos alimentícios", count: 131 }, { name: "Atividades de atenção à saúde humana", count: 104 }] },
  PR: { small: 19257, medium: 2899, obliged: { small: 10116, medium: 2899 }, top: [{ name: "Transporte terrestre", count: 1344 }, { name: "Comércio varejista", count: 1280 }, { name: "Comércio por atacado", count: 1040 }] },
  RJ: { small: 22981, medium: 3278, obliged: { small: 9092, medium: 3278 }, top: [{ name: "Comércio varejista", count: 1766 }, { name: "Transporte terrestre", count: 1031 }, { name: "Atividades de atenção à saúde humana", count: 884 }] },
  RN: { small: 3281, medium: 432, obliged: { small: 1516, medium: 432 }, top: [{ name: "Comércio varejista", count: 192 }, { name: "Produtos alimentícios", count: 132 }, { name: "Comércio por atacado", count: 131 }] },
  RO: { small: 1771, medium: 239, obliged: { small: 816, medium: 239 }, top: [{ name: "Comércio varejista", count: 127 }, { name: "Transporte terrestre", count: 112 }, { name: "Produtos alimentícios", count: 96 }] },
  RR: { small: 530, medium: 68, obliged: { small: 224, medium: 68 }, top: [{ name: "Comércio varejista", count: 53 }, { name: "Comércio por atacado", count: 28 }, { name: "Atividades de atenção à saúde humana", count: 25 }] },
  RS: { small: 16794, medium: 2497, obliged: { small: 9377, medium: 2497 }, top: [{ name: "Comércio varejista", count: 1205 }, { name: "Transporte terrestre", count: 1119 }, { name: "Produtos alimentícios", count: 821 }] },
  SC: { small: 15800, medium: 2406, obliged: { small: 9193, medium: 2406 }, top: [{ name: "Transporte terrestre", count: 1146 }, { name: "Comércio varejista", count: 1117 }, { name: "Comércio por atacado", count: 772 }] },
  SE: { small: 1977, medium: 271, obliged: { small: 922, medium: 271 }, top: [{ name: "Comércio varejista", count: 130 }, { name: "Atividades de atenção à saúde humana", count: 98 }, { name: "Transporte terrestre", count: 87 }] },
  SP: { small: 79352, medium: 13117, obliged: { small: 38603, medium: 13117 }, top: [{ name: "Comércio varejista", count: 4618 }, { name: "Transporte terrestre", count: 4071 }, { name: "Comércio por atacado", count: 4027 }] },
  TO: { small: 1468, medium: 169, obliged: { small: 695, medium: 169 }, top: [{ name: "Comércio varejista", count: 124 }, { name: "Agricultura, pecuária e serviços relacionados", count: 85 }, { name: "Comércio por atacado", count: 78 }] },
};
