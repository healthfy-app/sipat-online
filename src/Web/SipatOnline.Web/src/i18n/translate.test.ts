import { describe, expect, it } from 'vitest';
import { createTranslator } from './translate';

const translate = createTranslator({
  'Sair': 'Salir',
  'Meus treinamentos': 'Mis capacitaciones',
  '{} de {} vídeos': '{} de {} videos',
  'Capa de {}': 'Portada de {}',
  'Abrir {}': 'Abrir {}',
  'Em uso ({})': 'En uso ({})',
  '{} treinamentos': '{} capacitaciones',
  'Remover {}?{}': '¿Eliminar {}?{}',
  'Ele está em uso.': 'Está en uso.',
  '{} de {} pessoas': '{} de {} personas',
  'Ele está em {}.': 'Está en {}.',
  'Publicado em {}': 'Publicado en {}',
  'O tempo acabou.': 'Se acabó el tiempo.',
  'O tempo acabou. A resposta correta: {}': 'Se acabó el tiempo. La respuesta correcta: {}',
  '"{}" foi publicado.': '"{}" fue publicada.',
  'Linha {}': 'Línea {}',
  'Nova unidade': 'Nueva unidad',
  'Para quem': 'Para quién',
  'SIPAT encerrada': 'SIPAT finalizada',
  'Prazo: {}.': 'Plazo: {}.',
  'aberta até {}': 'abierta hasta el {}',
  '{} a {} de {}': '{} a {} de {}',
  'Vendo': 'Viendo',
  'Empresa inteira': 'Empresa entera',
  '{} nova': '{} nueva',
  'Médio': 'Medio',
  'Bom': 'Bueno',
  '{} dia': '{} día',
  'Tirar {}': 'Quitar {}',
  'Limite da empresa {}': 'Límite de la empresa {}',
  'Login {}': 'Usuario {}',
  'Dia {}': 'Día {}',
});

describe('the dictionary of the site', () => {
  it('translates a whole text and keeps the spaces around it', () => {
    expect(translate('Sair')).toBe('Salir');
    expect(translate('  Meus   treinamentos\n')).toBe('  Mis capacitaciones\n');
  });

  it('leaves alone what it does not know, numbers and names', () => {
    expect(translate('Rafael Palma')).toBe('Rafael Palma');
    expect(translate('42')).toBe('42');
    // every object has one of these: it is still a word like any other
    expect(translate('constructor')).toBe('constructor');
    expect(translate('')).toBe('');
  });

  it('finds a text by its shape when it has numbers in it', () => {
    expect(translate('3 de 10 vídeos')).toBe('3 de 10 videos');
    expect(translate('1.250 de 3.000 vídeos')).toBe('1.250 de 3.000 videos');
  });

  it('reads piece by piece what a middle dot puts side by side', () => {
    expect(translate('Ana Souza · 3 de 10 vídeos · 2 treinamentos')).toBe('Ana Souza · 3 de 10 videos · 2 capacitaciones');
    expect(translate('Capa de Altura · Sair')).toBe('Portada de Altura · Salir');
    // the other side of the dot is another element of the page
    expect(translate(' · 2 treinamentos')).toBe(' · 2 capacitaciones');
    expect(translate('Sair · ')).toBe('Salir · ');
  });

  it('keeps a name with a dot in it whole, inside the sentence that says it', () => {
    expect(translate('Ele está em Produção · Turno A.')).toBe('Está en Produção · Turno A.');
    expect(translate('Publicado em Produção · Turno A')).toBe('Publicado en Produção · Turno A');
    expect(translate('O tempo acabou. A resposta correta: Usar o EPI. Sempre.')).toBe('Se acabó el tiempo. La respuesta correcta: Usar o EPI. Sempre.');
    // no part of the name is translated, not even one the dictionary knows
    expect(translate('"Meus treinamentos · Turno A" foi publicado.')).toBe('"Meus treinamentos · Turno A" fue publicada.');
    expect(translate('Ele está em Turno A · Meus treinamentos.')).toBe('Está en Turno A · Meus treinamentos.');
  });

  it('never translates a title between quotes, which is somebody\'s even when all of it is a word it knows', () => {
    expect(translate('"Meus treinamentos" foi publicado.')).toBe('"Meus treinamentos" fue publicada.');
    // a day nobody named
    expect(translate('"Dia 3" foi publicado.')).toBe('"Día 3" fue publicada.');
  });

  it('reads one by one the sentences a screen puts together', () => {
    expect(translate('Ele está em uso. Ele está em Matriz.')).toBe('Está en uso. Está en Matriz.');
    expect(translate('"Altura" foi publicado. 3 de 10 pessoas')).toBe('"Altura" fue publicada. 3 de 10 personas');
    // a period in the name does not end the sentence
    expect(translate('Ele está em Cia. Alfa.')).toBe('Está en Cia. Alfa.');
  });

  it('reads a label with its value, and a list, when all of it is known', () => {
    expect(translate('Vendo: Empresa inteira')).toBe('Viendo: Empresa entera');
    expect(translate('1 nova, 2 treinamentos')).toBe('1 nueva, 2 capacitaciones');
    expect(translate('Meus treinamentos (12)')).toBe('Mis capacitaciones (12)');
    expect(translate('Vendo: Matriz')).toBe('Vendo: Matriz');
    // whose it is, and what one of our sentences says of it
    expect(translate('Ana Lima: Ele está em uso.')).toBe('Ana Lima: Está en uso.');
    // a label written without its capital
    expect(translate('médio')).toBe('medio');
  });

  it('leaves alone what somebody wrote, even with words it knows', () => {
    expect(translate('Muito bom! Ele está em uso.')).toBe('Muito bom! Ele está em uso.');
    expect(translate('Vendo, e agora?')).toBe('Vendo, e agora?');
    expect(translate('Linha 4')).toBe('Línea 4');
    expect(translate('Login ana')).toBe('Usuario ana');
    expect(translate('Login não funciona')).toBe('Login não funciona');
    expect(translate('Linha de montagem')).toBe('Linha de montagem');
    expect(translate('Linha Norte')).toBe('Linha Norte');
    expect(translate('Capa de chuva')).toBe('Capa de chuva');
    expect(translate('Tirar o capacete no intervalo')).toBe('Tirar o capacete no intervalo');
    expect(translate('Bom dia')).toBe('Bom dia');
    expect(translate('"Reunião a pedido de Ana · Turno A" foi publicado.')).toBe('"Reunião a pedido de Ana · Turno A" fue publicada.');
  });

  it('still reads piece by piece a line that ends like a sentence', () => {
    expect(translate('Produção · 3 de 10 pessoas')).toBe('Produção · 3 de 10 personas');
    expect(translate('Capa de Altura · Ele está em Matriz.')).toBe('Portada de Altura · Está en Matriz.');
  });

  it('finds a text with a name in it, and translates the name when it knows it', () => {
    expect(translate('Capa de Trabalho em altura')).toBe('Portada de Trabalho em altura');
    expect(translate('Abrir Meus treinamentos')).toBe('Abrir Mis capacitaciones');
    expect(translate('Em uso (3 treinamentos)')).toBe('En uso (3 capacitaciones)');
    expect(translate('Gostei dos treinamentos')).toBe('Gostei dos treinamentos');
    expect(translate('Abrir nova unidade')).toBe('Abrir nueva unidad');
    expect(translate('Abrir para quem')).toBe('Abrir para quién');
    expect(translate('Abrir sipat encerrada')).toBe('Abrir SIPAT finalizada');
    // a title with a name, all in lower case, and a name written so
    expect(translate('Tirar limite da empresa acme')).toBe('Quitar límite de la empresa acme');
    expect(translate('Tirar ana lima')).toBe('Quitar ana lima');
    // what is no name, but a phrase with a value of its own
    expect(translate('Prazo: aberta até 17/01/2027.')).toBe('Plazo: abierta hasta el 17/01/2027.');
    // a second sentence the screen adds, with its space
    expect(translate('Remover Altura? Ele está em uso.')).toBe('¿Eliminar Altura? Está en uso.');
  });
});
