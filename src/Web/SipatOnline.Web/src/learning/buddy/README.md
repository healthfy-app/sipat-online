# O personagem

O boneco que representa cada pessoa no ranking, no perfil e em "Editar avatar". Ele é montado por peças, na hora, com as
cores e a logo da empresa. O ESLint cobra o que cada pasta pode usar (`eslint.config.js`).

| Onde | O que tem | O que pode usar |
| --- | --- | --- |
| aqui na raiz e em `traits/` | O que o resto do portal usa: `BuddyFigure` (vivo), `BuddyPicture` (foto) e as regras do personagem: o que há para escolher, o nome que o guarda, o sorteio e quais peças o formam | As regras não conhecem desenho, rede nem tela |
| `pieces/` | O que vem do servidor: as peças, o esqueleto e a logo da empresa | A raiz |
| `body/` | O boneco montado: formas, materiais, cores, luz e onde a logo entra | `pieces/` |
| `studio/` | As fotos, uma de cada vez, com uma câmera só | `body/` |
| `stage/` | O palco: chegada, gestos, olhar, câmera, confete e o ritmo do desenho | `studio/` |
| `library/` | As peças prontas (`.buddy`) e os movimentos (`.glb`) | – |

## Para mudar

- **Opção nova:** entra no **fim** da lista dela, em `traits/`. O avatar é guardado pelo lugar de cada escolha na lista
  (`look.ts`): mudar a ordem troca o boneco de quem já escolheu. O mesmo vale para um campo novo, no fim de `fields.ts`.
- **Peças:** `node scripts/build-buddy-library.mjs <pasta com pecas.bin e tracos.json>` refaz `library/` com o que as
  listas oferecem, e só isso. `look.test.ts` confere que nada falta nem sobra.
- **Tinta nova:** entra no fim de `body/paintOrder.ts`, pelo mesmo motivo: as peças guardam o número dela.
- **Nome aceito pelo servidor:** `AvatarLooks.cs`, no domínio do Identity.
