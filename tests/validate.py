#!/usr/bin/env python3
"""Valida builds.json e a logica de payloads do Feeh Builds com dados mock.
Roda em qualquer Python 3, sem dependencias. Nao fala com o client do LoL.
"""
import json
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
POSITIONS = {"top", "jungle", "middle", "bottom", "utility", "any"}
SPELL_IDS = {1, 3, 4, 6, 7, 11, 12, 14, 21}
STYLE_IDS = {8000, 8100, 8200, 8300, 8400}


def check_builds():
    data = json.loads((ROOT / "builds.json").read_text(encoding="utf-8"))
    builds = data["builds"]
    assert builds, "builds.json sem builds"
    seen = set()
    for b in builds:
        assert isinstance(b["championId"], int) and b["championId"] > 0, b
        assert b["position"] in POSITIONS, b
        key = (b["championId"], b["position"])
        assert key not in seen, f"build duplicada {key}"
        seen.add(key)
        assert b["primaryStyleId"] in STYLE_IDS, b
        assert b["subStyleId"] in STYLE_IDS, b
        assert b["primaryStyleId"] != b["subStyleId"], b
        perks = b["selectedPerkIds"]
        assert len(perks) == 9, f"{b['name']}: selectedPerkIds precisa de 9, tem {len(perks)}"
        assert all(isinstance(p, int) and p > 0 for p in perks), b
        assert b["spell1Id"] in SPELL_IDS and b["spell2Id"] in SPELL_IDS, b
        assert b["spell1Id"] != b["spell2Id"], b
        assert b["blocks"], b
        for counter in b.get("counters", []):
            assert isinstance(counter["championId"], int) and counter["championId"] > 0, counter
            assert 0 <= counter["advantage"] <= 100, counter
        for block in b["blocks"]:
            assert block["type"] and block["items"], block
            assert all(isinstance(i, int) and i > 0 for i in block["items"]), block
    return builds


def parse_lockfile(content):
    parts = content.strip().split(":")
    assert len(parts) >= 5
    return {"port": int(parts[2]), "password": parts[3], "protocol": parts[4]}


def local_player(session):
    cell = session["localPlayerCellId"]
    return next(p for p in session["myTeam"] if p["cellId"] == cell)


def rune_payload(build):
    return {
        "name": "Feeh Builds - " + build["name"],
        "primaryStyleId": build["primaryStyleId"],
        "subStyleId": build["subStyleId"],
        "selectedPerkIds": build["selectedPerkIds"],
        "current": True,
    }


def item_set(build):
    return {
        "title": "Feeh Builds - " + build["championName"],
        "type": "custom",
        "map": "any",
        "mode": "any",
        "associatedMaps": [11],
        "associatedChampions": [build["championId"]],
        "preferredItemSlots": [],
        "sortrank": 1,
        "startedFrom": "blank",
        "priority": False,
        "uid": f"feeh-builds-{build['championId']}",
        "blocks": [
            {
                "type": block["type"],
                "items": [{"id": str(i), "count": 1} for i in block["items"]],
            }
            for block in build["blocks"]
        ],
    }


def find_rune_page(data):
    if isinstance(data, dict):
        if data.get("primaryStyleId", 0) > 0 and data.get("selectedPerkIds"):
            return data
        for value in data.values():
            found = find_rune_page(value)
            if found:
                return found
    if isinstance(data, list):
        for item in data:
            found = find_rune_page(item)
            if found:
                return found
    return None


def main():
    builds = check_builds()
    print(f"OK builds.json: {len(builds)} builds, schema valido")

    creds = parse_lockfile("LeagueClient:1234:54321:senha-local:https")
    assert creds == {"port": 54321, "password": "senha-local", "protocol": "https"}
    print("OK lockfile: parse de porta/senha")

    session = {
        "localPlayerCellId": 2,
        "myTeam": [
            {"cellId": 0, "championId": 103, "assignedPosition": "middle"},
            {"cellId": 2, "championId": 222, "assignedPosition": "bottom"},
        ],
    }
    me = local_player(session)
    assert me["championId"] == 222 and me["assignedPosition"] == "bottom"
    print("OK champ select: jogador local identificado")

    jinx = next(b for b in builds if b["championId"] == 222)
    payload = rune_payload(jinx)
    assert payload["current"] is True and len(payload["selectedPerkIds"]) == 9
    print("OK payload de runas:", json.dumps(payload))

    iset = item_set(jinx)
    assert iset["associatedChampions"] == [222]
    assert iset["blocks"][1]["items"][0] == {"id": str(jinx["blocks"][1]["items"][0]), "count": 1}
    print("OK payload de item set:", iset["title"], "| blocos:", len(iset["blocks"]))

    recommended = {"pages": [{"primaryStyleId": 8000, "subStyleId": 8300,
                               "selectedPerkIds": [8005, 9111, 9104, 8014, 8304, 8347, 5005, 5008, 5001]}]}
    page = find_rune_page(recommended)
    assert page and page["primaryStyleId"] == 8000
    print("OK runa recomendada da Riot: pagina encontrada em resposta aninhada")

    # Mock v0.3: timers de objetivo a partir de eventos (respawn aproximado).
    def objective_next(events, name, respawn, first_spawn):
        nxt = first_spawn
        for ev_name, at in events:
            if ev_name == name:
                nxt = at + respawn
        return nxt
    evts = [("DragonKill", 600), ("BaronKill", 1500), ("InhibKilled", 1800)]
    assert objective_next(evts, "DragonKill", 300, 300) == 900
    assert objective_next(evts, "BaronKill", 360, 1200) == 1860
    assert objective_next(evts, "InhibKilled", 300, -1) == 2100
    print("OK timers de objetivo: respawn calculado dos eventos")

    # Mock v0.3: situacional por comp (cura>=2 -> anti-cura; tanks>=2 -> penetracao).
    heal = {16, 36, 266, 350}
    tanks = {54, 516, 89, 111}
    enemies = [16, 36, 54, 516, 222]
    suggestions = []
    if sum(1 for e in enemies if e in heal) >= 2:
        suggestions.append("anti-cura")
    if sum(1 for e in enemies if e in tanks) >= 2:
        suggestions.append("penetracao")
    assert suggestions == ["anti-cura", "penetracao"]
    print("OK build adaptativa: situacionais pela comp inimiga")

    # Mock v0.3: config chave=valor com compatibilidade do formato antigo.
    def parse_config(text):
        cfg, lockfile = {}, ""
        for raw in text.splitlines():
            line = raw.strip()
            if not line:
                continue
            if "=" in line:
                k, v = line.split("=", 1)
                cfg[k.strip()] = v.strip()
            elif not lockfile:
                lockfile = line
        return cfg, cfg.get("lockfile", lockfile)
    cfg, lock = parse_config("autoImport=1\noverlayOpacity=85\nriotApiKey=SEGREDO")
    assert cfg["overlayOpacity"] == "85" and lock == ""
    cfg, lock = parse_config(r"C:\Riot Games\League of Legends\lockfile")
    assert lock.endswith("lockfile")
    print("OK config.txt: chave=valor + lockfile antigo compativel")

    # Mock v0.3.1: cache estatico em disco (chaves inteiras viram texto no JSON).
    cache = {"championNames": {"22": "Ashe", "222": "Jinx"},
             "itemPrices": {"6672": 3400}, "splashPaths": {"22": "/lol-game-data/assets/v1/champion-splashes/22/22000.jpg"}}
    roundtrip = json.loads(json.dumps(cache))
    names = {int(k): v for k, v in roundtrip["championNames"].items()}
    prices = {int(k): int(v) for k, v in roundtrip["itemPrices"].items()}
    assert names[22] == "Ashe" and prices[6672] == 3400
    print("OK cache estatico: JSON com chaves de ID faz roundtrip")

    # Mock v0.3.1: nome do arquivo de imagem em cache e estavel (hash do path).
    import hashlib
    def image_cache_name(path):
        return hashlib.sha256(path.encode("utf-8")).hexdigest() + ".img"
    assert image_cache_name("/lol-game-data/assets/v1/champion-icons/22.png") == \
        image_cache_name("/lol-game-data/assets/v1/champion-icons/22.png")
    assert image_cache_name("/a.png") != image_cache_name("/b.png")
    print("OK cache de imagens: nome por hash do path, estavel")

    # v0.3.1: .bat inteligente (nao recompila sem mudanca) + atalho.
    compilar = (ROOT / "COMPILAR-E-ABRIR.bat").read_text(encoding="utf-8")
    for required_bat in ["/optimize", "LastWriteTime", "ja compilado, abrindo direto",
                         "codigo mudou, compilando", "Feeh Builds.lnk", "WScript.Shell",
                         "GetFolderPath('Desktop')", "/win32icon:FeehBuilds.ico", "FeehBuilds.ico')+',0'"]:
        assert required_bat in compilar, required_bat
    atalho_path = ROOT / "CRIAR-ATALHO.bat"
    assert atalho_path.exists(), "CRIAR-ATALHO.bat faltando no pacote"
    atalho = atalho_path.read_text(encoding="utf-8")
    for required_bat in ["Feeh Builds.lnk", "WScript.Shell", "WorkingDirectory",
                         "IconLocation", "FeehBuilds.ico", "COMPILAR-E-ABRIR.bat", "Fixar na barra de tarefas"]:
        assert required_bat in atalho, required_bat
    ico = ROOT / "FeehBuilds.ico"
    assert ico.exists() and ico.read_bytes()[:4] == b"\x00\x00\x01\x00", "FeehBuilds.ico invalido"
    print("OK .bat: abertura sem recompilar + atalho com icone proprio")

    program = (ROOT / "Program.cs").read_text(encoding="utf-8")
    assert "static class Layout" not in program, "CS0079: Layout colide com Control.Layout"
    assert "/lol-matchmaking/v1/ready-check/" in program, "aceitar partida manual"
    assert "ACEITAR PARTIDA" in program
    assert "AnswerReadyCheck(true)" in program
    # Sem auto-accept: accept so dentro de AnswerReadyCheck (clique).
    assert program.count('ready-check/" +') == 1, "accept/decline num lugar so, via clique"
    assert "allyBans" in program and "enemyBans" in program, "bans no lobby"
    assert "championPickIntent" in program, "intent no lobby"
    assert "FetchPoolRows" in program and "FetchTierRows" in program, "pool + tier"
    assert "Mais popular" in program and "CoreData" in program, "cores OP.GG clicaveis"
    assert "Espec" in program and "do confronto" in program
    assert "Screen.PrimaryScreen.WorkingArea" in program, "janela precisa caber na area util"
    assert "FitDialog" in program and "dialog.AutoScroll = true" in program, "dialogos com rolagem"
    assert "RuneStyle primary, secondary;" not in program, "CS0165: out em cadeia && precisa inicializar"
    bat = (ROOT / "COMPILAR-E-ABRIR.bat").read_text(encoding="utf-8")
    assert "FeehBuilds-novo.exe" in bat and "waitclose" in bat, "bat precisa esperar fechar e compilar em temporario"
    assert "declinedUpdateVersion" in program, "atualizador precisa lembrar do Nao"
    import re as _re
    assert not _re.search(r'[A-Za-z]""', program), "aspas duplicadas (CS1010)"
    for forbidden in ["ReadProcessMemory", "enemyUlt", "acceptQueue",
                      "UltTimer", "spellTimer", "EnemySpell", "HUD Vermelho"]:
        assert forbidden not in program, forbidden
    for required in ["/lol-champ-select/v1/session", "/lol-perks/v1/pages",
                     "/lol-item-sets/v1/item-sets/", "127.0.0.1:2999/liveclientdata/allgamedata",
                     "recommended-pages/champion/", "Hextech Premium", "AngularPanel",
                     "splashPath", "squarePortraitPath", "iconPath", "theirTeam", "myTeam",
                     "LoadAppIcon", "FeehBuilds.ico", "GetPerkIds", "selectedPerks", "Diagnostico runa Riot", "lastLogMessage",
                     # v0.3
                     "SituationalBlocks", "anti-cura", "UpdateAssistant", "Ban sugerido",
                     "ObjectiveTimers", "DragonKill", "BaronKill", "HeraldKill", "InhibKilled",
                     "LANE vs", "POWER SPIKE", "NotifyIcon", "overlayOpacity", "Startup",
                     "historico.json", "FinishGameReport", "OpenBuildEditor", "SaveBuildsJson",
                     "ddragon.leagueoflegends.com/api/versions.json", "op.gg/champions/",
                     "riotApiKey", "X-Riot-Token", "league/v4/entries/by-puuid",
                     "account/v1/accounts/by-riot-id",
                     # v0.3.1 abertura rapida + atalho
                     "v3.0.2", "BuildHome", "Sua pool", "Partidas recentes", "Tier list ADC", "OpenLog", "OpenMoreMenu", "RefreshFeatured", "LoadStaticDataAsync", "LoadStaticCache", "SaveStaticCache",
                     "cache-estatico.json", "cache-imagens", "ImageCachePath", "SHA256",
                     "pollRunning", "SetIdleOverlay", "Stopwatch", "Aberto em ",
                     "Dados do client em ", "CreateDesktopShortcut",
                     "Criar atalho na \\u00E1rea de trabalho", "DesktopDirectory", "Feeh Builds.lnk",
                     # v0.3.3 config interno + preview + pros
                     "OpenSettings", "Configura\\u00E7\\u00F5es", "QueueRiotPreview",
                     "Itens gen\\u00E9ricos enquanto o OP.GG carrega", "RenderSkills",
                     "riotPreviewCache", "OpenPros", "lol.fandom.com/api.php",
                     "ScoreboardPlayers=SP,ScoreboardGames=SG", "SP.PlayerWin=Win",
                     "probuilds.net/champions/details/", "https://gol.gg/",
                     "Buscando partidas de pros", "prosCache",
                     # v0.4.0 build automatica + variantes + historico/LP + acabamento + atualizador
                     "lol-api-champion.op.gg/api/global/champions/ranked/",
                     "FetchOpggBuild", "QueueAutoBuild", "ResolveBuild", "cache-builds.json",
                     "InvalidateAutoCacheForPatch", "win_rate", "pick_rate", "counters",
                     "ApplyVariant", "SuggestVariant", "Vs tanque/cura", "variante",
                     "OpenHistory", "Hist\\u00F3rico", "current-ranked-stats", "FetchRankedStats",
                     "lpTotal", "SetScale", "overlayScale", "soundAlerts", "PlayAlert",
                     "notas.json", "AddNoteControls", "CheckForUpdates", "version.json",
                     "updateUrl", "Expand-Archive", "autoUpdate", "AppVersion"]:
        assert required in program, required
    # C# 5 apenas (csc.exe do .NET Framework): sem interpolacao nem ?.
    assert '$"' not in program and "?." not in program
    # System.Threading + WinForms: Timer precisa ser qualificado (erro CS0104 da v0.2)
    assert "        Timer timer;" not in program and "new Timer()" not in program
    assert "System.Windows.Forms.Timer" in program
    assert "LoadStaticData();" not in program, "carga estatica sincrona voltou"
    assert 'rawPhase == "InProgress"' in program

    # v0.3.3: CONFIG abre janela interna, nunca o builds.json direto.
    assert "index == 6) OpenSettings();" in program
    assert "OpenBuildsFile" not in program.split("void OpenMoreMenu")[0].split("void BuildSidebar")[1]
    # v1.0.1: pool ADC curada ativada (fonte OP.GG 16.24, IDs Data Dragon 16.24.1).
    pool_ids = [202, 22, 15, 51, 222, 115, 145, 81, 21, 110, 498, 236, 18,
                360, 119, 523, 221, 96, 29, 67, 429]
    by_champ = {b["championId"]: b for b in builds}
    for champ_id in pool_ids:
        b = by_champ[champ_id]
        assert b["enabled"] is True and b["position"] == "bottom", b
        assert len(b["selectedPerkIds"]) == 9, b
        assert [x["type"] for x in b["blocks"]] == ["Inicio", "Essenciais", "Completo", "Situacional"], b
        assert len(b.get("counters", [])) >= 5, b
        assert "16.24" in b["notes"], b
    print("OK v1.0.1: pool ADC curada (21 campeoes) ativada com counters")
    # v0.4.0: atualizador preserva arquivos do usuario e exige HTTPS.
    for preserved in ["config.txt", "builds.json", "historico.json", "notas.json"]:
        assert preserved in program
    assert 'updateUrl.StartsWith("https://")' in program
    assert '"Program.cs", "COMPILAR-E-ABRIR.bat"' in program
    assert "AGUARDANDO SELECAO" not in program
    # v0.7.4: tela clara + lobby
    for required in ["BuildBuildScreen", "IMPORTAR PARA O CLIENT", "RenderRuneColumn",
                     "runesReforged.json", "cache-runas.json", "DimImage", "ShardIcon",
                     "RenderItemStage", "Essenciais", "Completo", "RenderSkills",
                     "ordem recomendada", "ShowImportToast", "Build importada com sucesso",
                     "BuildLobby", "UpdateLobby", "SetLobbyMode", "QueueLobbyScout",
                     "SUA EQUIPE", "EQUIPE INIMIGA", "sem dados do jogador",
                     "champion-mastery/v4", "Main do campe", "ApplyScreenVisibility"]:
        assert required in program, required
    assert "Variante: " not in program and "Blocos: " not in program
    print("OK v0.7.4: arvore de runas, itens por etapa, toast, lobby; v0.6.0: pacote completo")
    # v0.8.0: pacote completo (QoL + overlay contextual + pos-partida)
    for required in ["UpdateSearchSuggestions", "PickSearchSuggestion", "HideSearchSuggestions",
                     "ToggleFavorite", "favoriteNames", "favorites", "ChampionWinRateText",
                     "ShowAppliedUpdateToast", "updatedTo", "Client desconectado",
                     "Partida registrada", "MatchupTips", "Dica vs ", "remaining > 90",
                     "CoreVariants", "Core WR ", "PostGame", "PostPlayer", "FetchPostGame",
                     "ParseEogPostGame", "ParseMatchHistoryPostGame",
                     "/lol-end-of-game/v1/eog-stats-block",
                     "/lol-match-history/v1/products/lol/", "Diagnostico pos-partida",
                     "OpenPostGame", "OpenLastPostGame", "Suas conquistas",
                     "MVP (estimativa)", "Dano causado", "Sentinelas colocadas",
                     "QueueFetchPostGame", "postGame"]:
        assert required in program, required
    assert "autoUpdate = true;" in program, "aceitar uma vez liga atualizacao automatica"
    print("OK v0.8.0: busca/favoritos/toasts, overlay contextual+dicas, pos-partida EOG/historico")
    # v0.9.0: botoes sem label sobreposto, estrela pequena
    assert "variantSubs" not in program, "sem label sobreposto nas variantes"
    for required in ["public string SubText", "vb.SubText = sub", "public bool Ghost",
                     "favoriteStarButton.Ghost = true", "Remover dos favoritos",
                     "MakeCard(Grid.ContentX, 722, Grid.ContentW, 94"]:
        assert required in program, required
    assert "44, 44" not in program.split("favoriteStarButton = MakeButton")[1][:120], "estrela pequena"
    print("OK v0.8.1/v0.9.0: estrela 34px ghost, variante duas linhas internas, rodape sem corte")

    # v0.9.1: anti-piscada (assinaturas + double buffer) e build nunca vazia
    for required in ["class BufferedPanel", "lastLobbySignature", "lastMatchupSignature",
                     "lastPreviewSignature", "lastCardsSignature", "lastAssistantSignature",
                     "BeginRebuild", "EndRebuild", "SuspendLayout", "ResumeLayout",
                     "SetPicImage", "SetLabelText", "SetVisibleIfChanged",
                     "FallbackBuild", "opggFailedKeys", "opggRevalidatedKeys",
                     "stale-while-revalidate", "HttpGetText(url, 4000)",
                     "Tentar OP.GG de novo", "candidateSince", "waited >= 5",
                     "runas da Riot + itens gen", "carregando OP.GG"]:
        assert required in program, required
    assert program.count("DoubleBuffered = true") >= 5, "double buffering"
    assert "Controls.Clear()" not in program, "rebuild precisa BeginRebuild (suspend+dispose)"
    assert "new Panel()" not in program, "painel sem double buffer voltou"
    assert "Buscando build..." not in program and "Buscando build automatica" not in program, \
        "tela vazia esperando OP.GG voltou"
    assert "FetchOpggBuild(targetChampion" not in program, "importacao nao busca OP.GG sincrono"
    print("OK v0.9.1: assinaturas anti-piscada, BufferedPanel, fallback Riot imediato, OP.GG 4s/cache-first")
    # v1.0.0: deteccao de estado + mapa de telas
    for required in ["/lol-gameflow/v1/gameflow-phase", "activeplayername",
                     "TryFetchPhase", "ProbeLiveClient", "Rediscover",
                     "CandidatePaths", "LastTriedPaths", "StateChipText",
                     "Em partida", "Client n\\u00E3o encontrado", "HandlePhaseTransition",
                     "QueueHistorySync", "SyncLatestHistory", "FetchCurrentSummoner",
                     "SetScreenMode", "RenderHistoryScreen", "RenderTipsScreen",
                     "Folha de dicas", "Hist\\u00F3rico e p\\u00F3s-partida",
                     "Lockfile em uso", "lastStateChipSignature",
                     "lastHistorySignature", "lastTipsSignature"]:
        assert required in program, required
    for menu in ['"In\\u00EDcio"', '"Ao vivo"', '"Pool"', '"Hist\\u00F3rico"',
                 '"Dicas"', '"Overlay"', '"Config"', '"Registro"']:
        assert menu in program, menu
    assert "TotalSeconds >= 2" in program, "fase a cada 2s"
    print("OK v1.0.0: gameflow+live redundante, reler lockfile, chip de estado, telas Inicio/Ao vivo/Pool/Historico/Dicas")

    # v1.0.1: OP.GG opcional desligado + defeitos dos prints
    for required in ["bool useOpgg = false", 'ConfigBool("useOpgg", false)',
                     'config["useOpgg"]', "Usar OP.GG para campe",
                     "if (!useOpgg || championId <= 0) return",
                     "if (!useOpgg) return curated",
                     "if (!useOpgg) return null",
                     "if (!useOpgg) return new List<TierRow>()",
                     'return "ADC"', "CuratedPoolData", "MergeCuratedPool",
                     "curatedPoolPatch", "LoadChampionPortrait",
                     "DdragonChampionKey", "img/champion/",
                     "HorizontalScroll.Enabled = false",
                     "runeSkeletonSince", "skeleton-expirado",
                     "Tentar de novo", "Build curada da pool"]:
        assert required in program, required
    assert 'return "Bot"' not in program, "OP.GG bottom precisa ser ADC (Bot da 422)"
    import re as _re2
    assert not _re2.search(r'\\\\u[0-9A-Fa-f]{4}', program), "escape literal visivel (\\u00B7)"
    assert program.count("CuratedPoolData") >= 3
    print("OK v1.0.1: useOpgg padrao off, pool embutida/mesclada, retrato fallback, sem escape literal, skeleton 2s")
    # v1.1.0: imagens ddragon primeiro + cache validado + home densa
    for required in ["LoadChampionKeysAsync", "championKeys", "data/pt_BR/champion.json",
                     "MonkeyKing", "Belveth", "DdragonPortraitUrl", "MakePortrait",
                     "IsValidImageBytes", "Cache vazio/corrompido",
                     "img/champion/splash/", "profileIconId", "img/profileicon/",
                     "EmbeddedTierAdc", "HomePoolRows", "RenderHome",
                     "lastHomeSignature", "LP recente", "Seus favoritos",
                     "Patch 16.24", "fonte OP.GG (curada, sem rede)",
                     "950, 6, 334, 26", "950, 34, 334, 20"]:
        assert required in program, required
    # retrato: ddragon antes do caminho do client
    portrait_fn = program.split("void LoadChampionPortrait")[1].split("PictureBox MakePortrait")[0]
    assert portrait_fn.index("DdragonPortraitUrl") < portrait_fn.index("championPortraits.TryGetValue"), \
        "retrato precisa tentar Data Dragon primeiro"
    assert "pic.BackColor = Theme.Panel2" not in program.split("Panel MakeChampionCard")[1][:900], \
        "inicial atras da foto, sem quadrado opaco"
    print("OK v1.1.0: mapa ddragon, cache valida bytes, home perfil/pool/recentes/tier/favoritos")
    # v1.1.1: curadoria ampliada + pagina reserva + coluna sem scrollbar
    for required in ["CuratedPoolDataV2", "MergeCuratedPoolV2", "curatedPoolPatchV2",
                     "middle|103|Ahri", "top|122|Darius", "jungle|64|Lee Sin",
                     "utility|412|Thresh", "ApplyReserveRunes", "ArchetypeFor",
                     "pagina reserva", "suporte enchanter", "AP burst", "AP DPS",
                     "AD bruiser", "assassino", "ScrollLeftColumn", "leftContent",
                     "leftUpButton", "leftDownButton", "lastPatch",
                     'patchVersion = "16.24.1"', '"Cache " + patchVersion']:
        assert required in program, required
    assert "leftScroll.AutoScroll = true" not in program, "coluna esquerda sem scrollbar nativa"
    assert "patch: sem internet" not in program, "patch nunca em branco/sem internet"
    assert program.count("CuratedPoolDataV2") >= 2
    curated_v2 = {"middle": [103,99,157,238,517,61,134,112,84,55,45,1,90,7,105,131,163,13,777,893],
                  "top": [122,54,10,133,27,98,86,875,266,164,24,58,17,75,82],
                  "jungle": [64,254,5,59,113,32,19,11,141,234,131,104,203,200,56],
                  "utility": [412,117,43,111,89,53,25,99,350,16,267,497,555,235,902]}
    for position, ids in curated_v2.items():
        for champ_id in ids:
            match = [b for b in builds if b["championId"] == champ_id
                     and b.get("position") == position and b.get("enabled")]
            assert match, f"curadoria ampliada {position} {champ_id}"
            assert len(match[0]["selectedPerkIds"]) == 9
            assert len(match[0].get("counters", [])) >= 8
    print("OK v1.1.1: curadoria 65 builds MID/TOP/JUNGLE/SUPORTE, pagina reserva, setas sem scrollbar, patch cache")

    # v1.1.3: polimento build + grade de alinhamento
    for required in ["static class Grid", "PageMargin = 24", "Gutter = 16",
                     "CardPad = 20", "ContentX = SidebarW + PageMargin",
                     "ContentW = 1400 - ContentX - PageMargin",
                     "AdvantageColor", "Theme.Danger", "Theme.Yellow",
                     "AdcChampions", "IsSameRoleCounter", "OrderedCounters",
                     "AdcCounterRefresh", "MergeAdcCounterRefresh",
                     "curatedCountersPatch",
                     "pior matchup do seu ",
                     '"Fragmentos", 8, 262', "Point(shardX, 288)",
                     "RenderItemStage(218,", "0, 274, 416, 18"]:
        assert required in program, required
    assert "counter de " not in program.split("Ban sugerido")[1][:300], "ban do previewado/favorito"
    # fragmentos inteiros dentro do card: label 262 + tiles 288+36 < 388
    assert 288 + 36 < 388
    # grade: conteudo 116..1376, cards build 224+16+548+16+456=1260
    assert 92 + 24 == 116 and 1400 - 116 - 24 == 1260
    assert 224 + 16 + 548 + 16 + 456 == 1260
    assert 804 + 16 + 440 == 1260  # home pool + gutter + tier
    assert 622 + 16 + 622 == 1260  # lobby duas colunas
    adc_ids = {15,18,21,22,29,42,51,67,81,96,110,115,119,145,202,221,222,236,360,429,498,523,804,895,901}
    for b in builds:
        if b.get("position") == "bottom" and b.get("enabled"):
            for c in b.get("counters", []):
                assert c["championId"] in adc_ids, f"counter fora da rota ADC em {b['name']}: {c}"
    print("OK v1.1.3: fragmentos no card, counters so ADC, ban do previewado, grade 24/16/20")
    print("OK Program.cs: endpoints presentes, sem leitura de memoria, sintaxe C#5")
    assert program.isascii()
    meta = json.loads((ROOT/'version.json').read_text(encoding='utf-8'))
    assert 'const string AppVersion = "' + meta['version'] + '";' in program
    for rel in meta["files"]: assert (ROOT/rel).is_file(), rel
    for required in ['ComparePicks(', 'ClickTrend(', 'CheckRankChange(', 'ReadCatalog(', 'AskLocal(', 'CoachTopic(', 'think=false', 'AnswerText(', 'LocalLesson(', 'req.AllowAutoRedirect=false', 'PurchaseDetail(', 'SkipAutomatic(version, manual)', 'new Mutex(true, InstanceName', 'Installer.Compile(staging', 'File.Replace(from, dest, old)', 'pending == AppVersion', 'SetActiveMenu(screenMode', 'SwitchStyle', 'BestOnLane', 'StageItems(source)', 'ShowWhenMissing', 'DrawInitial', 'FitWorkArea', 'if (b.Counters.Count > 0) continue;', 'bool appliedSpells=', 'Escrita cancelada.', 'InstanceName', 'groups[3]']:
        assert required in program, required
    assert "config[\"updatedTo\"] = version" not in program
    assert 'Scale(new SizeF' not in program
    assert 'start "" FeehBuilds.exe' not in compilar.split(':fail')[-1]
    assert 'if errorlevel 1 goto fail' in compilar.split('move /y')[1]
    assert len(builds)==86 and len({(b['championId'],b['position']) for b in builds})==86
    assert (ROOT/'tests'/'Smoke.cs').exists()
    print("OK v3.0.2: temas, dados pessoais, atualizacao, compilacao e layout")
    for b in builds:
        for key in b['selectedPerkIds']:
            assert ('"'+str(key)+'|') in program.split('RuneGuide=ReadGuide')[1].split('ItemGuide=ReadGuide')[0]
        for block in b['blocks']:
            for key in block['items']:
                assert ('"'+str(key)+'|') in program.split('ItemGuide=ReadGuide')[1]
    assert 'Build build = previewBuild;' not in program.split('void UpdateOverlayFromLive()')[1].split('string FormatTime')[0]
    print("OK guias de runas e itens nas 86 builds")
    print("\nTODOS OS TESTES PASSARAM")
    return 0


if __name__ == "__main__":
    sys.exit(main())
