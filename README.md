# Feeh Builds 3.0.2 para Windows

## Atualizar pelo aplicativo

Em **Config**, clique em **Verificar atualizações** e confirme a instalação fora de uma partida. Depois que o Feeh reabrir, confira a versão 3.0.2 no canto inferior esquerdo. A atualização pelo app preserva a pasta de dados. Use o assistente de transferência apenas para mudar de pasta.

A versão 1.2.1 corrige a sobreposição dos filtros de rota na tela Pool. Os nove cabeçalhos agora usam os mesmos limites das colunas e a tabela reserva espaço para a barra de rolagem vertical.

Para uma instalação nova, baixe o ZIP do projeto em **Code → Download ZIP** e siga as instruções abaixo.

## Primeira abertura

1. Feche a versão antiga, inclusive na bandeja do Windows.
2. Extraia o pacote inteiro em uma pasta nova e gravável. Evite abrir o arquivo de dentro do ZIP.
3. Para trazer suas edições, histórico, notas e configuração, execute **TRAZER-MEUS-DADOS.bat** antes de abrir o aplicativo e escolha a pasta antiga. A cópia inclui o config.txt e pode conter sua chave da Riot. Mantenha os arquivos no seu PC. O script salva a curadoria recebida em builds.original.json e deixa a pasta antiga intacta. Se preferir testar com as 86 builds originais, pule a cópia.
4. Dê dois cliques em **COMPILAR-E-ABRIR.bat**. O Windows usa o compilador do .NET Framework para gerar o executável local. A primeira abertura requer o compilador C# do Windows. O pacote não traz executável pré-compilado.
5. Se já existe um atalho da versão antiga, ele continua apontando para ela. Depois de conferir a nova versão, abra **CRIAR-ATALHO.bat** na pasta nova para trocar o destino.

## Novidades da versão 3.0.2

- **Treinador IA** mostra a recomendação, o motivo e um exercício para o próximo treino. O placar e os três campeões mais jogados ficam ao lado. O resumo técnico saiu da conversa.
- **Qual campeão priorizar?** compara as taxas de vitória dos campeões com três ou mais jogos na mesma função. Em caso de empate, a amostra maior aparece primeiro. Se houver apenas uma opção, ela aparece como teste. Poucas partidas ainda não provam qual é o seu melhor campeão.
- **O que treinar nas derrotas?** sugere uma revisão de jogada quando ainda faltam dados para identificar um padrão. Se você jogou de suporte em pelo menos metade das partidas com posição conhecida, o terceiro atalho traz visão em vez de farm.
- **Perguntas livres** ganharam seleção automática de modelo, cancelamento e mensagens diferentes para falha de conexão, demora e resposta incompleta. Ajustamos o limite de geração e a solicitação ao Qwen 3.5 para evitar respostas vazias. Se algo falhar, a pergunta continua no campo.

## Novidades da versão 3.0.1

Na 3.0.1, a rolagem da janela move todas as áreas juntas e preserva a posição das habilidades ao alternar as telas em monitores menores.

### Início e navegação

Clique num campeão da sua pool para mudar o destaque. A página mostra resultados de sete dias e atalhos para as últimas partidas. A seta abaixo das opções de tema recolhe a barra lateral. Em janelas pequenas, use a rolagem para acessar o restante da área de trabalho. Em **Mais → Início clássico**, você recupera a tela anterior. Em **Evolução**, passe o mouse sobre os pontos dos gráficos e clique para abrir a partida.

### Central de treino

- **Seleção** compara opções habilitadas para a sua posição. Clique em **Ler lobby** para atualizar as escolhas visíveis ou preencha o rival, sua dupla e outro adversário manualmente. A ordem usa confronto, experiência recente por campeão e posição, sinergia e características do time. A avaliação é uma heurística. Confira a amostra ao lado do campeão e o motivo na linha. Você continua escolhendo no client.
- **Minha meta** começa em Ouro e permite alterar o objetivo. A estimativa considera até 30 partidas em que o app observou uma mudança de exatamente um resultado no registro Solo/Duo entre as leituras do elo. Ela exige 10 medições e média positiva. O saldo por dia e por campeão considera só as leituras disponíveis. Mantenha o app aberto antes e depois da partida. Pontos e datas podem ser aproximados se o client atrasar. Em **Evolução → Treinador** também há horários e resultados depois de duas derrotas.
- **Derrotas** compara vitórias e derrotas nos 30 resultados mais recentes do filtro. O app ignora dados ausentes e mostra a amostra para cada indicador. O foco de treino exige ao menos três derrotas medidas por indicador e duas ocorrências do problema. Comparações misturam filas e não identificam sozinhas a causa de uma derrota.
- **Patch** consulta os catálogos do Data Dragon ao detectar a versão e permite repetir a consulta. A revisão aponta diferenças de preço, receita, atributos, disponibilidade de itens, descrições das runas e estatísticas base em relação à versão 16.24.1. O botão **Notas oficiais** abre as mudanças de habilidades e os demais ajustes de balanceamento. Uma mudança de descrição pode ser apenas tradução. Com o OP.GG ativado, consulte uma build na lista para comparar confrontos com os dados disponíveis. As fontes podem ter amostras diferentes. Confira antes de salvar no editor. Os dados curados das 86 builds continuam na versão 16.24.
- **Treinador IA** usa até 50 partidas recentes com resultado. Os três atalhos funcionam no PC sem o Ollama. Para outras perguntas, abra o Ollama com um modelo instalado e use **Perguntar** ou Enter. Se preferir escolher, clique em **Modelo automático**. Durante a partida, só as dicas locais ficam disponíveis. O app envia ao Ollama no próprio PC a pergunta, um resumo estatístico e a última troca, sem as credenciais do client. A conexão usa o endereço de loopback na porta 11434, sem proxy ou redirecionamento. Evite digitar dados sensíveis. A conversa é temporária e o modelo pode errar.

### Treino e compras

- Em **Plano de jogo → Confronto**, escolha o adversário. Há uma dica de ameaça para cada um dos 84 campeões distintos da pool. O plano combina orientações de função, combos e alguns confrontos personalizados.
- Em **Combos**, vincule um vídeo do seu PC por campeão ou abra uma pesquisa no YouTube. Remover o vínculo mantém o arquivo no disco. A configuração guarda o caminho local, sem copiar nem publicar o vídeo.
- O overlay completo inclui o custo estimado depois dos componentes, a diferença para o saldo e opções de componentes que cabem no orçamento quando a receita está disponível. Alguns itens têm alternativas situacionais. O modo compacto preserva a sequência. Não há compra automática.
- Os dados da revisão ficam em arquivos locais de cache. O atualizador mantém as configurações, o histórico e as edições pessoais. Não envie esses arquivos ao GitHub.

### Verificações da 3.0

O teste em Windows usa partidas simuladas e valida as cinco abas da Central, a navegação, os filtros e as amostras, a cobertura das dicas, as trocas temporárias, os casos de preço e atributos, os cálculos de PDL, o exercício de farm e a exclusão de modelos remotos identificados. A suíte não depende de rede nem abre o jogo. Para conferir a integração real, use uma partida de treino e compare o saldo com a loja.

## Novidades da versão 2.0.0

- **Nebula** é o visual inicial da nova instalação. A atualização mantém sua preferência. Na tela de build, use os atalhos para o plano de jogo, as runas e as compras.
- **Plano de jogo → Confronto** permite selecionar o adversário, comparar resultados, ver dicas por fase e consultar sinergias. A dificuldade depende da amostra disponível. Os campeões sem uma dica específica recebem orientações gerais. Em **Combos**, veja o propósito e a sequência de teclas para treinar manualmente.
- Em **Adaptar build**, escolha uma troca temporária antes de importar. Confira o item que sairá logo abaixo do botão. A sugestão usa categorias estimadas pela composição revelada. Vale uma troca por vez e você pode desfazê-la. O arquivo de builds continua intacto. A aba **OP.GG** permite comparar sequências por popularidade ou vitórias quando a integração estiver ativa e houver dados para a função.
- **Guia de compras → Overlay compacto** reduz o painel durante a partida. A versão completa também explica os motivos. O painel usa o inventário para exibir a próxima etapa, os componentes e a estimativa de ouro quando a receita está disponível. Confira o farm por minuto e a habilidade prevista para o nível na ordem da build.
- **Pool** dá prioridade às posições do client e diferencia suporte de ADC. Uma rota inferior sem função identificada no histórico da partida pode ficar sem classificação. O app considera a função predominante e evita mostrar counters de outra rota.
- **Evolução** reúne as partidas locais e o histórico recente que o client disponibilizar, com duração a partir de cinco minutos. Filtre por campeão e período. Os gráficos usam até 30 registros válidos. Clique na meta de elo para alterá-la. O gráfico de PDL precisa de leituras salvas ao jogar com o app aberto. A distância até a meta é aproximada.
- **Treinador** agrupa resultados por campeão, confronto, dupla, combinação de até três itens finais e horário de início. Compare também as partidas após duas derrotas consecutivas. As comparações só aparecem com pelo menos três resultados por grupo. O tamanho da amostra e a duração das partidas podem influenciar as taxas.
- **Partida** compara os dados disponíveis com seu histórico e sugere uma meta de treino. O índice é uma média de metas locais para a função. Exige KDA, rota e ao menos outra métrica válida. As mortes no início usam a última leitura disponível entre 9 e 10 minutos. Dados ausentes aparecem como traços.

## Runas e compras

- Abra uma build e clique em **Entender runas** ou diretamente em uma runa. Cada linha explica o efeito e o motivo da escolha. As 86 builds originais têm uma dica própria para a runa principal. As outras runas usam explicações por efeito, com exemplos específicos adicionais, incluindo a página inteira do Jhin. Selecionar outra runa no guia só abre a explicação.
- Em **Guia de compras**, confira os itens iniciais, a sequência numerada de itens finais e as alternativas. A ordem segue a build salva, começando pelos essenciais e completando até seis itens. Use **Editar build** para mudar sua sequência. Para o Jhin, o guia também compara Lembrete Mortal e Lembranças do Lorde Dominik. Essa opção extra só aparece na consulta. A curadoria original e a lista importada continuam intactas.
- Na partida, com o overlay ligado, o cartão indica os próximos dois itens finais e por que estão no plano. Ele confere o inventário do seu personagem. Uma consulta a outro campeão não muda o plano vinculado. O guia fica oculto se o jogador ou o inventário não puderem ser confirmados. Escolha suas compras na loja. A ferramenta não compra nada.
- A estimativa usa o custo total e os componentes informados pelo Data Dragon para o patch detectado. Cada cópia no inventário é descontada uma vez. Sem uma receita compatível, o guia usa o total conhecido e o saldo disponível. Descontos, vendas e substituições podem alterar o valor. Confirme o preço na loja. Botas completas, evoluções de suporte e algumas opções de penetração são tratadas como alternativas. Um item vendido pode voltar à fila.
- Para ouvir as etapas, marque **Ler as etapas em voz alta durante o jogo** no guia de compras. A opção vem desligada e procura uma voz em português do Brasil no Windows via SAPI. Se ela não estiver instalada, tenta usar a voz padrão. A pronúncia depende da voz instalada. O aplicativo tenta falar uma vez a cada mudança de etapa. Desmarque para interromper.
- As explicações são locais e usam a curadoria 16.24 e os dados estáticos 16.24.1. Nomes e imagens podem vir do client e do Data Dragon. Itens de outros patches ou edições podem ficar sem explicação. As porcentagens não foram atualizadas a partir das capturas de tela.

### Verificação rápida no modo de treino

Escolha Jhin ADC. Abra **Entender runas** e selecione Agilidade nos Pés. Depois confira **Guia de compras**. Na build original, fechar Húbris deve mostrar Dançarina Fantasma e, em seguida, Gume do Infinito. Compre a Dançarina e confira a mudança de etapa. Compare o preço total com a loja. Se ativar a leitura por voz, confira se ela só se repete ao mudar de etapa.

## Como usar

- Em **Visual**, no canto inferior esquerdo, alterne entre Hextech (variantes primeiro), Nebula (itens primeiro) e Jade (runas primeiro). A escolha fica no config.txt. A primeira instalação usa Nebula.
- Busque Jhin, abra **Ver todos** e compare os confrontos no patch da curadoria. Os percentuais vêm da amostra incluída, sem estimar sua chance individual. O OP.GG online começa desligado. As 86 builds do pacote são da curadoria 16.24, sem recoleta.
- Em **Editar build**, escolha uma etapa, busque um item e dê dois cliques para adicionar. O botão Desfazer item retira o último ID daquela etapa. Salve para gravar em builds.json. A cópia anterior fica em builds.json.bak. Os campos de runas e feitiços ainda usam IDs. Para os nomes completos e as imagens, abra o client e aguarde a sincronização. Sem imagens, aparecem iniciais, nomes curtos ou IDs.
- Na primeira partida, prefira o modo de treino. Confira a página de runas e os itens no client. A troca de feitiços ocorre apenas na seleção. A aceitação de partida é manual. Para o overlay, experimente o modo janela sem bordas. F8 alterna a exibição e F9 alterna a passagem de cliques.
- Depois de uma partida, abra Histórico para conferir o placar. Se algo faltar, consulte Registro. Nunca envie config.txt, lockfile, tokens ou chaves para diagnóstico.

## O que foi testado

O C# 5 compilou com o BAT no Windows. O teste WinForms abriu as 86 builds, conferiu os três temas, as nove runas, os 18 níveis e a separação entre as telas. A área útil de referência foi de 1440 × 860 em um monitor de 1440 × 900. Em janelas menores o painel permite rolagem. Os testes geram capturas em uma pasta temporária, com o client desconectado e uma partida simulada. A versão também foi testada sem cache. O teste simula a identificação de jogadores de mesmo nome, a sequência de compras, o fim da lista e a indisponibilidade do inventário. A suíte também simula componentes repetidos, conflitos de posição, trocas reversíveis e 18 partidas para o treinador e os gráficos. A reprodução de áudio e o funcionamento em partida real ainda precisam ser conferidos no computador de jogo. O teste desliga as tarefas de rede, a bandeja e os atalhos globais.

As respostas do client foram simuladas para validar importação e leitura do pós-partida. A conexão com sua conta, o overlay no jogo, a escala específica do seu Windows e o ciclo completo de atualização remota ainda precisam de validação no seu PC. O ícone foi redesenhado porque a versão pública continha só os arquivos de texto do aplicativo.

## Atualização e desenvolvimento

- A versão 1.1.4 foi preparada a partir do código público 1.1.3. O endereço de atualização permanece o configurado pelo usuário. A primeira aceitação de uma nova versão ativa as próximas atualizações automáticas, opção disponível nas configurações.
- O app limita a uma instância por sessão. A atualização prepara uma cópia em pasta .feeh-*, confere a versão do fonte e compila antes de trocar os arquivos. O marcador de tentativa bloqueia uma repetição automática da mesma versão. Para tentar de novo use Config. A confirmação depende da abertura da nova versão. O instalador tenta restaurar os arquivos anteriores se a troca ou o início do processo falhar. Uma falha posterior do novo processo não dispara essa restauração. O instalador não altera builds.json, histórico, configuração ou notas. As pastas de preparação podem conter backups.
- O fluxo .github/workflows/windows.yml está pronto para o repositório. Ele roda o validador Python, o mesmo BAT de produção em modo de compilação e os testes de interface. Só gera o artefato após os testes passarem. Para proteger a atualização via main, o repositório precisa exigir o teste windows antes da mesclagem e restringir push direto. O fluxo sozinho não bloqueia um push para main.
- Teste local de desenvolvimento em uma cópia limpa do projeto Windows, com Python 3.12 disponível apenas para o validador.

```powershell
python -X utf8 tests/validate.py
.\COMPILAR-E-ABRIR.bat --somente-compilar
.\tests\testar.ps1
```

## Histórico recebido do projeto

As instruções de versões antigas abaixo são mantidas como registro. Para a versão 3.0.2 siga as orientações acima.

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
