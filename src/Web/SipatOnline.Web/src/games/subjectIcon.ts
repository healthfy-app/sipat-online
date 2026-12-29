import {
  Apple, Banknote, Bike, BriefcaseMedical, Brain, Bug, Car, Cigarette, ClipboardCheck, Cog, DoorOpen, Droplets, Dumbbell, Ear, Eye, FireExtinguisher, Flame,
  FlaskConical, Footprints, Forklift, Glasses, Hand, HardHat, HeartHandshake, HeartPulse, KeyRound, Lock, Moon, Newspaper, Package, PersonStanding, Pill,
  Recycle, Siren, Smartphone, StairsArrowUpRight, Sun, Syringe, TrafficCone, TriangleAlert, Truck, Users, Wind, Wine, Wrench, Zap, type LucideIcon,
} from 'lucide-react';

/** The subjects of a SIPAT, by the words that tell them. What protects comes before what it protects from, and the most exact words first. */
const subjects: [RegExp, LucideIcon][] = [
  [/capacete|\bcabeca|cranio/, HardHat],
  [/oculos|viseira|protetor facial/, Glasses],
  [/\bolhos?\b|visao|enxerga/, Eye],
  [/\bluvas?\b|\bmaos?\b|\bdedos?\b/, Hand],
  [/\bbotas?\b|botina|calcado|sapato|\bpes?\b/, Footprints],
  [/auricular|abafador|ouvido|audicao|ruido|barulho/, Ear],
  [/extintor/, FireExtinguisher],
  [/fogo|incendio|chamas?\b|faisca|queimadura/, Flame],
  [/mascara|respirador|pulmao|pulmoes|respira|poeira|\bgas(es)?\b|fumaca|vapor/, Wind],
  [/empilhadeira|paleteira/, Forklift],
  [/altura|andaime|telhado|escada|\bqueda|talabarte|trava-quedas|cinto de seguranca|cinturao/, StairsArrowUpRight],
  [/bloqueio|cadeado|bloquear|trancar/, Lock],
  [/eletric|choque|alta tensao|energizad|tomada|\bfios?\b/, Zap],
  [/quimic|\bacido|solvente|toxic/, FlaskConical],
  [/maquina|prensa|engrenagem|esteira/, Cog],
  [/ferramenta|martelo|furadeira|\bchave de/, Wrench],
  [/celular|telefone|mensagem/, Smartphone],
  [/caminhao|caminhoes/, Truck],
  [/\bmotos?\b|motocicl|motoboy|bicicleta|ciclista/, Bike],
  [/transito|volante|\bdirig|\bcarros?\b|motorista|velocidade/, Car],
  [/alcool|bebida|embriag|cerveja/, Wine],
  [/cigarro|tabaco|\bfumar|fumante/, Cigarette],
  [/droga|remedio|medicamento|comprimido/, Pill],
  [/\bsono\b|dormir|descans|cansac|fadiga/, Moon],
  [/\bagua\b|hidrat/, Droplets],
  [/aliment|comida|fruta|verdura|refeicao|almoc|nutric/, Apple],
  [/coracao|hipertens|pressao alta|infarto|cardiac/, HeartPulse],
  [/\bmente\b|mental|estresse|ansiedade|depress|burnout|emocion/, Brain],
  [/exercicio|ginastica|caminhada|along|atividade fisica/, Dumbbell],
  [/postura|coluna|\bcostas\b|lombar|ergonom|sentad|cadeira/, PersonStanding],
  [/\bpapel|papelao|jornal/, Newspaper],
  [/recicl|residuo|coleta|\blixo|lixeira|plastico|vidro|metal\b|organico/, Recycle],
  [/assedio|respeit|violencia|discrimin/, HeartHandshake],
  [/dengue|mosquito|inseto/, Bug],
  [/vacina|\bhiv\b|\bists?\b|doenca|virus/, Syringe],
  [/primeiros socorros|ferid|curativo|socorr/, BriefcaseMedical],
  [/emergencia|saida|rota de fuga|evacua/, DoorOpen],
  [/brigada|alarme|sirene/, Siren],
  [/senha|phishing|e-mail|dados pessoais|lgpd/, KeyRound],
  [/dinheiro|financeir|divida|poupan/, Banknote],
  [/\bsol\b|calor|insolacao/, Sun],
  [/\bcaixas?\b|\bcargas?\b|\bpeso\b/, Package],
  [/\bplacas?\b|sinaliz|\bcones?\b|isolar|isolament/, TrafficCone],
  [/checklist|procedimento|\bnorma|\bregra|\bcipa\b|\bnr[- ]?\d/, ClipboardCheck],
  [/colega|equipe|encarregado|lider/, Users],
  [/risco|perigo|cuidado|atencao|acidente/, TriangleAlert],
];

/** The drawing of what a card is about, read from its words; `fallback` when none of them says. */
export function subjectIcon(text: string, fallback: LucideIcon): LucideIcon {
  const words = text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
  return subjects.find(([told]) => told.test(words))?.[1] ?? fallback;
}
