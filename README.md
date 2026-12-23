# Jogo TLC

Plataforma 2D feito em Unity **6000.6.7f1** (URP 2D). Arte: *Pixel Adventure 1*.

## Como rodar

Abra o projeto no Unity Hub, abra `Assets/Scenes/Main Menu.unity` e aperte Play.
O repositório usa **Git LFS**: rode `git lfs install` antes de clonar.

## Controles

| Ação | Teclado | Gamepad |
|---|---|---|
| Andar | A/D ou setas | analógico esquerdo ou D-pad |
| Pulo e pulo duplo | Espaço | botão sul (A / ✕) |
| Pausar | Esc | Start |

## Estrutura

- `Assets/Scripts`: código do jogo (assembly `Game`).
  - `LevelUI`: HUD, pause e tela de fim.
  - `SceneLoader`: única forma de trocar de cena (restaura o `Time.timeScale`).
  - `LevelTrigger`, `Checkpoint`, `Goal`: início, salvamento e fim da fase.
- `Assets/Prefabs`: `Player` e `LevelUI` são compartilhados pelas fases. Altere o prefab, não a instância.

## Nova fase

1. Duplique uma cena de fase e adicione-a ao Build Settings.
2. No objeto com o componente `LevelUI` da fase anterior, aponte `Next Scene Name` para a nova cena.

## Testes

`Window > General > Test Runner > PlayMode > Run All`.
