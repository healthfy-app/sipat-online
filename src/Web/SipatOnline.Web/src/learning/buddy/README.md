# O personagem

O boneco que representa cada pessoa no ranking e no perfil. Ele é montado por peças, na hora, com as cores e a logo da
empresa; a tela em que cada um monta o seu fica em `src/profile/avatar`. O ESLint cobra o que cada pasta pode usar
(`eslint.config.js`).

| Onde | O que tem | O que pode usar |
| --- | --- | --- |
| aqui na raiz e em `traits/` | O que o resto do portal usa: `BuddyFigure` (vivo), `BuddyPicture` (foto) e as regras do personagem: o que há para escolher, os prontos (`readyLooks.ts`), o nome que o guarda, o sorteio e quais peças o formam | As regras não conhecem desenho, rede nem tela |
| `pieces/` | O que vem do servidor: as peças, o esqueleto e a logo da empresa; e as peças mais finas de quem aparece grande (`finer.ts`) | A raiz |
| `body/` | O boneco montado: formas, do que cada coisa é feita (pele, fio, pano, couro: `stuffs.ts`), cores, luz e onde a logo entra | `pieces/` |
| `studio/` | As fotos, uma de cada vez, com uma câmera só | `body/` |
| `stage/` | O palco: chegada, gestos, olhar, câmera, confete e o ritmo do desenho | `studio/` |
| `library/` | As peças prontas (`.buddy`) e os movimentos (`.glb`) | – |

## Para mudar

- **Opção nova:** entra no **fim** da lista dela, em `traits/`. O avatar é guardado pelo lugar de cada escolha na lista
  (`look.ts`): mudar a ordem troca o boneco de quem já escolheu. O mesmo vale para um campo novo, no fim de `fields.ts`.
- **Peças:** `node scripts/build-buddy-library.mjs <pasta com pecas.bin e tracos.json>` refaz `library/` com o que as
  listas oferecem, e só isso; com nomes de arquivo no fim (`base hair-cacheado`), refaz só esses. `look.test.ts` confere
  que nada falta nem sobra. O que é acertado no caminho (mãos, narizes, barras, listras, raiz das tranças, etiqueta da
  logo) está em `scripts/buddy-library/`.
- **Boneco pronto:** `readyLooks.ts`. Nariz, boca e bochecha não acompanham a cor da pele: nenhum pronto é caricatura.
- **Aparelho simples:** com até 4 GB de memória o boneco já nasce na versão leve, e quem não acompanha perde primeiro os
  triângulos a mais e depois pontos (`stage/pace.ts`). Coisa nova no boneco tem que caber também nela.
- **Tinta nova:** entra no fim de `body/paintOrder.ts`, pelo mesmo motivo: as peças guardam o número dela.
- **Material novo:** entra também em `samples()` (`body/materials.ts`). A placa de vídeo demora a montar cada material na
  primeira vez, e faz isso por fora (`body/readyToDraw.ts`); o que não está ali para a página inteira enquanto é montado.
- **Desenho 2D guardado** (a logo, por exemplo): sempre com `keptDrawing` (`device.ts`), senão some quando o celular tira a
  placa de vídeo da página.
- **Nome aceito pelo servidor:** `AvatarLooks.cs`, no domínio do Identity.
