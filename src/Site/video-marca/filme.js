/*
 * O filme da marca SIPAT Online.
 *
 * Tudo o que aparece é função do tempo: `window.__quadro(t)` desenha o instante t (em segundos) e nada anda sozinho,
 * então cada quadro sai igual toda vez que é pedido. É isso que deixa o render.mjs fotografar quadro a quadro.
 *
 * O roteiro, em quatro tempos:
 *   1. um ponto (o sinal de "no ar") vira a linha de onde as letras sobem, fora de ordem;
 *   2. o anagrama se resolve em SIPAT;
 *   3. cada letra abre a sua palavra: Semana Interna de Prevenção de Acidentes do Trabalho;
 *   4. as letras voltam, viram o nome "SIPAT Online" e o ponto vira o miolo da engrenagem.
 */
(async function () {
  const L = 1920, A = 1080;
  const cena = document.getElementById('cena'), janela = document.getElementById('janela'), palco = document.getElementById('palco');
  const pega = id => document.getElementById(id);
  const cria = (tag, classe, pai, texto) => { const el = document.createElement(tag); if (classe) el.className = classe; if (texto != null) el.textContent = texto; (pai || cena).appendChild(el); return el; };

  await Promise.all(["800 288px 'Schibsted Grotesk'", "600 118px 'Schibsted Grotesk'", "600 26px 'Plus Jakarta Sans'", "800 26px 'Plus Jakarta Sans'"]
    .map(fonte => document.fonts.load(fonte, 'SIPAT Online Prevenção')));
  await document.fonts.ready;

  // ---------------------------------------------------------------------------------------------- medidas

  /** Onde cai cada sinal de um texto quando o navegador o compõe inteiro, com o ajuste entre pares de letras. */
  function medir(texto, classe, estilo = '') {
    const el = cria('span', 'texto ' + classe, cena, texto);
    el.style.cssText = 'visibility:hidden;' + estilo;
    const no = el.firstChild, faixa = document.createRange(), caixa = el.getBoundingClientRect();
    const sinais = [...texto].map((sinal, i) => {
      faixa.setStart(no, i); faixa.setEnd(no, i + 1);
      const r = faixa.getBoundingClientRect();
      return { sinal, x: r.left - caixa.left, largura: r.width };
    });
    el.remove();
    return { largura: caixa.width, sinais };
  }
  /** A distância do topo da caixa de uma linha até a linha de base das letras. */
  function linhaDeBase(classe) {
    const el = cria('span', 'texto ' + classe);
    el.style.visibility = 'hidden';
    el.innerHTML = 'H<i style="display:inline-block;width:1px;height:1px"></i>';
    const base = el.lastChild.getBoundingClientRect().bottom - el.getBoundingClientRect().top;
    el.remove();
    return base;
  }
  function alturaDaMaiuscula(fonte) { const c = document.createElement('canvas').getContext('2d'); c.font = fonte; return c.measureText('H').actualBoundingBoxAscent; }

  const CORPO = 288, CORPO_FILA = 118, CORPO_NOME = 140;
  const baseLetra = linhaDeBase('letra'), baseFila = linhaDeBase('fila'), baseNome = linhaDeBase('nome');
  const altaLetra = alturaDaMaiuscula("800 288px 'Schibsted Grotesk'"), altaFila = altaLetra * CORPO_FILA / CORPO, altaNome = altaLetra * CORPO_NOME / CORPO;

  const SIGLA = ['S', 'I', 'P', 'A', 'T'];
  const larguraDaLetra = SIGLA.map(sinal => medir(sinal, 'letra').largura);

  // tempo 1 e 2: cinco casas iguais sobre a linha; as letras começam em "A T S P I"
  const CASA = 214, xCasas = (L - CASA * 5) / 2;
  const yBaseGrande = Math.round(A / 2 + altaLetra / 2) - 16, yLinha = yBaseGrande + 30;
  const centroDaCasa = casa => xCasas + CASA * (casa + 0.5);
  const xNaCasa = (letra, casa) => centroDaCasa(casa) - larguraDaLetra[letra] / 2;
  const CASA_INICIAL = [2, 4, 3, 0, 1];
  const junto = medir('SIPAT', 'letra', 'letter-spacing:-0.035em');
  const xJunto = (L - junto.largura - 0.035 * CORPO) / 2;

  // tempo 3: a sigla em coluna
  const FILAS = [['Semana', ''], ['Interna', 'de'], ['Prevenção', 'de'], ['Acidentes', 'do'], ['Trabalho', '']];
  const PASSO = 150, yFila = fila => Math.round(A / 2 - (4 * PASSO + altaFila) / 2 + altaFila) + fila * PASSO;
  const medidasDasFilas = FILAS.map(([palavra, liga]) => {
    const m = medir(palavra, 'fila', 'letter-spacing:-0.03em');
    const xLiga = m.largura + 0.27 * CORPO_FILA;
    return { ...m, liga, xLiga, total: liga ? xLiga + medir(liga, 'liga', 'letter-spacing:-0.03em').largura : m.largura };
  });
  const xColuna = Math.round((L - Math.max(...medidasDasFilas.map(m => m.total))) / 2) + 36;
  const xGuia = xColuna - 48, yTopoDaGuia = yFila(0) - altaFila - 12, yFimDaGuia = yFila(4) + 12;
  const yMeioDaFila = fila => yFila(fila) - altaFila / 2;

  // tempo 4: a marca como no cabeçalho do site (engrenagem de 2,1 corpos, vão de 0,48)
  const nome = medir('SIPAT Online', 'nome', 'letter-spacing:-0.02em');
  const MARCA = 2.1 * CORPO_NOME, VAO = 0.48 * CORPO_NOME;
  const xMarca = (L - (MARCA + VAO + nome.largura)) / 2, yCentro = 486;
  const xNome = xMarca + MARCA + VAO, yBaseNome = Math.round(yCentro + altaNome / 2);
  const yAssinatura = yCentro + MARCA / 2 + 74;

  // ---------------------------------------------------------------------------------------------- peças

  const cantos = [[0, 0], [1, 0], [0, 1], [1, 1]].map(([direita, baixo]) => {
    const canto = cria('div', 'canto');
    canto.style[direita ? 'right' : 'left'] = '84px'; canto.style[baixo ? 'bottom' : 'top'] = '84px';
    canto.style[direita ? 'borderRightWidth' : 'borderLeftWidth'] = '1.5px'; canto.style[baixo ? 'borderBottomWidth' : 'borderTopWidth'] = '1.5px';
    return canto;
  });

  janela.style.bottom = 'auto'; janela.style.height = (yLinha - 1) + 'px'; janela.style.overflow = 'hidden';
  const letras = SIGLA.map((sinal, i) => {
    const el = cria('span', 'texto letra', janela);
    const largura = Math.ceil(larguraDaLetra[i]), sobra = 14, caixa = `x="${-sobra}" y="${-sobra}" width="${largura + sobra * 2}" height="${CORPO + sobra * 2}"`;
    // o contorno é um traço largo com a metade de dentro escondida: sobra só a linha de fora, sem as emendas do desenho da fonte
    el.innerHTML = `<svg class="contorno" width="${largura}" height="${CORPO}"><defs><mask id="fora-${i}" maskUnits="userSpaceOnUse" ${caixa}>` +
      `<rect ${caixa} fill="#fff"/><text y="${baseLetra}" fill="#000">${sinal}</text></mask></defs>` +
      `<text class="fundo" y="${baseLetra}">${sinal}</text><text class="fio" y="${baseLetra}" mask="url(#fora-${i})">${sinal}</text></svg><span class="cheia">${sinal}</span>`;
    gsap.set(el, { transformOrigin: `0px ${baseLetra}px`, x: xNaCasa(i, CASA_INICIAL[i]), y: yBaseGrande - baseLetra + 330 });
    gsap.set(el.lastChild, { clipPath: 'inset(100% 0% 0% 0%)' });
    return el;
  });

  const casas = [0, 1, 2, 3, 4].map(casa => {
    const el = cria('span', 'texto casa', cena, '0' + (casa + 1));
    gsap.set(el, { xPercent: -50, x: centroDaCasa(casa) + 1.5, y: yLinha + 30 });
    return el;
  });

  const avanco = {};
  const avancoDe = sinal => avanco[sinal] ??= medir(sinal, 'fila').largura;
  const filas = medidasDasFilas.map((m, f) => {
    const el = cria('div', 'texto fila');
    gsap.set(el, { x: xColuna, y: yFila(f) - baseFila });
    const sinais = m.sinais.slice(1).map(({ sinal, x }) => {
      const span = cria('span', 'sinal', el, sinal);
      span.style.left = x + 'px';
      return { el: span, sinal, x, avanco: avancoDe(sinal), mostra: null };
    });
    let liga = null;
    if (m.liga) { liga = cria('span', 'texto liga', el, m.liga); liga.style.letterSpacing = '-0.03em'; gsap.set(liga, { x: m.xLiga - 14 }); }
    const indice = cria('span', 'texto casa', cena, '0' + (f + 1));
    gsap.set(indice, { xPercent: -100, x: xGuia - 22, y: yMeioDaFila(f) - 7 });
    return { el, sinais, liga, indice, xLiga: m.xLiga, estado: { p: 0 }, semente: f * 17 + 3 };
  });

  // "Online" sobe de trás da linha de base, como os títulos do site
  const mascara = cria('div', 'mascara');
  const primeiro = nome.sinais[6].x, folga = 12;
  Object.assign(mascara.style, { left: (xNome + primeiro - folga) + 'px', top: (yBaseNome - baseNome) + 'px', width: (nome.largura - primeiro + folga * 3) + 'px', height: (baseNome + 5) + 'px' });
  const linhaDoNome = cria('div', 'texto nome', mascara);
  const online = nome.sinais.slice(6).map(({ sinal, x }) => {
    const span = cria('span', 'sinal', linhaDoNome, sinal);
    span.style.left = (x - primeiro + folga) + 'px';
    gsap.set(span, { y: CORPO_NOME });
    return span;
  });

  const assinatura = cria('div', 'texto');
  assinatura.id = 'assinatura';
  assinatura.innerHTML = '<b>S</b>emana <b>I</b>nterna de <b>P</b>revenção de <b>A</b>cidentes do <b>T</b>rabalho';
  Object.assign(assinatura.style, { width: L + 'px', textAlign: 'center', top: yAssinatura + 'px', paddingLeft: '0.24em' });
  gsap.set(assinatura, { letterSpacing: '0.4em' });

  const marca = pega('marca');
  Object.assign(marca.style, { left: xMarca + 'px', top: (yCentro - MARCA / 2) + 'px', width: MARCA + 'px', height: MARCA + 'px' });
  const dentes = [0, 1, 2, 3, 4, 5, 6, 7].map(() => {
    const el = document.createElementNS('http://www.w3.org/2000/svg', 'path');
    pega('aparece').appendChild(el);
    return { el, v: 0 };
  });
  const M = { disco: 0, cor: 0, cruzV: 0, cruzH: 0, corpo: 0, giro: -150, lento: 0, escala: 0.9 };
  const pontoNaMarca = 9 / (MARCA / 48);

  gsap.set('#brilho', { xPercent: -50, yPercent: -50, x: L / 2, y: yCentro + 30 });
  gsap.set('#ponto', { xPercent: -50, yPercent: -50, x: L / 2, y: A / 2, scale: 0 });
  gsap.set('#anel', { xPercent: -50, yPercent: -50, x: L / 2, y: A / 2 });
  gsap.set('#linha', { x: xCasas, y: yLinha });

  // ---------------------------------------------------------------------------------------------- roteiro

  gsap.config({ force3D: false });
  const tl = gsap.timeline({ paused: true });
  const SAI = 'power4.out', VAI = 'power4.inOut', SUAVE = 'power3.inOut';

  // 1 · o sinal
  tl.to(cantos, { opacity: 1, duration: 0.9, ease: 'power2.out', stagger: 0.06 }, 0.25);
  tl.to('#ponto', { scale: 1, duration: 0.6, ease: 'back.out(2.4)' }, 0.15);
  tl.set('#anel', { opacity: 0.7 }, 0.27);
  tl.to('#anel', { scale: 6.5, opacity: 0, duration: 1.0, ease: 'power3.out' }, 0.27);
  tl.to('#ponto', { x: xCasas, y: yLinha, duration: 0.6, ease: SUAVE }, 0.7);
  tl.to('#linha', { width: CASA * 5, duration: 0.9, ease: 'expo.out' }, 1.2);
  casas.forEach((el, casa) => tl.to(el, { opacity: 0.6, y: yLinha + 22, duration: 0.5, ease: SAI }, 1.28 + casa * 0.08));
  letras.forEach((el, i) => tl.to(el, { y: yBaseGrande - baseLetra, duration: 0.85, ease: 'expo.out' }, 1.28 + CASA_INICIAL[i] * 0.085));
  tl.set(janela, { overflow: 'visible' }, 2.48);

  // 2 · o anagrama se resolve: quem vai para a direita passa pela frente, quem vai para a esquerda passa por trás
  const tAnagrama = 2.5, ESPERA = [0.03, 0.09, 0.12, 0, 0.06];
  letras.forEach((el, i) => {
    const frente = i > CASA_INICIAL[i], inicio = tAnagrama + ESPERA[i], y = yBaseGrande - baseLetra;
    tl.set(el, { zIndex: frente ? 4 : 1 }, tAnagrama);
    tl.to(el.querySelector('.fundo'), { opacity: 0.92, duration: 0.2, ease: 'power1.out' }, tAnagrama - 0.1);
    tl.to(el, { x: xNaCasa(i, i), duration: 1.0, ease: SUAVE }, inicio);
    tl.to(el, { keyframes: { scale: [1, frente ? 1.07 : 0.93, 1], y: [y, y + (frente ? -14 : 0), y], easeEach: 'sine.inOut' }, duration: 1.0 }, inicio);
    if (!frente) tl.to(el, { keyframes: { opacity: [1, 0.4, 1], easeEach: 'sine.inOut' }, duration: 1.0 }, inicio);
    tl.set(el, { zIndex: 2 }, tAnagrama + 1.15);
  });
  const tJunta = tAnagrama + 1.14;
  letras.forEach((el, i) => {
    tl.to(el, { x: xJunto + junto.sinais[i].x, duration: 0.75, ease: 'expo.out' }, tJunta);
    tl.to(el.lastChild, { clipPath: 'inset(0% 0% 0% 0%)', duration: 0.6, ease: SUAVE }, tJunta + 0.02 + i * 0.05);
    tl.to(el.firstChild, { opacity: 0, duration: 0.35, ease: 'power2.out' }, tJunta + 0.38 + i * 0.05);
  });
  tl.to(casas, { opacity: 0, duration: 0.35, ease: 'power2.out' }, tJunta);
  tl.to('#linha', { x: xJunto, width: junto.largura + 0.035 * CORPO, duration: 0.75, ease: 'expo.out' }, tJunta);
  tl.to('#ponto', { x: xJunto, duration: 0.75, ease: 'expo.out' }, tJunta);

  // 3 · a palavra vira coluna, a linha vira guia e cada letra abre a sua palavra
  const tColuna = tJunta + 1.5, tFila = fila => tColuna + 1.17 + fila * 0.38;
  letras.forEach((el, i) => {
    tl.to(el, { x: xColuna, y: yFila(i) - baseLetra, scale: CORPO_FILA / CORPO, duration: 1.05, ease: VAI }, tColuna + i * 0.055);
    tl.to(el.lastChild, { color: '#7fe0a6', duration: 0.6, ease: 'power2.out' }, tColuna + 0.5 + i * 0.055);
  });
  tl.to('#linha', { x: xGuia, y: yTopoDaGuia, rotation: 90, width: yFimDaGuia - yTopoDaGuia, duration: 1.05, ease: VAI }, tColuna);
  tl.to('#ponto', { x: xGuia, y: yTopoDaGuia, duration: 1.05, ease: VAI }, tColuna);
  filas.forEach((fila, f) => {
    tl.to('#ponto', { y: yMeioDaFila(f), duration: 0.36, ease: SUAVE }, tFila(f) - 0.12);
    tl.to(fila.estado, { p: 1, duration: 0.62, ease: 'power2.out' }, tFila(f));
    tl.to(fila.indice, { opacity: 0.6, duration: 0.5, ease: 'power2.out' }, tFila(f));
    if (fila.liga) tl.to(fila.liga, { opacity: 1, x: fila.xLiga, duration: 0.55, ease: SAI }, tFila(f) + 0.36);
  });

  // 4 · as palavras se recolhem, as letras viram o nome e o ponto vira o miolo da engrenagem
  const tVolta = tFila(4) + 0.62 + 0.95, tViagem = tVolta + 0.36, tMarca = tVolta + 1.38;
  filas.forEach((fila, f) => {
    tl.to(fila.estado, { p: 0, duration: 0.42, ease: 'power2.in' }, tVolta + (4 - f) * 0.045);
    tl.to(fila.indice, { opacity: 0, duration: 0.3, ease: 'power2.in' }, tVolta);
    if (fila.liga) tl.to(fila.liga, { opacity: 0, duration: 0.25, ease: 'power2.in' }, tVolta);
  });
  tl.to('#linha', { y: yMeioDaFila(4), width: 0, duration: 0.5, ease: SUAVE }, tVolta + 0.08);
  letras.forEach((el, i) => {
    tl.to(el, { x: xNome + nome.sinais[i].x, y: yBaseNome - baseLetra, scale: CORPO_NOME / CORPO, duration: 1.05, ease: VAI }, tViagem + i * 0.045);
    tl.to(el.lastChild, { color: '#ffffff', duration: 0.5, ease: 'power2.out' }, tViagem + 0.35 + i * 0.045);
  });
  online.forEach((span, i) => tl.to(span, { y: 0, duration: 0.9, ease: 'expo.out' }, tViagem + 0.62 + i * 0.045));
  tl.to('#ponto', { x: xMarca + MARCA / 2, y: yCentro, duration: 0.92, ease: VAI }, tVolta + 0.46);
  tl.to('#ponto', { boxShadow: '0 0 0px rgba(255, 209, 102, 0)', duration: 0.4, ease: 'power1.in' }, tMarca - 0.42);
  tl.set('#ponto', { opacity: 0 }, tMarca + 0.02);
  tl.to(M, { disco: 1, duration: 0.75, ease: 'back.out(1.5)' }, tMarca);
  tl.to(M, { cor: 1, duration: 0.4, ease: 'power1.out' }, tMarca + 0.04);
  tl.to(M, { corpo: 1, duration: 0.6, ease: 'expo.out' }, tMarca + 0.26);
  tl.to(M, { escala: 1, duration: 0.9, ease: 'back.out(1.7)' }, tMarca + 0.26);
  tl.to(M, { giro: 0, duration: 1.55, ease: 'expo.out' }, tMarca + 0.26);
  dentes.forEach((dente, i) => tl.to(dente, { v: 1, duration: 0.5, ease: 'power3.out' }, tMarca + 0.42 + i * 0.05));
  tl.to(M, { cruzV: 1, duration: 0.55, ease: 'expo.out' }, tMarca + 0.34);
  tl.to(M, { cruzH: 1, duration: 0.55, ease: 'expo.out' }, tMarca + 0.44);
  tl.to('#brilho', { opacity: 1, duration: 1.6, ease: 'power2.out' }, tMarca + 0.2);
  const tAssinatura = tMarca + 1.0;
  tl.to(assinatura, { opacity: 1, letterSpacing: '0.24em', duration: 1.1, ease: 'expo.out' }, tAssinatura);

  // a marca fica parada para ser lida (a engrenagem anda um dente) e tudo se apaga para o laço recomeçar
  const tSaida = tAssinatura + 2.6, DUR = Math.round((tSaida + 0.62) * 20) / 20;
  tl.to(M, { lento: 45, duration: tSaida - 0.7 - (tMarca + 0.26), ease: 'sine.out' }, tMarca + 0.26);
  tl.to(cena, { opacity: 0, duration: 0.5, ease: 'power2.in' }, tSaida);

  // ---------------------------------------------------------------------------------------------- quadro

  const SORTEIO = 'abcdefghijklmnopqrstuvxz0123456789';
  const acaso = (a, b) => { let h = (Math.imul(a, 374761393) + Math.imul(b, 668265263)) >>> 0; h = Math.imul(h ^ (h >>> 13), 1274126177) >>> 0; return (h ^ (h >>> 16)) >>> 0; };
  /** A palavra se decifra da esquerda para a direita: escondido, três ou quatro sinais sorteados, e então a letra certa. */
  function decifrar(fila, t) {
    const CAUDA = 3.5, frente = fila.estado.p * (fila.sinais.length + CAUDA), batida = Math.floor(t * 18);
    fila.sinais.forEach((s, k) => {
      const local = (frente - k) / CAUDA;
      let mostra = s.sinal, cor = '#ffffff', opaco = 1, dx = 0, dy = 0;
      if (local <= 0) opaco = 0;
      else if (local < 1) {
        mostra = SORTEIO[acaso(k + fila.semente, batida) % SORTEIO.length];
        cor = '#7fe0a6'; opaco = 0.3 + 0.55 * local; dx = (s.avanco - avancoDe(mostra)) / 2; dy = (1 - local) * 10;
      }
      if (s.mostra !== mostra) { s.el.textContent = mostra; s.mostra = mostra; }
      s.el.style.color = cor; s.el.style.opacity = opaco; s.el.style.transform = `translate(${dx.toFixed(2)}px, ${dy.toFixed(2)}px)`;
    });
  }

  const disco = pega('disco'), cruzV = pega('cruz-v'), cruzH = pega('cruz-h'), corpo = pega('corpo'), engrenagem = pega('engrenagem'), verde = pega('verde');
  const corDoDisco = gsap.utils.interpolate('#ffd166', '#ffffff');
  const ponta = (graus, raio) => `${(24 + raio * Math.sin(graus * Math.PI / 180)).toFixed(3)} ${(24 - raio * Math.cos(graus * Math.PI / 180)).toFixed(3)}`;
  const setor = (graus, raio) => `M24 24L${ponta(graus - 22.5, raio)}A${raio} ${raio} 0 0 1 ${ponta(graus + 22.5, raio)}Z`;
  function montarMarca() {
    disco.setAttribute('r', M.disco <= 0 ? 0 : pontoNaMarca + (13 - pontoNaMarca) * M.disco);
    disco.setAttribute('fill', corDoDisco(M.cor));
    cruzV.setAttribute('y', 24 - 11 * M.cruzV); cruzV.setAttribute('height', 22 * M.cruzV);
    cruzH.setAttribute('x', 24 - 11 * M.cruzH); cruzH.setAttribute('width', 22 * M.cruzH);
    corpo.setAttribute('r', M.corpo <= 0 ? 0 : 12 + 5.7 * M.corpo);
    dentes.forEach((dente, i) => dente.el.setAttribute('d', setor(i * 45, dente.v <= 0 ? 0.01 : 17.5 + 5.6 * dente.v)));
    const giro = M.giro + M.lento;
    engrenagem.setAttribute('transform', `translate(24 24) scale(${M.escala}) rotate(${giro}) translate(-24 -24)`);
    // o degradê fica parado na tela enquanto a engrenagem gira por baixo dele
    verde.setAttribute('gradientTransform', `translate(24 24) rotate(${-giro}) scale(${1 / M.escala}) translate(-24 -24)`);
  }

  function quadro(t) {
    t = Math.max(0, Math.min(DUR, t));
    tl.time(t, false);
    filas.forEach(fila => decifrar(fila, t));
    montarMarca();
  }

  window.__quadro = quadro;
  window.__filme = { duracao: DUR, capa: tSaida - 0.3, fimDaMarca: tSaida, tempos: { anagrama: tAnagrama, junta: tJunta, coluna: tColuna, volta: tVolta, marca: tMarca, assinatura: tAssinatura, saida: tSaida } };
  quadro(0);

  // aberto direto no navegador: `?t=6.2` mostra um instante parado; sem nada, toca em laço no tamanho da janela
  const pedido = new URLSearchParams(location.search);
  if (!pedido.has('render')) {
    const caber = () => { palco.style.transform = `scale(${Math.min(innerWidth / L, innerHeight / A)})`; };
    caber(); addEventListener('resize', caber);
    if (pedido.has('t')) quadro(Number(pedido.get('t')));
    else { const inicio = performance.now(); const toca = agora => { quadro(((agora - inicio) / 1000) % DUR); requestAnimationFrame(toca); }; requestAnimationFrame(toca); }
  }
  window.__pronto = true;
})();
