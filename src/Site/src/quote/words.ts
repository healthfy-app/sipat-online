const units = ['', 'um', 'dois', 'três', 'quatro', 'cinco', 'seis', 'sete', 'oito', 'nove', 'dez', 'onze', 'doze', 'treze', 'quatorze',
  'quinze', 'dezesseis', 'dezessete', 'dezoito', 'dezenove'];
const tens = ['', '', 'vinte', 'trinta', 'quarenta', 'cinquenta', 'sessenta', 'setenta', 'oitenta', 'noventa'];
const hundreds = ['', 'cento', 'duzentos', 'trezentos', 'quatrocentos', 'quinhentos', 'seiscentos', 'setecentos', 'oitocentos', 'novecentos'];

/** 1 to 999 in words: 186 → "cento e oitenta e seis", 100 → "cem". */
function belowThousand(value: number): string {
  if (value === 100) return 'cem';
  const rest = value % 100;
  const parts = [hundreds[Math.floor(value / 100)]];
  if (rest < 20) parts.push(units[rest]);
  else parts.push(tens[Math.floor(rest / 10)], units[rest % 10]);
  return parts.filter(Boolean).join(' e ');
}

/**
 * Whole reais in words, as a quote for a purchasing department writes the total: 6060 → "seis mil e sessenta reais",
 * 1186 → "mil cento e oitenta e seis reais". "E" joins the thousands to what follows when that is below a hundred or a
 * round hundred (mil e sessenta, dois mil e quinhentos). Up to 999.999; above it, nothing.
 */
export function inWords(value: number): string {
  if (!Number.isInteger(value) || value < 1 || value > 999_999) return '';
  const thousands = Math.floor(value / 1000);
  const rest = value % 1000;
  const head = thousands === 0 ? '' : thousands === 1 ? 'mil' : `${belowThousand(thousands)} mil`;
  const tail = rest === 0 ? '' : belowThousand(rest);
  const joint = head && tail ? (rest < 100 || rest % 100 === 0 ? ' e ' : ' ') : '';
  return `${head}${joint}${tail} ${value === 1 ? 'real' : 'reais'}`;
}
