# Modelos da visão

O que a câmera dos jogos usa para achar o rosto e a mão. São arquivos do Google (MediaPipe), guardados aqui para o build
não depender da internet. Licença Apache 2.0.

| Arquivo | O que acha | Origem | SHA-256 |
|---|---|---|---|
| `face.task` | rosto | `face_landmarker/face_landmarker/float16/latest/face_landmarker.task`, sem alteração | `64184e229b263107bc2b804c6625db1341ff2bb731874b0bcc2fe6544e0bc9ff` |
| `hand.task` | mão | `hand_landmarker.task`, tirado sem alteração de dentro de `gesture_recognizer/gesture_recognizer/float16/latest/gesture_recognizer.task` | `1c454b1f487e6a9f46d1e2cda05454c00189735d250e427d3b472e30c843ede1` |

A origem fica em `https://storage.googleapis.com/mediapipe-models/`; baixados em 22/12/2026. Trocou um modelo? Atualize
aqui o SHA-256 e, em `../vision/assets.ts`, o tamanho: `assets.test.ts` confere os dois.

**A biblioteca fica na 0.10.35.** Da 1.0.0 em diante ela envia estatística de uso ao Google
(<https://developers.google.com/edge/mediapipe/solutions/privacy>), e a tela do jogo promete que nada sai do aparelho.
