using System.Linq;
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

namespace FeehBuilds
{
    partial class MainForm
    {
        internal static void Require(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }
        void Shot(string name)
        {
            Application.DoEvents();
            using (Bitmap b = new Bitmap(Width, Height))
            {
                DrawToBitmap(b, new Rectangle(0,0,Width,Height));
                b.Save(name+".png", System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        void SaveShot(Form d,string file) {
            d.Opacity=0; d.Show(); Application.DoEvents();
            using(var bmp=new Bitmap(d.Width,d.Height)) {
                d.DrawToBitmap(bmp,new Rectangle(0,0,d.Width,d.Height));
                if(file=="Progress-0" && d.ClientSize.Width>=1080 && d.ClientSize.Height>=710){
                    int ink=0;
                    for(int y=360;y<432;y++)for(int x=60;x<530;x++)
                        if(bmp.GetPixel(x,y).ToArgb()==Theme.Orange.ToArgb())ink++;
                    Require(ink>45,"trend dots missing");
                }
                bmp.Save(file+".png",System.Drawing.Imaging.ImageFormat.Png);
            }
            d.Hide();
        }
        void NoClip(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (!c.Visible || c == leftContent || c == leftScroll) continue;
                // A small desktop scrolls the main canvas. Inner cards must still fit their own viewport.
                Rectangle area=root.ClientRectangle;
                if(root==this && AutoScroll) {
                    Rectangle display=DisplayRectangle;
                    area=new Rectangle(display.Location,new Size(Math.Min(1400,display.Width),Math.Min(826,display.Height)));
                    if(c.Right>ClientSize.Width)Require(HorizontalScroll.Visible,"unreachable right edge");
                    if(c.Bottom>ClientSize.Height)Require(VerticalScroll.Visible,"unreachable bottom edge");
                }
                if (c.Right > area.Right || c.Bottom > area.Bottom)
                    throw new Exception("Bounds: " + c.GetType().Name+" "+c.Text+" "+c.Bounds+" > "+root.GetType().Name+" "+area);
                NoClip(c);
            }
        }
        void CheckPoolSpacing()
        {
            Application.DoEvents();
            Panel h=(Panel)poolPanel.Controls["PoolHeader"], list=(Panel)poolPanel.Controls["PoolList"];
            Require(h.Controls.Count==9 && !list.HorizontalScroll.Visible,"table headers / horizontal overflow");
            Require(list.VerticalScroll.Visible,"pool must scroll vertically");
            int roles=0;
            foreach(Control c in poolPanel.Controls) {
                if(c is HudButton && c.Top==556)roles++;
                foreach(Control other in poolPanel.Controls) if(c!=other)
                    Require(!c.Bounds.IntersectsWith(other.Bounds),"Pool overlap "+c.Text+" / "+other.Text);
            }
            Require(roles==5,"role buttons");
            foreach(Control c in h.Controls) {
                Require(TextRenderer.MeasureText(c.Text,c.Font).Width<=c.Width,"clipped header "+c.Text);
                foreach(Control other in h.Controls)if(c!=other)
                    Require(!c.Bounds.IntersectsWith(other.Bounds),"overlapping header "+c.Text);
            }
            foreach(Control c in list.Controls)
                Require(c.Right<=list.ClientSize.Width,"pool row overflow "+c.Text);
        }
        void CheckPool()
        {
            bool original=useOpgg; string oldRole=tierPosition;
            SetScreenMode("pool");NoClip(this);
            int[] champions={202,22,15,51,222,115,145,81,21,110,498,236,18,360,119};
            poolRows.Clear();
            for(int i=0;i<champions.Length;i++) {
                var build=FindBuild(champions[i],"bottom");
                int total=18-i, won=(total+1)/2+(i%3-1);
                PoolRow row=new PoolRow {ChampionId=champions[i],ChampionName=build.ChampionName,
                    Position="bottom",Games=total,Wins=won,Losses=total-won,
                    Kills=total*6-i,Deaths=total*4,Assists=total*5+i*3,CsGames=total,CsPerMinSum=total*(7.3-i*.1)};
                if(i<3){row.SupportGames[412]=5;row.SupportWins[412]=3;}
                poolRows.Add(row);
            }
            tierPosition="JUNGLE";poolStatus="15 campe\u00f5es   \u00b7   Dados simulados";useOpgg=false;
            for(int i=0;i<3;i++) {
                styles[i].PerformClick();RenderPool();CheckPoolSpacing();
                if(i==0)Shot("Pool");
            }
            styles[0].PerformClick();
            useOpgg=true;poolSort="wr";RenderPool();CheckPoolSpacing();
            useOpgg=original;poolSort="games";tierPosition=oldRole;poolRows.Clear();poolStatus="";
            Console.WriteLine("OK Pool: 9 headings, 5 role buttons, 15 rows, 3 themes, OP.GG on/off");
        }
        void TestRelease(Build jhin) {
            Require(ReadPosition(Json.AsDict(Json.Parse("{\"position\":\"BOTTOM\",\"timeline\":{\"role\":\"DUO_SUPPORT\"}}")))=="utility","support lane conflict");
            Require(ReadPosition(Json.AsDict(Json.Parse("{\"timeline\":{\"lane\":\"BOTTOM\",\"role\":\"DUO_SUPPORT\"}}")))=="utility","role support");
            Require(ReadPosition(Json.AsDict(Json.Parse("{\"teamPosition\":\"UTILITY\",\"timeline\":{\"lane\":\"JUNGLE\"}}")))=="utility","role precedence");
            Require(ReadPosition(Json.AsDict(Json.Parse("{\"timeline\":{\"lane\":\"BOTTOM\"}}")))=="","ambiguous bot");
            foreach(Build b in builds)Require(Lessons.ContainsKey(b.ChampionId),"missing combo "+b.Name);
            Require(SkillAt(jhin,6)=="R" && SkillAt(jhin,18)=="E","skills");
            var inventory=new List<int>{100};
            recipes=ParseShop("{\"data\":{\"100\":{\"name\":\"A\",\"gold\":{\"total\":350}},\"110\":{\"name\":\"B\",\"from\":[\"100\",\"100\"],\"gold\":{\"total\":900}},\"120\":{\"name\":\"C\",\"from\":[\"110\",\"100\"],\"gold\":{\"total\":1800}}}}");
            Require(Remaining(120,inventory,new List<string>())==1450 && inventory.Count==1,"single shared part");
            Require(Remaining(120,new List<int>{100,100,100},new List<string>())==750,"duplicate parts");
            Require(Remaining(120,new List<int>{110,100},new List<string>())==550,"completed subtree");
            Require(Remaining(999999,inventory,new List<string>())==-1,"absent recipe");
            swapChampion=202;swapRole="bottom";swapOut=3094;swapIn=3033;
            Require(Plan(ApplyVariant(jhin)).Contains(3033)&&Plan(jhin).Contains(3094),"non destructive swap");
            swapIn=swapOut=0;
            styles[1].PerformClick();
            for(int tab=0;tab<4;tab++)using(Form d=PrepSheet(jhin,tab))SaveShot(d,"Plan-"+tab);
            var games=new List<Dictionary<string,object>>();
            for(int i=0;i<18;i++){
                var raw=new Dictionary<string,object>{
                    {"date",DateTime.Now.Date.AddDays(i-18).AddHours(19).ToString("yyyy-MM-dd HH:mm")},
                    {"gameId",i+1},{"durationSeconds",1800},{"source","client-history"},{"result",i%3==0?"loss":"win"},
                    {"champion",i%3==1?"Ashe":"Jhin"},{"enemyLane","Caitlyn"},{"support","Thresh"},{"lane","bottom"},
                    {"csPerMin",5.2+(i*3%5)*.6},{"kda",2+(i%7)*.5},{"earlyDeaths",i%3},
                    {"lpTotal",820+i*4},{"lpText","SILVER IV - "+(20+i*4)+" LP"}};
                games.Add(raw);
            }
            clientSample=games;
            var summary=Samples();
            Require(summary.Count==18 && summary[0].Role=="bottom" && Math.Abs(Rate(summary)-200/3.0)<.01,"coach aggregate");
            Require(Score(new Performance{Duration=1400,Role="utility",Kda=3,Farm=0})<0,"no grade from support cs");
            Require(Score(summary.Last())>=0 && Score(summary.Last())<=10,"training grade");
            var example=new PostGame{Source="test",DurationSeconds=1800,Result="win"};
            for(int i=0;i<5;i++)example.Players.Add(new PostPlayer{Team=1,IsMe=i==0,ChampionName=i==0?"Jhin":"Ally",HasKda=true,Kills=4,Deaths=2,Assists=8,Vision=27,Damage=32450,Cs=169,Lane=i==0?"bottom":""});
            example.Players.Add(new PostPlayer{Team=0,ChampionName="Caitlyn",Lane="bottom"});
            NormalizePostTeams(example);games[17]["postGame"]=PostGameToDict(example);
            var me=Measure(games.Last());Require(me.Kp==60 && me.Versus=="Caitlyn" && me.Vision==.9,"blue/red team KP and vision");
            for(int tab=0;tab<3;tab++)using(Form d=AnalysisSheet(tab,games.Last()))SaveShot(d,"Progress-"+tab);
            foreach(Build b in builds)Require(Threats.ContainsKey(b.ChampionId),"missing lane "+b.Name);
            Require(LocalModels("{\"models\":[{\"name\":\"small:3b\"},{\"name\":\"remote:cloud\"},{\"name\":\"other\",\"remote_host\":\"external\"}]}").SequenceEqual(new[]{"small:3b"}),"local only");
            Require(RecordOf("SILVER IV - 14 LP (7V/3D)")[0]==7 && RecordOf("missing")==null,"rank reading");
            Require(Forecast(300,summary.Take(10).Select(x=>new Performance{Change=10}).ToList()).Contains("30"),"LP estimate");
            Require(Forecast(10,new List<Performance>()).Contains("10"),"LP threshold");
            Require(!ValidClip("clip.exe"),"no program");
            Require(PurchaseDetail(jhin,120,new List<int>{100},620).Contains("B"),"component budget");
            var cat=new Catalog();var next=new Catalog();int priceId=Plan(jhin)[0];
            cat.Items[priceId]=Json.AsDict(Json.Parse("{\"gold\":{\"total\":1000}}"));
            next.Items[priceId]=Json.AsDict(Json.Parse("{\"gold\":{\"total\":1100}}"));
            Require(Changes(jhin,cat,next).Any(x=>x.Contains("1100")),"price review");
            var changes=Changes(jhin,cat,next);
            Require(changes.Count>0 && changes.Any(x=>x.Contains("ausente")),"missing runes and items");
            next.Stats[202]=Json.AsDict(Json.Parse("{\"hp\":700}"));cat.Stats[202]=Json.AsDict(Json.Parse("{\"hp\":660}"));
            Require(Changes(jhin,cat,next).Any(x=>x.Contains("700")),"attribute comparison");
            Require(FarmExercise(summary).Contains("10 minutos") && FarmExercise(new List<Performance>()).Contains("Sem dados"),"reviewed farm guidance");
            Require(!CoachContext(summary).Contains("puuid"),"private data");
            allyBans.Add(202);
            Require(!ComparePicks("bottom",51,111,99,summary).Any(x=>x.B.ChampionId==202||x.B.ChampionId==51),"bans and enemy excluded");
            allyBans.Remove(202);
            var chosen=ComparePicks("bottom",51,111,99,summary).First(x=>x.B.ChampionId==202);
            Require(chosen.Evidence>=2 && chosen.History.Contains("12"),"selection evidence");
            currentPosition="bottom";enemies.Add(new EnemyInfo{ChampionId=51,Position="bottom"});enemies.Add(new EnemyInfo{ChampionId=99,Position="utility"});allies.Add(new EnemyInfo{ChampionId=111,Position="utility"});
            for(int tab=0;tab<5;tab++)using(Form d=Hub(tab))SaveShot(d,"Central-"+tab);
            enemies.Clear();allies.Clear();currentPosition="";
            var snapshot=clientSample;
            var mock=new List<Dictionary<string,object>>();
            for(int i=0;i<7;i++)mock.Add(new Dictionary<string,object>{
                {"date",DateTime.Now.AddDays(-i-1).ToString("yyyy-MM-dd HH:mm")},{"gameId",101+i},{"source","client-history"},
                {"champion",i<3?"Renata Glasc":i<5?"Morgana":"Senna"},{"lane","utility"},{"durationSeconds",1500},
                {"result",i==0||i==5?"loss":"win"},{"kda",i<3?4.2:4.5}});
            clientSample=mock;
            var sample=CoachGames(Samples());
            Require(PlaysSupport(sample)&&sample.Count==7,"coach support");
            Require(LocalLesson(sample,0).Name=="Renata Glasc"&&LocalLesson(sample,0).Reason.Contains("2 de 3"),"3 games before ranking");
            Require(LocalLesson(sample.Take(2).ToList(),0).Name=="" && LocalLesson(new List<Performance>(),0).Name=="","no false recommendation");
            Require(!CoachContext(sample).Contains("Aguardando") && !CoachContext(sample).Contains("Farm/min"),"clean summary");
            Require(CoachTopic("Com quem devo jogar?",true)==0 && CoachTopic("Qual campe\u00e3o eu deveria priorizar?",false)==0
                && CoachTopic("Qual meu melhor champ?",false)==0 && CoachTopic("Quem jogar contra Lux?",true)==-1,"general vs specific pick");
            Require(CoachTopic("Qual campeao priorizar?",true)==0 && CoachTopic("Como jogar contra Lux?",true)==-1,"local intent");
            Require(AnswerText("{\"message\":{\"content\":\"Teste\"}}")=="Teste","answer parsing");
            bool empty=false;
            try{AnswerText("{\"done_reason\":\"length\",\"message\":{\"content\":\"\"}}");}catch(InvalidDataException){empty=true;}
            Require(empty,"incomplete reply");
            using(Form coach=Hub(4)){
                SaveShot(coach,"Treinador");
                coach.Show();Application.DoEvents();
                var lossBtn=(HudButton)coach.Controls.Find("Tip1",true)[0];
                lossBtn.PerformClick();Application.DoEvents();
                Require(coach.Controls.Find("TipHeadline",true)[0].Text.Contains("derrota"),"loss response");
                ((HudButton)coach.Controls.Find("Tip2",true)[0]).PerformClick();
                Require(coach.Controls.Find("TipHeadline",true)[0].Text.Contains("rio"),"support exercise");
                coach.Controls.Find("CoachQuestion",true)[0].Text="Qual campeao priorizar?";
                ((HudButton)coach.Controls.Find("CoachSend",true)[0]).PerformClick();
                Require(coach.Controls.Find("TipHeadline",true)[0].Text.Contains("Renata"),"offline typed response");
                coach.Hide();
            }
            clientSample=snapshot;
            Console.WriteLine("OK 3.0.2: coach, role, sample size, offline prompts, incomplete responses");
            SetScreenMode("home");RefreshDash();Shot("Home3");NoClip(this);
            FitWorkArea(new Rectangle(0,0,1024,768));Application.DoEvents();
            FoldRail(true);AutoScrollPosition=new Point(120,55);Application.DoEvents();
            PickSearchSuggestion(202);styles[2].PerformClick();NoClip(this);
            Require(buildControls.All(x=>x.Parent==canvas) && buildControls.Last().Top==722,"scroll drift in hidden build");
            SetScreenMode("home");Shot("Rail");NoClip(this);FoldRail(false);
            FitWorkArea(new Rectangle(0,0,1440,860));styles[1].PerformClick();Application.DoEvents();
            var line=FindBuild(202,"bottom");
            SetSwap(line,3094,3033);
            Require(Plan(ApplyVariant(line)).Contains(3033) && !Plan(line).Contains(3033),"draft swap");
            SetSwap(line,0,0);
            config["classicHome"]="1";RefreshDash();NoClip(this);config["classicHome"]="0";
            clientSample=new List<Dictionary<string,object>>();RefreshDash();PickSearchSuggestion(202);
            Console.WriteLine("OK 3.0: dashboard, review, draft, rank, losses, models, components and lane coverage");
            styles[0].PerformClick();
            Console.WriteLine("OK 2.0: role, kit, recipe tree, team, trends, coach and report");
        }
        internal void RunViews()
        {
            FitWorkArea(new Rectangle(0,0,1440,860));
            Opacity = 0;
            Show();
            Application.DoEvents();
            styles[0].PerformClick();
            Require(builds.Count == 86, "pool");
            Require(homePanel.Visible && !heroPanel.Visible && !lobbyPanel.Visible, "initial visibility");
            Require(Bounds.Width<=1440 && Bounds.Height<=860,"fit");
            FitWorkArea(new Rectangle(0,0,1024,768));
            Application.DoEvents();
            Require(HorizontalScroll.Visible && VerticalScroll.Visible,"small desktop must scroll");
            NoClip(this);
            FitWorkArea(new Rectangle(0,0,1440,860));
            Application.DoEvents();
            SetLabelText(playerChip,"Client desconectado");
            Shot("Inicio");
            NoClip(this);
            PickSearchSuggestion(202);
            Require(!homePanel.Visible && heroPanel.Visible && previewChampionId==202,"Jhin");
            Require(assistantLabel.Text.Contains("Zeri") && !assistantLabel.Text.Contains("MID"),"Jhin ban/pick");
            Require(!searchSuggestPanel.Visible,"search suggestions");
            Require(skillsPanel.Controls.Count==19,"18 levels");
            List<Rectangle> tiles = new List<Rectangle>();
            foreach (Control c in runesPanel.Controls) if (c is Panel)
            {
                foreach(Rectangle other in tiles) Require(!other.IntersectsWith(c.Bounds),"runes overlap");
                Require(runesPanel.ClientRectangle.Contains(c.Bounds),"runes clipped");
                tiles.Add(c.Bounds);
            }
            Require(tiles.Count==9,"nine runes");
            if(File.Exists(RuneTreeCachePath())) {
                runeStyles=ParseRuneTree(Json.GetString(Json.AsDict(Json.Parse(File.ReadAllText(RuneTreeCachePath()))),"json"));
                lastCardsSignature=null;
                UpdateCards(previewBuild);
            }
            Build guideJ=previewBuild;
            foreach(Build example in builds) {
                Require(RuneReason(example,example.SelectedPerkIds[0])!=RuneGuide[example.SelectedPerkIds[0]][3],"unique keystone "+example.Name);
                Require(Plan(example).Count>0 && Plan(example).Count<=6,example.Name);
                foreach(int id in example.SelectedPerkIds)Require(RuneGuide.ContainsKey(id) && RuneReason(example,id).Length>10,"rune "+id);
                foreach(var block in example.Blocks)foreach(int id in block.Value)Require(ItemGuide.ContainsKey(id),"item "+id);
            }
            using(Form d=CreateGuide(guideJ,true,8021))SaveShot(d,"Feeh-Runas");
            using(Form d=CreateGuide(guideJ,false,3046))SaveShot(d,"Feeh-Compras");
            using(Form d=CreateGuide(guideJ,false,3033))SaveShot(d,"Feeh-Alternativas");
            TestRelease(guideJ);
            var inv=new List<int>();
            Require(ShoppingLines(guideJ,inv,500)[1]==ItemName(6697),"first");
            inv.Add(6697);
            string[] shown=ShoppingLines(guideJ,inv,1270);
            Require(shown[1]==ItemName(3046) && shown[3].Contains(ItemName(3031)),"next");
            Require(ShoppingLines(guideJ,null,0)==null && ShoppingLines(null,inv,500)==null,"missing data");
            Require(ShoppingLines(guideJ,new List<int>{6697,3046,3031,3009},777)[1]==ItemName(6676),"after core");
            Require(ShoppingLines(guideJ,Plan(guideJ),150)[1]=="Plano conclu\u00eddo","end");
            Require(HasItem(new List<int>{3170},3009) && HasItem(new List<int>{3033},3036),"alternatives");
            Require(HasItem(new List<int>{3876},3869) && HasItem(new List<int>{3040},3003),"upgrades");
            Require(BindShopping(202,"BOTTOM").ChampionId==202,"bind");
            displayedBuild=FindBuild(22,"bottom");
            Require(BindShopping(202,"BOTTOM").ChampionId==202 && BindShopping(0,"")==null,"preview isolation");
            displayedBuild=guideJ;
            overlay.ShowGuide(shown);
            overlay.SetText("JHIN   NV 9   14:27\nQ > W > E  (R sempre que der)\n\nOURO 1270  CS 114  KDA 3/1/4\nLANE vs Ezreal  CS +8  NV +1\n\nF8 overlay  //  F9 click-through");
            foreach(double sc in new double[]{0.7,1.4,1.0}) {
                overlay.SetScale(sc);
                Require(overlay.Height>320*sc,"overlay size");
            }
            string match="{\"activePlayer\":{\"level\":9,\"riotIdGameName\":\"Demo\",\"riotId\":\"Demo#BR1\",\"currentGold\":1270},\"allPlayers\":[{\"riotId\":\"Demo#BR2\",\"riotIdGameName\":\"Demo\",\"championName\":\"Ezreal\",\"team\":\"CHAOS\",\"position\":\"BOTTOM\",\"level\":8,\"scores\":{\"creepScore\":106},\"items\":[]},{\"riotId\":\"Demo#BR1\",\"riotIdGameName\":\"Demo\",\"championName\":\"Jhin\",\"team\":\"ORDER\",\"position\":\"BOTTOM\",\"level\":9,\"scores\":{\"creepScore\":114,\"kills\":3,\"deaths\":1,\"assists\":4},\"items\":[{\"itemID\":6697}]}],\"gameData\":{\"gameTime\":867}}";
            ReadLiveGame(match);
            Require(inGame && liveChampion=="Jhin" && shoppingBuild!=null && shoppingBuild.ChampionId==202 && lastCs==114,"live inventory");
            SaveShot(overlay,"Feeh-Overlay");
            config["compact"]="1";overlay.ShowGuide(null);guideArtId=0;ReadLiveGame(match);
            Require(overlay.Height==218,"compact overlay");
            SaveShot(overlay,"Compact");config["compact"]="0";
            ReadLiveGame(match.Replace("itemID","invalid"));
            Require(overlay.Height==330,"stale order");
            inGame=false;lastCs=0;liveChampion="";gameChampion="";
            ClearShopping(true);
            Require(overlay.Height==330 && shoppingBuild==null,"clear shopping");
            Console.WriteLine("OK runes, shop, overlay, live binding and alternatives");
            for(int mode=0; mode<3; mode++)
            {
                styles[mode].PerformClick();
                Require(Theme.Mode==mode,"theme");
                Require(!runeCard.Bounds.IntersectsWith(purchaseCard.Bounds) && !variantsCard.Bounds.IntersectsWith(runeCard.Bounds) && !purchaseCard.Bounds.IntersectsWith(variantsCard.Bounds),"columns");
                Shot("Feeh-"+(mode+1)+"-"+Theme.Names[mode]);
            }
            styles[0].PerformClick();
            BeginInvoke(new MethodInvoker(delegate {
                foreach(Form d in Application.OpenForms)
                {
                    if(d.Text!="Editor de builds") continue;
                    using(Bitmap bmp=new Bitmap(d.Width,d.Height)) {
                        d.DrawToBitmap(bmp,new Rectangle(0,0,d.Width,d.Height));
                        bmp.Save("Editor.png",System.Drawing.Imaging.ImageFormat.Png);
                    }
                    d.Close();
                    break;
                }
            }));
            OpenBuildEditor();
            NoClip(this);
            Control kept = runesPanel.Controls[0];
            UpdatePreview(202,previewBuild);
            Require(!kept.IsDisposed,"unnecessary repaint");
            OpenMatchup();
            Application.DoEvents();
            foreach (Form d in OwnedForms)
            {
                using (Bitmap bmp = new Bitmap(d.Width,d.Height))
                {
                    d.DrawToBitmap(bmp,new Rectangle(0,0,d.Width,d.Height));
                    bmp.Save("Confrontos.png",System.Drawing.Imaging.ImageFormat.Png);
                }
                d.Close();
            }
            CheckPool();
            SetScreenMode("history"); Shot("Historico"); NoClip(this);
            SetScreenMode("tips"); Shot("Dicas"); NoClip(this);
            SetLobbyMode(true); Shot("Lobby"); NoClip(this);
            PickSearchSuggestion(202);
            currentPosition="bottom";
            enemies.Add(new EnemyInfo { ChampionId=81, Position="bottom" });
            enemies.Add(new EnemyInfo { ChampionId=99, Position="utility" });
            UpdatePreview(202,previewBuild);
            Require(matchupPanel.Controls.Count==1 && BestOnLane("bottom",81)!=null,"lane");
            for(int k=0;k<5;k++) allies.Add(new EnemyInfo {ChampionId=22+k});
            SetLobbyMode(true); NoClip(this); SetLobbyMode(false);
            enemies.Clear(); allies.Clear();
            currentPosition="";
            foreach(Build b in builds)
            {
                UpdatePreview(b.ChampionId,b);
                Require(b.SelectedPerkIds.Count == 9 && heroPanel.Visible && !lobbyPanel.Visible,"build "+b.Name);
            }
            Build j = FindBuild(202,"bottom");
            bool broken=false;
            int changed=0;
            string collection="";
            List<string> writes=new List<string>();
            lcu.Port=1; lcu.Password="fixture";
            lcu.Fake = delegate(string method, string path, string body)
            {
                if(method!="GET")
                {
                    writes.Add(method+" "+path);
                    if(path.EndsWith("/sets")) {changed++;collection=body;}
                    return "{}";
                }
                if(path.EndsWith("/pages")) return "[{\"id\":1,\"name\":\"Pessoal\"},{\"id\":2,\"name\":\"Feeh Builds - Jhin\"}]";
                if(path.EndsWith("/current-summoner")) return "{\"summonerId\":100,\"accountId\":200}";
                if(path.EndsWith("/sets")) return broken ? "{}" : "{\"itemSets\":[{\"uid\":\"pessoal\"},{\"uid\":\"feeh-builds-202\"}]}";
                throw new Exception("unexpected request "+path);
            };
            currentPosition="bottom"; currentChampionId=202; currentBuild=j;
            UpdatePreview(202,j); phase="ChampSelect";
            ImportCurrent(false);
            Require(writes.Count==4 && writes[0].EndsWith("/pages/2") && writes[2].StartsWith("PATCH") && changed==1,"import");
            List<object> saved=Json.AsList(Json.Get(Json.AsDict(Json.Parse(collection)),"itemSets"));
            Require(saved.Count==2 && Json.GetString(Json.AsDict(saved[0]),"uid")=="pessoal","preservation client");
            broken=true;
            bool stopped=false;
            try{ImportItemSet(j);} catch(IOException){stopped=true;}
            Require(stopped && changed==1,"no PUT on missing response");
            phase="None"; broken=false; currentChampionId=0; currentBuild=null;writes.Clear();
            ImportCurrent(true);
            Require(writes.Count==3 && !writes.Exists(delegate(string op){return op.StartsWith("PATCH");}),"outside selection");
            PostGame game=ParseEogPostGame(Json.Parse("{\"gameLength\":1200,\"teams\":[{\"isWinningTeam\":true,\"players\":[{\"localPlayer\":true,\"championId\":202,\"stats\":{\"CHAMPIONS_KILLED\":6,\"NUM_DEATHS\":2,\"ASSISTS\":9,\"MINIONS_KILLED\":150}}]},{\"players\":[{\"championId\":22}]}]}"),"","");
            Require(game!=null && game.Me()!=null && game.Me().Cs==150 && game.Me().TeamWin==1 && game.Me().Kills==6 && game.Me().Damage==-1,"report");
            Console.WriteLine("OK simulated import, item safety and match report");
            
            j.Name = "Editada";
            j.Enabled = false;
            j.Counters[0].Advantage=37;
            config.Remove("curatedPoolPatch");
            config.Remove("curatedCountersPatch");
            MergeCuratedPool();
            MergeAdcCounterRefresh();
            Require(FindBuild(202,"bottom")==j && j.Name=="Editada" && !j.Enabled && j.Counters[0].Advantage==37,"overwrite");
            File.WriteAllText(PendingFile(),"2.0.1");
            Require(SkipAutomatic("2.0.1",false) && !SkipAutomatic("2.0.1",true) && !SkipAutomatic("2.0.2",false),"retry lock");
            ShowAppliedUpdateToast();
            Require(File.Exists(PendingFile()),"no false success");
            File.WriteAllText(PendingFile(),AppVersion);
            ShowAppliedUpdateToast();
            Require(!File.Exists(PendingFile()) && ConfigGet("installedVersion","")==AppVersion,"success marker");
            Console.WriteLine("OK WinForms: home, Jhin, 9 runes, 18 skills, matchups, 86 builds, preservation");
        }
    }
    internal class Smoke
    {
        [STAThread]
        static int Main()
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                string test=Path.Combine(Environment.CurrentDirectory,"update-"+Guid.NewGuid().ToString("N"));
                string stage=Path.Combine(test,"tmp");
                Directory.CreateDirectory(stage);
                string live=Path.Combine(test,"Program.cs");
                string source=Path.Combine(stage,"Program.cs");
                File.WriteAllText(live,"anterior");
                string exe=Path.Combine(test,"FeehBuilds.exe");
                File.WriteAllText(exe,"anterior");
                string sample="class Test { const string AppVersion = \"2.0.1\"; static void Main(){} }";
                bool failed=false;
                File.WriteAllText(source,sample+" nao compila");
                try { Installer.Compile(stage,test,"2.0.1"); } catch(IOException) {failed=true;}
                MainForm.Require(failed && File.ReadAllText(exe)=="anterior","broken update");
                File.WriteAllText(source,sample);
                Installer.Compile(stage,test,"2.0.1");
                bool launched=false;
                try {Installer.Install(stage,test,delegate { launched=true; throw new IOException("test"); });}
                catch(IOException) {}
                MainForm.Require(launched && File.ReadAllText(live)=="anterior" && File.ReadAllText(exe)=="anterior","rollback");
                File.WriteAllText(source,sample);
                File.WriteAllText(Path.Combine(stage,"historico.json"),"ignorar");
                File.WriteAllText(Path.Combine(test,"historico.json"),"manter");
                Installer.Compile(stage,test,"2.0.1");
                Installer.Install(stage,test,delegate {});
                MainForm.Require(File.ReadAllText(live)==sample && File.ReadAllText(Path.Combine(test,"historico.json"))=="manter","install");
                bool first,second;
                using(var a = new System.Threading.Mutex(true,Program.InstanceName+".Smoke",out first))
                using(var b = new System.Threading.Mutex(true,Program.InstanceName+".Smoke",out second))
                {MainForm.Require(first && !second,"mutex"); a.ReleaseMutex();}
                Console.WriteLine("OK updater: compile failure, rollback, install, data, mutex");
                using(MainForm f=new MainForm()) f.RunViews();
                return 0;
            }
            catch(Exception e) {Console.Error.WriteLine(e); return 1;}
        }
    }
}
