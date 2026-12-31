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
            File.WriteAllText(PendingFile(),"1.2.2");
            Require(SkipAutomatic("1.2.2",false) && !SkipAutomatic("1.2.2",true) && !SkipAutomatic("1.2.3",false),"retry lock");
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
                string sample="class Test { const string AppVersion = \"1.2.2\"; static void Main(){} }";
                bool failed=false;
                File.WriteAllText(source,sample+" nao compila");
                try { Installer.Compile(stage,test,"1.2.2"); } catch(IOException) {failed=true;}
                MainForm.Require(failed && File.ReadAllText(exe)=="anterior","broken update");
                File.WriteAllText(source,sample);
                Installer.Compile(stage,test,"1.2.2");
                bool launched=false;
                try {Installer.Install(stage,test,delegate { launched=true; throw new IOException("test"); });}
                catch(IOException) {}
                MainForm.Require(launched && File.ReadAllText(live)=="anterior" && File.ReadAllText(exe)=="anterior","rollback");
                File.WriteAllText(source,sample);
                File.WriteAllText(Path.Combine(stage,"historico.json"),"ignorar");
                File.WriteAllText(Path.Combine(test,"historico.json"),"manter");
                Installer.Compile(stage,test,"1.2.2");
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
