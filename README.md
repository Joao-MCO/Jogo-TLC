# Jogo TLC

Plataforma 2D feito em Unity **6000.6.7f1** (URP 2D), com 10 fases. Roda no PC, no navegador (WebGL) e no Android.

Arte: *Pixel Adventure 1*, *Pixel Art Woods Tileset*, *Pixel UI Fantasy Free*, fonte *Thaleah*. Efeitos: *True 8-bit Sound Effect Collection - Lite*.

## Como rodar

Abra o projeto no Unity Hub, abra `Assets/Scenes/Main Menu.unity` e aperte Play.
O repositório usa **Git LFS**: rode `git lfs install` antes de clonar.

## Controles

| Ação | Teclado | Gamepad |
|---|---|---|
| Andar | A/D ou setas | analógico esquerdo ou D-pad |
| Pulo e pulo duplo | Espaço | botão sul (A / ✕) |
| Wall jump | Espaço encostado na parede | botão sul encostado na parede |
| Pausar | Esc | Start |

Andar contra uma parede no ar faz o jogador deslizar devagar.

**Toque (celular):** segure um lado da tela para andar para aquele lado. Um toque curto ou arrastar para cima pula;
com um dedo andando, um segundo toque pula. O botão `II` pausa. O jogo também pausa sozinho ao perder o foco.

## Configurações e ajuda

Os botões **Configurações** e **Ajuda** ficam no menu principal e na pausa. As configurações valem para o aparelho:
volume da música, volume dos efeitos (100%, 50% ou desligado), tremor de câmera e, no celular, jogar por toque
(segurar e tocar na tela, o padrão) ou pelos botões na tela. O texto da ajuda fica em
`HelpPanel.cs`; atualize-o quando um controle ou regra mudar.

## Pontos, estrelas e modo Difícil

| Estrela | Como ganhar |
|---|---|
| 1ª | terminar a fase |
| 2ª | pegar todas as frutas |
| 3ª | terminar dentro do tempo-alvo |

Pontos: 1000 por terminar, 100 por fruta, 10 por segundo abaixo do dobro do tempo-alvo e 500 sem levar dano.

O **modo Difícil** (botão na seleção de fases) dá uma vida só, limita o tempo a 1,5 vez o alvo e dobra os pontos.
Os recordes são guardados por fase e separados por modo. As regras ficam em `Scoring.cs`.

## Contas

Sem conta, o progresso fica no aparelho (visitante). Com usuário e senha (Unity Gaming Services: Authentication e
Cloud Save), fases liberadas e recordes são sincronizados. Não há recuperação de senha.
O projeto precisa estar vinculado a um projeto no Unity Cloud (`Project Settings > Services`).

## Estrutura

- `Assets/Scripts`: código do jogo (assembly `Game`).
  - `LevelUI`: HUD, cronômetro, pause e tela de resultado.
  - `LevelProgress`: fases, progresso e recordes; `CloudAccount` sincroniza.
  - `SceneLoader`: única forma de trocar de cena (restaura o `Time.timeScale`).
  - `LevelTrigger`, `Checkpoint`, `Goal`: início, salvamento e fim da fase.
  - `TouchArea`: controle por toque.
  - `Popup`, `SettingsPanel`, `HelpPanel`: painéis de configurações e ajuda (prefabs de mesmo nome).
- `Assets/Prefabs`: `Player` e `LevelUI` são compartilhados pelas fases. Altere o prefab, não a instância.
- `Assets/Resources/Music.wav`: música de fundo. Para trocar, substitua o arquivo mantendo o nome.

## Inimigos

Arraste `Assets/Prefabs/Mob.prefab` para a fase e escolha o inimigo no campo **Mob**, na raiz (como nos coletáveis,
o visual escolhido aparece ao dar Play): `MaskDude`, `NinjaFrog`, `PinkMan`, `Saw`, `RockHead` ou `SpikeHead`.
Os filhos `Point 1` e `Point 2` definem a patrulha. Um tipo novo precisa de um valor em `MobType` e de um estado com
o mesmo nome em `Mob.controller`.

## Armadilhas

Arraste `Assets/Prefabs/Trap.prefab` e escolha no campo **Trap**: `Spikes`, `Saw`, `SpikedBall`, `SpikeHead`,
`Fire` (acende e apaga; os tempos ficam no próprio componente) ou `Trampoline` (lança para cima, sem ferir).
Posicione no centro do bloco logo acima do chão. São paradas; para patrulhar, use o `Mob`. O visual escolhido aparece
ao dar Play (no editor aparecem os espinhos). Para o teto ou a parede, gire o objeto (`Trampoline` e `Fire` só
fazem sentido no chão).

## Nova fase

1. Duplique uma cena de fase e adicione-a ao Build Settings.
2. Acrescente o nome em `LevelProgress.Levels`. **Sem isso a vitória não é salva, e nenhum erro aparece.**
3. No menu (`Main Menu.unity`, objeto `LevelSelect`), crie o botão, ligue o `OnClick` em `MainMenu.LoadLevel` com o nome
   da cena e acrescente o botão em `MainMenu.levelButtons`, na mesma ordem.
4. No objeto `LevelUI` da cena, ajuste `Next Scene Name` e `Par Seconds` (tempo-alvo). Na fase anterior, aponte
   `Next Scene Name` para a nova.
5. A câmera precisa do componente `CinemachineImpulseListener` (tremor ao levar dano).
6. Mantenha o objeto `Invisible Wall` (vem junto na cópia): é a parede que impede sair pela esquerda. É um
   `Tilemap` com o renderer desligado, fora da layer `Ground` para não servir de apoio ao wall jump.

Referências de alcance do jogador: vãos de até 6 unidades e degraus de até 4 com um pulo. Paredes com mais de
8 unidades só com wall jump.

## WebGL

O build usa Brotli com *Decompression Fallback*, então funciona em qualquer hospedagem de arquivos, sem configurar
cabeçalhos. Para testar localmente, sirva a pasta do build por HTTP (`python -m http.server`).

## Testes

`Window > General > Test Runner > PlayMode > Run All`.
