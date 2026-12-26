# Feeh Builds v1.1.3 — seu app de builds do LoL (solo)

**v1.1.3 - polimento da tela de build + grade de alinhamento:** árvore de runas compactada para **Fragmentos + 3 ícones inteiros** dentro do card, com margem; **counters da pool ADC regenerados só contra ADCs** (OP.GG patch 16.24, mínimo de 1.000 jogos — Jhin: Zeri/Kai'Sa/Twitch/Tristana/Vayne, sem Yasuo/Swain/Mel) e ordenação mesma-rota-primeiro em todas as telas; **ban sugerido** agora é o pior matchup do campeão previewado (ou do favorito da sua rota), nunca de campeão aleatório; itens por etapa com respiro uniforme e nota sem corte; faixa de matchups com retrato maior e percentual colorido (vermelho <47%, amarelo 47–53%, verde >53%); splash do hero mais presente e estrela de favorito maior/visível; "Melhores jogadores" com fonte legível. **Auditoria de alinhamento em todas as telas** (Início, Ao vivo Build/Lobby, Pool, Histórico, Dicas, Config e diálogos): grade única com constantes `Layout` — margem externa 24px, gutter 16px entre cards, padding interno 20px, título de card na mesma baseline, botões com altura padrão por tipo, topos/bases dos cards da mesma linha alinhados e nada encostado na borda ou cortado, em 1400×880 e na escala da área útil.

**v1.1.3 - curadoria ampliada + runas nunca vazias:** 65 builds curadas novas embutidas — **MID** (Ahri, Lux, Yasuo, Zed, Sylas, Orianna, Syndra, Viktor, Akali, Katarina, Veigar, Annie, Malzahar, LeBlanc, Fizz, Diana, Taliyah, Ryze, Yone, Aurora), **TOP** (Darius, Malphite, Kayle, Quinn, Singed, Shen, Garen, Sett, Aatrox, Camille, Jax, Renekton, Teemo, Nasus, Mordekaiser), **JUNGLE** (Lee Sin, Vi, Xin Zhao, Jarvan IV, Sejuani, Amumu, Warwick, Master Yi, Kayn, Viego, Diana, Graves, Kindred, Bel'Veth, Nocturne) e **SUPORTE** (Thresh, Lulu, Karma, Nautilus, Leona, Blitzcrank, Morgana, Lux, Yuumi, Soraka, Nami, Rakan, Pyke, Senna, Milio) — runas completas (9 IDs), feitiços, ordem de habilidades, itens Início/Essenciais/Completo/Situacional e counters. Fonte: API pública do OP.GG, patch **16.24**, coletada em **2026-12-26** (build mais jogada por campeão/rota; counters com mínimo de 500 jogos); IDs validados no **Data Dragon 16.24.1**. Mescladas uma vez no `builds.json` existente sem sobrescrever build ativada/editada pelo usuário. Fora da curadoria, se as runas recomendadas da Riot não chegarem, entra **página reserva por arquétipo** (AD bruiser, AP burst, AP DPS, tanque, suporte enchanter, assassino), rotulada na tela com botão Tentar de novo — e a importação usa a reserva em vez de nada; itens genéricos também são por arquétipo (AP não recebe item AD). Coluna esquerda sem scrollbar nativa visível: rolagem por setas discretas e roda do mouse, sem barra horizontal, confronto acessível rolando. "patch atual:" sempre preenchido (Data Dragon com retry, último patch conhecido em cache no config.txt).

**v1.1.0 - home densa + imagens funcionando:** retratos agora vêm primeiro do **Data Dragon** (CDN público) com mapa id→chave do `champion.json` (Wukong=MonkeyKing, Renata Glasc=Renata, Nunu, Bel'Veth etc.); o caminho relativo do client virou só reserva. Causa dos quadrados em branco: o app tentava primeiro o `squarePortraitPath` do client, que falhava em silêncio, e o cache de imagens podia guardar resposta inválida como se fosse imagem — agora o cache valida os bytes (PNG/JPEG/GIF/WEBP), descarta arquivo vazio/corrompido e rebaixa. Splash do hero e ícone de invocador também via Data Dragon. Topo sem corte: nome+elo numa linha larga e estado (client/fila/seleção/partida) em selo separado embaixo. **Home nova no molde do companheiro:** cabeçalho de perfil (ícone, nome, elo/LP, sessão, meta da semana e gráfico de LP recente), **Sua pool** resumida em tabela (retrato, jogos, WR, KDA, CS/min), **Partidas recentes** clicáveis abrindo o placar, **Tier list ADC** curada embutida (patch 16.24, fonte OP.GG coletada em 26/12/2026, sem rede com OP.GG desligado) e **Favoritos** com retrato + dica de ban/pick. Sem espaço morto, sem piscada (assinatura de estado), estados vazios com próximo passo.

**v1.0.1 - pool curada, OP.GG opcional:** builds curadas e ativadas para a pool ADC do Felipe — Jhin, Ashe, Sivir, Caitlyn, Jinx, Ziggs (ADC), Kai'Sa, Ezreal, Miss Fortune, Varus, Xayah, Lucian, Tristana, Samira, Draven, Aphelios, Zeri, Kog'Maw, Twitch, Vayne e Kalista — com runas completas (9 IDs), feitiços, ordem de habilidades, itens Início/Essenciais/Completo/Situacional e counters principais. Fonte da curadoria: API pública do OP.GG, patch **16.24**, coletada em **2026-12-26** (build mais jogada por campeão na rota ADC); todos os IDs de campeão/item/runa/feitiço validados contra o **Data Dragon 16.24.1**. A pool também vai embutida no programa e é mesclada uma vez no `builds.json` existente na primeira abertura (o atualizador preserva esse arquivo), sem sobrescrever edições posteriores. **OP.GG no app agora é opcional e desligado por padrão** (`useOpgg=0` no config.txt; toggle em Configurações: "Usar OP.GG para campeões fora da pool/counters/tier"). Desligado, nenhuma chamada ao OP.GG é feita: prioridade é **curada da pool > runas recomendadas da Riot + itens genéricos rotulados** para fora da pool, counters vêm da curadoria e tier/cores mostram aviso discreto para ativar. Ligado, volta o comportamento anterior (build automática, counters, cores e tier via OP.GG). Correções dos prints: retratos dos favoritos com fallback Data Dragon + inicial do nome (nunca quadrado vazio), escapes literais `\u00B7` corrigidos, coluna de variantes sem barra horizontal e rolagem só quando necessário, skeleton de runas por no máximo ~2s (depois mensagem clara com botão Tentar de novo).

**v1.0.0 - navegação completa + detecção de estado:** sidebar no fluxo de um companheiro de LoL, com identidade Feeh Builds/Hextech: **Início/Perfil** (jogador, elo/LP, sessão, favoritos/pool resumida, tier list da rota, última partida ou partida atual), **Ao vivo** (abas Build | Lobby: variantes com WR, árvore de runas, feitiços/itens por etapa com tempo aproximado, habilidades 1-18, melhores jogadores, confronto; Lobby com times, dano/pico estimados, bans, sessão e recomendação), **Pool** (tabela completa + tier list), **Histórico** (lista clicável para o detalhe pós-partida com placar, destaques, gráficos e conquistas), **Dicas** (confronto atual, conquistas da última partida e objetivos do patch, guia curado rotulado), **Overlay**, **Config** e **Registro**. Detecção robusta: fase do client a cada 2s com reler lockfile do config/manual e caminhos conhecidos validando cada candidato (client reiniciado/porta trocada não prendem o app); Live Client (`activeplayername` + `allgamedata`) como redundância — se responder, está em partida mesmo se o gameflow falhar, com campeão e tempo no chip de estado do topo e na home. Abrir o app no meio da partida detecta em poucos segundos, monta a build do campeão e mostra o overlay se habilitado. Transições de fase vão para o Registro (uma linha cada); Configurações mostram fase e lockfile em uso. Última partida sincroniza com o histórico do client na abertura.

**v0.9.1 - anti-piscada + build nunca vazia:** a tela só redesenha quando algo muda de verdade (assinatura de estado no Lobby, matchup, assistente, preview/cards, favoritos/home, Pool e busca; painéis com double buffering; rebuild com layout suspenso; imagens em cache não repintam). Sem build curada, a tela abre na hora com runas recomendadas da Riot, feitiços padrão da rota e itens genéricos rotulados enquanto o OP.GG carrega (timeout de 4s, retry único, cache em disco usado antes da rede e revalidado em segundo plano). Se o OP.GG falhar, fica o fallback com aviso discreto e botão "Tentar OP.GG de novo" — nada de "Buscando build..." infinito. Na seleção, a importação automática não espera o OP.GG além de 5s: importa o fallback Riot e avisa; quando o OP.GG responde, a build completa substitui. **v0.9.0 - aceitar partida + lobby completo + pool:** quando a partida chama, botão grande pulsante ACEITAR PARTIDA no topo do app e no overlay, com contagem regressiva aproximada e botão Recusar — sempre manual, sem auto-accept (proibido pela Riot); som opcional pelos alertas sonoros. Lobby com banimentos dos dois times, estatísticas da sessão (V/D, sequência, tempo), recomendação de escolha da sua pool contra a comp inimiga e cards mostrando "querendo X" no hover. Tela **Pool** no menu: sua pool real pelo histórico do client (até 100 partidas) com jogos, V/D, WR, KDA, CS/min, LP quando derivável, fraco/forte contra (OP.GG) e sinergia com suporte (amostra pequena rotulada), ordenável por jogos/WR; tier list da rota via OP.GG com WR/pick/ban. Coluna de variantes ganha os cores reais do OP.GG (Mais popular/Alternativa com WR e nº de jogos, clicáveis pra importar), resumo de melhores jogadores (Leaguepedia) e bloco Específico do confronto; etapas de itens com tempo aproximado rotulado estimativa. **v0.8.1 - correção visual dos botões:** estrela de favorito pequena ao lado do nome (dourada quando favorito, contorno cinza quando não, com tooltip), botões de variante de duas linhas desenhados por dentro (nome + "selecionada por você"/"sugerida contra esse time" legível, sem faixa sobreposta) e alturas da tela reduzidas para a faixa de habilidades 1–18 caber inteira sem corte. **v0.8.0 - pacote completo:** atualização automática liga sozinha depois que você aceita uma vez (dá pra desligar nas Configurações); toasts de importação, conexão com o client, partida registrada e atualização aplicada; busca com sugestões clicáveis enquanto digita (Enter escolhe a primeira, Esc fecha); favoritos editáveis pela estrela no topo da build (salvos no config.txt, home reflete na hora e mostra sua WR por favorito); overlay contextual (próximo item/ouro no começo, objetivos só quando faltam menos de 90s, dica de matchup curada de uma linha contra o oponente da rota — sem timers proibidos pela Riot); variantes com WR real do OP.GG quando a fonte fornece (tooltip da variante Padrão traz os cores mais jogados com WR e nº de jogos; sem dado, sem número). **Pós-partida** automática ao fim do jogo e pelo botão no Histórico: placar dos dois times (campeão, nome quando houver, KDA, farm/CS-min, itens), destaques (maior farm/dano/ouro/KDA e MVP por KDA+participação, rotulado estimativa), gráficos de dano causado/recebido, farm e sentinelas quando os dados existem, e suas conquistas derivadas só dos seus números. Fontes: bloco de fim de jogo do client e, se ele não responder, o histórico de partidas do client; campo ausente é omitido, nunca vira zero falso. Histórico mostra WR por campeão e V/D colorido.

**v0.7.4 - tela clara + lobby:** build legível em 3 segundos — retrato + nome/rota/patch/WR no topo com botão dourado IMPORTAR PARA O CLIENT sempre visível, faixa fina de matchups clicável, variantes em lista à esquerda (com OP.GG quando diferente), árvore de runas completa no centro (escolhidas acesas com anel dourado, resto apagado, fragmentos embaixo; dados do Data Dragon com cache em disco e fallback pra fileira simples), feitiços D/F e itens por etapa à direita (Início/Essenciais/Completo/Situacional, tooltip com nome e preço), ordem de habilidades 1-18 no rodapé, assistente em uma linha de dicas e toast verde de sucesso ao importar. Aba **Lobby** (topo ou menu): SUA EQUIPE x EQUIPE INIMIGA com barras de dano AD/AP e pico de poder começo/meio/final (estimativas pela composição, rotuladas), cards por jogador com campeão/rota e, com a chave da Riot no config.txt, nome/elo/WR e tag de main pela maestria; sem dados, mostra "sem dados do jogador" — nada inventado.

**v0.6.0 - pacote completo:** overlay com proximo item + alerta de recall + timers de aronguejo/buffs aproximados; selecao com sinergia ADC x suporte (guia curado), ajuste pela lane e ordem de pick; desempenho com resultado pos-jogo via client (quando disponivel), relatorio ultima partida vs media, meta semanal de CS/min editavel, grafico de LP e ultima partida/sequencia na home; acentos nos rotulos principais.
**v0.6.0 - redesign:** home acolhedora com favoritos e destaques, tela de build limpa com cards arredondados, sidebar de icones, busca grande, log escondido no Registro e botoes secundarios no menu Mais. Todos os recursos anteriores mantidos.

Design: **Hextech Premium** — azul-marinho profundo, dourado e teal, visual
premium do client do LoL, splash do campeão e ícones reais de runas/itens
vindos dos assets locais do client.

Desktop, overlay e importação automática, **sem baixar aplicativo de terceiros**:
sem Overwolf, sem Electron, sem Python. O app compila na sua máquina, do
código-fonte (`Program.cs`), com o compilador que já vem no Windows.

## Como usar (primeira vez)

1. Extraia o zip numa pasta sua (ex.: `Documentos\FeehBuilds`).
2. Abra o client do League of Legends e faça login.
3. Dê dois cliques em `COMPILAR-E-ABRIR.bat`.
   - Ele gera o `FeehBuilds.exe`, cria o atalho **Feeh Builds** na sua área
     de trabalho e abre o app.
   - Como o exe é novo e sem assinatura, o Windows/Defender pode estranhar.
     É o comportamento normal com programa compilado em casa; o código-fonte
     está aí pra ler.
   - Da próxima vez, é só clicar no atalho da área de trabalho, igual aos
     outros programas. Dica: botão direito no atalho > **Fixar na barra de
     tarefas** pra deixar ele sempre à mão.
   - Se apagar o atalho sem querer, rode `CRIAR-ATALHO.bat` (ou clique em
     "Atalho na area de trabalho" dentro do app) que ele volta.
4. No LoL, deixe **1 página de runas livre** na primeira importação
   (o app cria a página "Feeh Builds" e depois só atualiza ela).
5. Coloque o jogo em **Janela sem bordas** (Configurações > Vídeo) pro overlay aparecer.
6. Teste primeiro em **Treino ou Normal**, não em ranqueada.

## O que ele faz

- Detecta o client pelo `lockfile` e lê sua seleção de campeões.
- Ao segurar/travar um campeão por ~2 segundos:
  - se houver build curada e **ativada** em `builds.json`, importa
    **runas + feitiços + item set** (o item set aparece na loja do jogo);
  - a pool ADC já vem curada e ativada (patch 16.24, ver topo), então
    importa na hora, sem espera de rede;
  - fora da pool, com o OP.GG **desligado** (padrão), usa a **página de
    runas recomendada pela própria Riot** + itens genéricos rotulados;
  - com o OP.GG **ligado** nas Configurações, busca a build completa na
    API pública do OP.GG e importa igual build curada (cache em
    `cache-builds.json`, limpa quando o patch muda).
- **Variantes** no topo da tela: **Padrao / Vs AP / Vs tanque/cura**. Na
  seleção, o app marca a variante sugerida pela comp inimiga; você pode
  trocar na mão e a importação usa a variante escolhida (itens situacionais
  e Cleanse contra CC pesado na Vs AP).
- **HISTORICO** (botão na parte inferior): partidas salvas com KDA, CS/min,
  gráfico de evolução, médias por campeão e seu **elo/LP atual** lido do
  client, com variação de LP entre partidas registradas.
- **Notas por matchup**: no painel MATCHUP, escreva sua nota contra o
  oponente da rota (ou geral do campeão); fica em `notas.json` e reaparece
  na seleção.
- **Escala do overlay** e **alertas sonoros** opcionais (bip em power spike
  e 30s antes do objetivo) nas Configurações.
- **Atualizador embutido**: em Configurações, defina a `updateUrl` (HTTPS)
  de onde o app busca `version.json`; havendo versão nova, ele pergunta
  (ou aplica direto se "atualizar automaticamente" estiver ligado), baixa o
  zip, substitui só os arquivos do programa **preservando** `config.txt`,
  `builds.json`, `historico.json`, `notas.json` e caches, e reinicia
  recompilando. Sem URL configurada, fica dormente. Formato esperado:
  `{"version":"0.4.1","zip":"FeehBuilds-v0.4.1.zip","notes":"..."}` com o
  zip ao lado do `version.json`.
- **Build adaptativa**: analisa a comp inimiga (AP, tanks, cura/sustain,
  CC pesado, por listas curadas de campeões) e sugere itens situacionais
  (anti-cura, penetração, resistência mágica/armadura, QSS). As sugestões
  entram como bloco extra no item set importado.
- **Assistente de seleção**: sugestão de ban (pior counter da sua pool),
  melhor pick entre seus favoritos contra a comp e equilíbrio AD/AP do
  seu time (aproximado).
- **Overlay in-game** (F8 mostra/esconde, F9 click-through, arrastável):
  ordem de habilidades, checklist do core, próximo item e ouro que falta,
  **lane diff** (CS, nível, valor de itens e KDA vs oponente da rota),
  **timers de objetivo aproximados** (dragão, arauto, barão, inibidor, a
  partir dos eventos da partida) e **alertas de power spike** (nível
  6/11/16, item core fechado, ouro suficiente pro próximo item).
- **Configurações salvas** em `config.txt`: toggles, opacidade e posição do
  overlay, abrir com o Windows (cria `FeehBuilds.bat` na pasta Startup) e
  ícone na bandeja com menu mostrar/sair.
- **Pós-jogo pessoal**: snapshots a cada ~60s; ao fim da partida salva em
  `historico.json` e mostra no log CS/min e KDA comparados com sua própria
  média naquele campeão.
- **Editor de builds** na tela: cadastra/edita build (runas, feitiços,
  habilidades, itens core) salvando em `builds.json`, sem editar JSON na mão.
- **CONFIG** no menu lateral abre a janela de **Configurações do próprio
  app** (toggles, opacidade do overlay, atalho, lockfile, pasta do app,
  status da chave Riot sem mostrar a chave). Editar `builds.json`/`config.txt`
  continua possível pelos botões rotulados dentro dela.
- **Preview completo**: buscar um campeão sem build curada já mostra a
  **runa recomendada da Riot** no card (busca em segundo plano, com cache),
  itens situacionais quando há comp inimiga e orientação curta quando não
  há. **IMPORTAR BUILD** funciona também a partir do preview, fora da seleção.
- **Builds curadas ativadas**: a pool ADC inteira (21 campeões, patch
  16.24, IDs verificados no Data Dragon 16.24.1) já vem pronta.
- **PROS**: botão na lateral lista as partidas profissionais mais recentes
  do campeão em tela (jogador, time, torneio, data, vitória/derrota, KDA e
  itens), via API pública da **Leaguepedia** (lol.fandom.com), sem chave e
  sem scraping. Se a API falhar, há botões para probuilds.net e gol.gg.
- **Internet (só o necessário)**: busca o patch atual no Data Dragon público
  da Riot e mostra na tela; botão **Ver no OP.GG** abre a página do campeão
  no seu navegador. Sem scraping de site nenhum.

## Scouting opcional (API oficial da Riot)

Sem chave, o scouting fica desligado e o app avisa uma vez no log. Pra ativar:

1. Gere uma chave em https://developer.riotgames.com (conta sua).
2. Abra o `config.txt` na pasta do app e adicione a linha:
   `riotApiKey=SUA_CHAVE`
3. **Nunca mande a chave no chat** nem compartilhe. Chave de desenvolvimento
   expira em 24h; pra uso contínuo, registre um app pessoal no portal.

Com a chave, durante a partida o app busca o rank solo dos jogadores pelos
Riot IDs (account-v1 + league-v4, região BR) e mostra no log. Falhas de rede
ou chave expirada só geram linha no log, não quebram o app.

## Builds de exemplo (importante)

As builds fora da pool no `builds.json` (Ahri, Lee Sin, Darius, Thresh) são
**exemplos desativados** (`"enabled": false`) só pra testar o fluxo sem risco
de importar build fora do patch. O app não importa exemplo sozinho; o botão
"IMPORTAR BUILD" pede confirmação. A pool ADC curada vem ativada.

## Segurança e regras

- Fala com `127.0.0.1` (client e jogo na sua máquina) e, na internet, só com
  Data Dragon, OP.GG (só se você ligar nas Configurações) e API oficial da Riot
  (se você ativar o scouting com sua chave).
- **Não** lê memória do jogo, **não** rastreia cooldown de ult nem de feitiço
  inimigo (banido pela Riot), não aceita fila e não escolhe/bane por você.
- Timers de objetivo são aproximados, calculados dos eventos que o próprio
  jogo expõe localmente.
- A API local do client (LCU) não é oficialmente documentada pela Riot e pode
  mudar em algum patch; se quebrar, a gente ajusta.
- Ele só mexe na página de runas "Feeh Builds" e no item set "Feeh Builds";
  suas outras páginas/sets ficam intactos.

## Abertura rápida

- O `COMPILAR-E-ABRIR.bat` só compila quando o código mudou; nas outras
  vezes abre o exe direto. Pra forçar recompilar, apague o `FeehBuilds.exe`
  e rode o .bat de novo.
- Os dados do client (campeões, itens, runas, feitiços) ficam em cache no
  `cache-estatico.json` e os ícones/splash na pasta `cache-imagens`: a tela
  abre na hora com o cache e atualiza em segundo plano quando conecta no
  client. Apagar os caches é seguro, eles são recriados.
- O log mostra o tempo de abertura ("Aberto em X ms") e o tempo dos dados
  do client, pra gente medir em vez de chutar.

## Arquivos na pasta do app

- `FeehBuilds.exe` — o app compilado (o atalho da área de trabalho aponta pra ele).
- `builds.json` — suas builds (editor da tela grava aqui).
- `config.txt` — configurações `chave=valor` (inclui lockfile manual e,
  se você quiser, `riotApiKey=`).
- `historico.json` — suas partidas registradas pro pós-jogo.
- `cache-estatico.json` e `cache-imagens/` — caches de abertura rápida
  (pode apagar, são recriados).

## Se algo não funcionar

- **"Client não encontrado"**: seu LoL pode estar instalado em outra pasta.
  Clique em "Apontar lockfile" e selecione o arquivo `lockfile` dentro da
  pasta `League of Legends`.
- **Erro ao compilar**: copia a mensagem da janela preta e me manda.
- **Importação falhou / runa recomendada não veio**: copia as linhas do log
  do app (inclui a linha "Diagnostico runa Riot") e me manda.
- **Overlay não aparece no jogo**: confirma o modo Janela sem bordas e aperta F8.
