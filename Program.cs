// Feeh Builds v0.4.0 - app desktop solo para League of Legends
// Design aprovado: Hextech Premium (azul-marinho, dourado e teal).
// Sem Overwolf, sem Electron, sem downloads de terceiros.
// Compila com o csc.exe que ja vem no Windows (.NET Framework / WinForms).
//
// - Detecta o client pelo lockfile e le a selecao de campeoes (LCU local).
// - Importa runas, feiticos e item set automaticamente (ou pelo botao).
// - Sem build curada, busca build completa na API publica do OP.GG
//   (cache em disco por patch); sem rede, usa a runa recomendada da Riot.
// - Splash e icones vem dos assets locais do proprio client.
// - Overlay in-game (F8 mostra/esconde, F9 click-through) via Live Client Data.
// - Nao le memoria do jogo, nao rastreia cooldown inimigo, nao aceita fila,
//   nao escolhe/bane campeao. Internet so para patch (Data Dragon), link
//   OP.GG no navegador e scouting opcional com chave Riot do proprio usuario.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace FeehBuilds
{
    static class Theme
    {
        // Hextech Premium: navy profundo, dourado e teal.
        // (Red = dourado principal, Orange = teal, nomes mantidos por compatibilidade.)
        public static readonly Color Bg = Color.FromArgb(6, 16, 28);
        public static readonly Color Sidebar = Color.FromArgb(8, 22, 38);
        public static readonly Color Panel = Color.FromArgb(10, 28, 46);
        public static readonly Color Panel2 = Color.FromArgb(16, 38, 60);
        public static readonly Color Border = Color.FromArgb(120, 95, 45);
        public static readonly Color Red = Color.FromArgb(200, 160, 60);
        public static readonly Color RedDark = Color.FromArgb(110, 84, 32);
        public static readonly Color Orange = Color.FromArgb(40, 200, 190);
        public static readonly Color Text = Color.FromArgb(240, 234, 214);
        public static readonly Color Muted = Color.FromArgb(150, 170, 190);
        public static readonly Color Green = Color.FromArgb(46, 220, 170);
        public static Font Title(float size) { return new Font("Segoe UI", size, FontStyle.Bold); }
        public static Font Body(float size) { return new Font("Segoe UI", size); }
        public static Font Mono(float size) { return new Font("Consolas", size); }
    }

    static class Json
    {
        public static JavaScriptSerializer Serializer()
        {
            JavaScriptSerializer s = new JavaScriptSerializer();
            s.MaxJsonLength = int.MaxValue;
            return s;
        }
        public static object Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            return Serializer().DeserializeObject(text);
        }
        public static string Stringify(object value) { return Serializer().Serialize(value); }
        public static Dictionary<string, object> AsDict(object value) { return value as Dictionary<string, object>; }
        public static List<object> AsList(object value)
        {
            List<object> result = new List<object>();
            if (value == null) return result;
            object[] arr = value as object[];
            if (arr != null) { result.AddRange(arr); return result; }
            ArrayList list = value as ArrayList;
            if (list != null) { foreach (object o in list) result.Add(o); return result; }
            IEnumerable en = value as IEnumerable;
            if (en != null && !(value is string)) { foreach (object o in en) result.Add(o); }
            return result;
        }
        public static object Get(Dictionary<string, object> dict, string key)
        {
            if (dict == null) return null;
            object v;
            return dict.TryGetValue(key, out v) ? v : null;
        }
        public static string GetString(Dictionary<string, object> dict, string key)
        {
            object v = Get(dict, key);
            return v == null ? "" : v.ToString();
        }
        public static int GetInt(Dictionary<string, object> dict, string key)
        {
            object v = Get(dict, key);
            if (v == null) return 0;
            try { return Convert.ToInt32(v); } catch { return 0; }
        }
        public static long GetLong(Dictionary<string, object> dict, string key)
        {
            object v = Get(dict, key);
            if (v == null) return 0;
            try { return Convert.ToInt64(v); } catch { return 0; }
        }
        public static double GetDouble(Dictionary<string, object> dict, string key)
        {
            object v = Get(dict, key);
            if (v == null) return 0;
            try { return Convert.ToDouble(v); } catch { return 0; }
        }
        public static bool GetBool(Dictionary<string, object> dict, string key, bool fallback)
        {
            object v = Get(dict, key);
            if (v == null) return fallback;
            try { return Convert.ToBoolean(v); } catch { return fallback; }
        }
    }

    class CounterInfo
    {
        public int ChampionId;
        public string Name = "";
        public int Advantage = 50; // % favoravel a nos
        public string Note = "";
    }

    class Build
    {
        public int ChampionId;
        public string ChampionName = "";
        public string Position = "any";
        public string Name = "";
        public bool Enabled = true;
        public int PrimaryStyleId;
        public int SubStyleId;
        public List<int> SelectedPerkIds = new List<int>();
        public int Spell1Id;
        public int Spell2Id;
        public string SkillOrder = "";
        public string Notes = "";
        public List<KeyValuePair<string, List<int>>> Blocks = new List<KeyValuePair<string, List<int>>>();
        public List<CounterInfo> Counters = new List<CounterInfo>();
        public string Source = "";      // "" = curada, "OP.GG" = automatica, "Riot" = recomendada
        public double WinRate;          // 0..1 quando a fonte fornece
        public double PickRate;
        public string Patch = "";
        public Build Clone()
        {
            Build b = new Build();
            b.ChampionId = ChampionId; b.ChampionName = ChampionName; b.Position = Position;
            b.Name = Name; b.Enabled = Enabled; b.PrimaryStyleId = PrimaryStyleId;
            b.SubStyleId = SubStyleId; b.SelectedPerkIds = new List<int>(SelectedPerkIds);
            b.Spell1Id = Spell1Id; b.Spell2Id = Spell2Id; b.SkillOrder = SkillOrder;
            b.Notes = Notes; b.Source = Source; b.WinRate = WinRate; b.PickRate = PickRate;
            b.Patch = Patch;
            foreach (KeyValuePair<string, List<int>> block in Blocks)
                b.Blocks.Add(new KeyValuePair<string, List<int>>(block.Key, new List<int>(block.Value)));
            b.Counters = new List<CounterInfo>(Counters);
            return b;
        }

        public List<int> CoreItems()
        {
            if (Blocks.Count > 1) return Blocks[1].Value;
            List<int> all = new List<int>();
            foreach (KeyValuePair<string, List<int>> b in Blocks)
                foreach (int id in b.Value) if (!all.Contains(id)) all.Add(id);
            return all;
        }
        public CounterInfo CounterFor(int championId)
        {
            foreach (CounterInfo c in Counters) if (c.ChampionId == championId) return c;
            return null;
        }
    }

    class EnemyInfo
    {
        public int ChampionId;
        public string Position = "";
    }

    static class HttpLocal
    {
        static HttpLocal()
        {
            ServicePointManager.ServerCertificateValidationCallback =
                delegate(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors errors)
                {
                    HttpWebRequest req = sender as HttpWebRequest;
                    if (req != null && req.Address != null && req.Address.Host == "127.0.0.1") return true;
                    return errors == SslPolicyErrors.None;
                };
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        }

        public static byte[] RequestBytes(string method, string url, string body, string user, string password)
        {
            return RequestBytes(method, url, body, user, password, 1200);
        }
        public static byte[] RequestBytes(string method, string url, string body, string user, string password, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.Accept = "application/json";
            if (!string.IsNullOrEmpty(user))
            {
                string token = Convert.ToBase64String(Encoding.UTF8.GetBytes(user + ":" + password));
                req.Headers[HttpRequestHeader.Authorization] = "Basic " + token;
            }
            if (body != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(body);
                req.ContentType = "application/json";
                req.ContentLength = bytes.Length;
                using (Stream stream = req.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
            }
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (MemoryStream ms = new MemoryStream())
                {
                    resp.GetResponseStream().CopyTo(ms);
                    return ms.ToArray();
                }
            }
            catch (WebException ex)
            {
                HttpWebResponse resp = ex.Response as HttpWebResponse;
                if (resp != null)
                {
                    using (StreamReader reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        throw new Exception("HTTP " + (int)resp.StatusCode + " em " + method + " " + url + " :: " + reader.ReadToEnd());
                }
                throw;
            }
        }
        public static string Request(string method, string url, string body, string user, string password)
        {
            return Encoding.UTF8.GetString(RequestBytes(method, url, body, user, password));
        }
        public static string Request(string method, string url, string body, string user, string password, int timeoutMs)
        {
            return Encoding.UTF8.GetString(RequestBytes(method, url, body, user, password, timeoutMs));
        }
        public static string RequestRiotApi(string url, string apiKey)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = 4000;
            req.ReadWriteTimeout = 4000;
            req.Accept = "application/json";
            req.Headers["X-Riot-Token"] = apiKey;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return reader.ReadToEnd();
        }
    }

    class LcuClient
    {
        public int Port;
        public string Password = "";
        public string LockfilePath = "";
        public bool Connected { get { return Port > 0 && Password.Length > 0; } }

        public bool Discover(string manualPath)
        {
            List<string> candidates = new List<string>();
            if (!string.IsNullOrEmpty(manualPath)) candidates.Add(manualPath);
            foreach (string d in new string[] { "C", "D", "E", "F" })
                candidates.Add(d + @":\Riot Games\League of Legends\lockfile");
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Riot Games\League of Legends\lockfile"));
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"Riot Games\League of Legends\lockfile"));
            foreach (string path in candidates)
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    string content;
                    using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (StreamReader reader = new StreamReader(fs))
                        content = reader.ReadToEnd().Trim();
                    string[] parts = content.Split(':');
                    if (parts.Length < 5) continue;
                    int port;
                    if (!int.TryParse(parts[2], out port)) continue;
                    Port = port; Password = parts[3]; LockfilePath = path;
                    return true;
                }
                catch { }
            }
            Port = 0; Password = ""; LockfilePath = "";
            return false;
        }
        public string Request(string method, string path, string body)
        {
            int timeoutMs = method == "GET" ? 1200 : 3000;
            return HttpLocal.Request(method, "https://127.0.0.1:" + Port + path, body, "riot", Password, timeoutMs);
        }
        public byte[] GetBytes(string path)
        {
            return HttpLocal.RequestBytes("GET", "https://127.0.0.1:" + Port + path, null, "riot", Password);
        }
        public object GetJson(string path) { return Json.Parse(Request("GET", path, null)); }
    }

    // Painel com cantos cortados, assinatura do Hextech Premium.
    class AngularPanel : Panel
    {
        public Color FillColor = Theme.Panel;
        public Color BorderColor = Theme.Border;
        public int Cut = 18;
        public AngularPanel()
        {
            BackColor = Theme.Bg;
            DoubleBuffered = true;
        }
        public static Point[] Polygon(int w, int h, int cut)
        {
            return new Point[] {
                new Point(cut, 0), new Point(w - 1, 0), new Point(w - 1, h - cut),
                new Point(w - cut, h - 1), new Point(0, h - 1), new Point(0, cut)
            };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Point[] pts = Polygon(Width, Height, Cut);
            using (SolidBrush brush = new SolidBrush(FillColor))
                e.Graphics.FillPolygon(brush, pts);
            using (Pen pen = new Pen(BorderColor, 1.5f))
                e.Graphics.DrawPolygon(pen, pts);
            using (SolidBrush red = new SolidBrush(Theme.Red))
                e.Graphics.FillRectangle(red, 0, Cut, 4, 44);
        }
    }

    class HudButton : Button
    {
        public bool Primary = false;
        public HudButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            ForeColor = Theme.Text;
            Font = Theme.Title(11f);
            Cursor = Cursors.Hand;
            BackColor = Theme.Bg;
        }
        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            Point[] pts = AngularPanel.Polygon(Width, Height, 12);
            Color fill = Primary ? Theme.Red : Theme.Panel2;
            if (ClientRectangle.Contains(PointToClient(System.Windows.Forms.Cursor.Position)))
                fill = Primary ? Color.FromArgb(226, 188, 92) : Color.FromArgb(24, 52, 78);
            using (SolidBrush brush = new SolidBrush(fill)) g.FillPolygon(brush, pts);
            using (Pen pen = new Pen(Primary ? Theme.Orange : Theme.Border, 1.2f)) g.DrawPolygon(pen, pts);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Primary ? Theme.Bg : ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    class OverlayForm : Form
    {
        Label titleLabel;
        Label bodyLabel;
        bool clickThrough = false;
        Point dragOffset;
        bool dragging = false;

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        const int GWL_EXSTYLE = -20;
        const int WS_EX_TRANSPARENT = 0x20;
        const int WS_EX_LAYERED = 0x80000;

        public OverlayForm()
        {
            Text = "Feeh Builds Overlay";
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(20, 120);
            Size = new Size(360, 330);
            BackColor = Color.FromArgb(8, 22, 38);
            Opacity = 0.92;
            DoubleBuffered = true;

            titleLabel = new Label();
            titleLabel.Text = "FEEH BUILDS // HEXTECH";
            titleLabel.Font = Theme.Title(11f);
            titleLabel.ForeColor = Theme.Red;
            titleLabel.Location = new Point(16, 10);
            titleLabel.Size = new Size(318, 24);
            Controls.Add(titleLabel);

            bodyLabel = new Label();
            bodyLabel.Font = Theme.Mono(10f);
            bodyLabel.ForeColor = Theme.Text;
            bodyLabel.Location = new Point(16, 40);
            bodyLabel.Size = new Size(328, 278);
            bodyLabel.Text = "Aguardando partida...";
            Controls.Add(bodyLabel);

            MouseDown += StartDrag;
            titleLabel.MouseDown += StartDrag;
            bodyLabel.MouseDown += StartDrag;
            MouseMove += DoDrag;
            titleLabel.MouseMove += DoDrag;
            bodyLabel.MouseMove += DoDrag;
            titleLabel.MouseUp += delegate { if (dragging && Moved != null) Moved(); dragging = false; };
            bodyLabel.MouseUp += delegate { if (dragging && Moved != null) Moved(); dragging = false; };
        }
        void StartDrag(object sender, MouseEventArgs e)
        {
            if (clickThrough) return;
            dragging = true;
            dragOffset = PointToClient(System.Windows.Forms.Cursor.Position);
        }
        void DoDrag(object sender, MouseEventArgs e)
        {
            if (!dragging) return;
            Point now = System.Windows.Forms.Cursor.Position;
            Location = new Point(now.X - dragOffset.X, now.Y - dragOffset.Y);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Point[] pts = AngularPanel.Polygon(Width, Height, 16);
            using (Pen pen = new Pen(Theme.Red, 2f)) e.Graphics.DrawPolygon(pen, pts);
            using (SolidBrush red = new SolidBrush(Theme.Red))
                e.Graphics.FillRectangle(red, 0, 16, 5, 52);
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddPolygon(AngularPanel.Polygon(Width, Height, 16));
                Region = new Region(path);
            }
        }
        public void SetText(string text)
        {
            if (bodyLabel.Text != text) bodyLabel.Text = text;
        }
        public void ToggleClickThrough()
        {
            clickThrough = !clickThrough;
            int style = GetWindowLong(Handle, GWL_EXSTYLE);
            if (clickThrough) style |= WS_EX_TRANSPARENT | WS_EX_LAYERED;
            else style &= ~WS_EX_TRANSPARENT;
            SetWindowLong(Handle, GWL_EXSTYLE, style);
        }
        public bool ClickThrough { get { return clickThrough; } }
        public void SetScale(double scale)
        {
            if (scale < 0.7) scale = 0.7;
            if (scale > 1.4) scale = 1.4;
            Size = new Size((int)(360 * scale), (int)(330 * scale));
            titleLabel.Font = Theme.Title((float)(11 * scale));
            titleLabel.Size = new Size(Width - 32, (int)(24 * scale));
            bodyLabel.Font = Theme.Mono((float)(10 * scale));
            bodyLabel.Location = new Point(16, (int)(40 * scale));
            bodyLabel.Size = new Size(Width - 32, Height - (int)(52 * scale));
            Invalidate();
        }
        public Action Moved;
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging && Moved != null) Moved();
            dragging = false;
        }
    }

    class MainForm : Form
    {
        LcuClient lcu = new LcuClient();
        List<Build> builds = new List<Build>();
        Dictionary<int, string> championNames = new Dictionary<int, string>();
        Dictionary<int, string> championPortraits = new Dictionary<int, string>();
        Dictionary<int, string> itemNames = new Dictionary<int, string>();
        Dictionary<int, int> itemPrices = new Dictionary<int, int>();
        Dictionary<int, string> itemIcons = new Dictionary<int, string>();
        Dictionary<int, string> perkNames = new Dictionary<int, string>();
        Dictionary<int, string> perkIcons = new Dictionary<int, string>();
        Dictionary<int, string> styleNames = new Dictionary<int, string>();
        Dictionary<int, string> spellNames = new Dictionary<int, string>();
        Dictionary<int, string> spellIcons = new Dictionary<int, string>();
        Dictionary<string, Image> imageCache = new Dictionary<string, Image>();
        Dictionary<string, List<Action<Image>>> imageWaiters = new Dictionary<string, List<Action<Image>>>();
        Dictionary<int, string> splashPaths = new Dictionary<int, string>();
        bool staticDataLoaded = false;      // dados frescos vindos do client nesta sessao
        bool staticDataFromCache = false;   // dados carregados do cache em disco
        bool staticDataLoading = false;     // carga em background em andamento
        DateTime lastStaticAttempt = DateTime.MinValue;
        bool pollRunning = false;
        Stopwatch startupWatch = Stopwatch.StartNew();

        Label statusLabel;
        Label phaseLabel;
        TextBox searchBox;
        Panel heroPanel;
        Image heroSplash = null;
        string heroTitle = "AGUARDANDO SELECAO";
        string heroSubtitle = "Entre numa selecao de campeoes ou clique num favorito";
        string heroBadge = "";
        FlowLayoutPanel runesFlow;
        FlowLayoutPanel itemsFlow;
        Label runesInfo;
        Label itemsInfo;
        Panel matchupPanel;
        Label overlayPreview;
        Label skillsLabel;
        FlowLayoutPanel spellsFlow;
        TextBox logBox;
        CheckBox autoImportBox;
        CheckBox riotFallbackBox;
        CheckBox overlayBox;
        CheckBox startupBox;
        TrackBar opacityTrack;
        Label patchLabel;
        Label assistantLabel;
        NotifyIcon trayIcon;
        Panel favoritesPanel;
        System.Windows.Forms.Timer timer;
        OverlayForm overlay = new OverlayForm();

        string phase = "";
        int currentChampionId = 0;
        string currentPosition = "";
        Build currentBuild = null;
        int previewChampionId = 0;
        Build previewBuild = null;
        List<EnemyInfo> enemies = new List<EnemyInfo>();
        List<EnemyInfo> allies = new List<EnemyInfo>();
        string enemiesKey = "";
        Dictionary<string, string> config = new Dictionary<string, string>();
        bool loadingConfig = false;
        string patchVersion = "";
        bool inGame = false;
        double lastSnapshotAt = -100;
        List<Dictionary<string, object>> snapshots = new List<Dictionary<string, object>>();
        string gameChampion = "";
        double lastGameTime = 0;
        int lastLevel = 0;
        int lastCoreOwned = -1;
        bool lastNextAffordable = false;
        string spikeMessage = "";
        double spikeUntil = 0;
        bool scoutedThisGame = false;
        bool scoutHintLogged = false;
        int lastCs = 0, lastKills = 0, lastDeaths = 0, lastAssists = 0;
        string candidateKey = "";
        int candidateCount = 0;
        string lastImportedKey = "";
        string manualLockfile = "";
        string lastLogMessage = "";
        DateTime lastLogTime = DateTime.MinValue;
        int lastRiotDiagChampion = 0;
        int splashForChampion = 0;
        Dictionary<string, Build> riotPreviewCache = new Dictionary<string, Build>();
        HashSet<string> riotPreviewLoading = new HashSet<string>();
        Dictionary<int, List<Dictionary<string, string>>> prosCache =
            new Dictionary<int, List<Dictionary<string, string>>>();
        Dictionary<string, int> itemIdsByEnglishName = new Dictionary<string, int>();
        public const string AppVersion = "0.4.0";
        Dictionary<string, Build> autoBuilds = new Dictionary<string, Build>();
        HashSet<string> autoLoading = new HashSet<string>();
        string selectedVariant = "Padrao";
        string suggestedVariant = "Padrao";
        bool variantManual = false;
        List<HudButton> variantButtons = new List<HudButton>();
        Dictionary<string, string> matchupNotes = new Dictionary<string, string>();
        TextBox noteBox;
        string lpText = "";
        int lpTotal = -1;
        DateTime lastLpFetch = DateTime.MinValue;
        bool soundAlerts = false;
        double overlayScale = 1.0;
        bool autoUpdate = false;
        bool updateChecked = false;
        HashSet<string> objectiveAlerted = new HashSet<string>();

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        const int WM_HOTKEY = 0x0312;

        public MainForm()
        {
            Text = "Feeh Builds - Hextech Premium";
            Icon = LoadAppIcon();
            Size = new Size(1300, 830);
            MinimumSize = new Size(1180, 780);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Body(10f);
            DoubleBuffered = true;

            BuildSidebar();
            BuildTopbar();
            BuildHero();
            BuildOverlayPreview();
            BuildCards();
            BuildBottom();

            LoadConfig();
            LoadStaticCache();
            LoadBuilds();
            LoadAutoCache();
            LoadNotes();
            RefreshFavorites();
            ApplyConfigToUi();
            SetupTrayIcon();
            UpdatePreview(0, null);
            UpdateAssistant();
            Log("Feeh Builds v0.4.0 // Hextech Premium pronto.");
            Log("Aberto em " + startupWatch.ElapsedMilliseconds + " ms" +
                (staticDataFromCache ? " (dados do cache em disco; atualizo em segundo plano)." : "."));
            Log("Teste em Treino/Normal. Deixe 1 pagina de runas livre na primeira importacao.");
            Log("Jogo em Janela sem bordas pro overlay aparecer. F8 overlay, F9 click-through.");
            FetchPatchVersion();
            CheckForUpdates(false);

            RegisterHotKey(Handle, 1, 0, (uint)Keys.F8);
            RegisterHotKey(Handle, 2, 0, (uint)Keys.F9);
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 1000;
            timer.Tick += delegate { Poll(); };
            timer.Start();
            overlay.Visible = overlayBox.Checked;
        }

        // ---------- construcao da tela ----------
        Label MakeLabel(Control parent, string text, int x, int y, int w, int h, Font font, Color color)
        {
            Label l = new Label();
            l.Text = text; l.Location = new Point(x, y); l.Size = new Size(w, h);
            l.Font = font; l.ForeColor = color; l.BackColor = Color.Transparent;
            parent.Controls.Add(l);
            return l;
        }
        CheckBox MakeCheck(Control parent, string text, int x, int y, bool value)
        {
            CheckBox c = new CheckBox();
            c.Text = text; c.Location = new Point(x, y); c.Size = new Size(172, 22);
            c.Checked = value; c.ForeColor = Theme.Text; c.BackColor = Color.Transparent;
            c.Font = Theme.Body(8.5f);
            parent.Controls.Add(c);
            return c;
        }
        HudButton MakeButton(Control parent, string text, int x, int y, int w, int h, bool primary)
        {
            HudButton b = new HudButton();
            b.Text = text; b.Location = new Point(x, y); b.Size = new Size(w, h);
            b.Primary = primary;
            parent.Controls.Add(b);
            return b;
        }

        void BuildSidebar()
        {
            Panel side = new Panel();
            side.Location = new Point(0, 0); side.Size = new Size(200, 860);
            side.BackColor = Theme.Sidebar;
            side.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(side);
            side.Paint += delegate(object s, PaintEventArgs e)
            {
                using (SolidBrush gold = new SolidBrush(Theme.Red))
                    e.Graphics.FillRectangle(gold, 198, 0, 2, side.Height);
            };

            MakeLabel(side, "FEEH", 20, 18, 160, 34, Theme.Title(24f), Theme.Text);
            MakeLabel(side, "BUILDS // HEXTECH", 20, 54, 160, 22, Theme.Title(11f), Theme.Red);

            string[] menu = new string[] { "BUILDS", "OVERLAY", "MATCHUP", "CONFIG" };
            for (int i = 0; i < menu.Length; i++)
            {
                int y = 104 + i * 46;
                Panel item = new Panel();
                item.Location = new Point(12, y); item.Size = new Size(176, 38);
                item.BackColor = i == 0 ? Theme.RedDark : Color.Transparent;
                item.Cursor = Cursors.Hand;
                Label l = MakeLabel(item, menu[i], 16, 8, 150, 24, Theme.Title(11f), i == 0 ? Theme.Text : Theme.Muted);
                int index = i;
                EventHandler click = delegate
                {
                    if (index == 1) overlayBox.Checked = !overlayBox.Checked;
                    if (index == 3) OpenSettings();
                    if (index == 2) Log("Matchup: o time inimigo aparece no painel MATCHUP durante a selecao.");
                };
                item.Click += click; l.Click += click;
                side.Controls.Add(item);
            }

            MakeLabel(side, "FAVORITOS", 20, 302, 160, 22, Theme.Title(10f), Theme.Muted);
            favoritesPanel = new Panel();
            favoritesPanel.Location = new Point(12, 330);
            favoritesPanel.Size = new Size(176, 184);
            favoritesPanel.BackColor = Color.Transparent;
            side.Controls.Add(favoritesPanel);

            autoImportBox = MakeCheck(side, "Importacao automatica", 16, 524, true);
            riotFallbackBox = MakeCheck(side, "Runa recomendada Riot", 16, 548, true);
            overlayBox = MakeCheck(side, "Overlay (F8/F9)", 16, 572, true);
            startupBox = MakeCheck(side, "Abrir com o Windows", 16, 596, false);
            autoImportBox.CheckedChanged += delegate { SaveConfigFromUi(); };
            riotFallbackBox.CheckedChanged += delegate { SaveConfigFromUi(); };
            overlayBox.CheckedChanged += delegate { overlay.Visible = overlayBox.Checked; SaveConfigFromUi(); };
            startupBox.CheckedChanged += delegate { ApplyStartupSetting(); SaveConfigFromUi(); };

            MakeLabel(side, "Opacidade do overlay", 16, 624, 172, 20, Theme.Body(8.5f), Theme.Muted);
            opacityTrack = new TrackBar();
            opacityTrack.Location = new Point(12, 644); opacityTrack.Size = new Size(176, 30);
            opacityTrack.Minimum = 40; opacityTrack.Maximum = 100; opacityTrack.Value = 92;
            opacityTrack.TickStyle = TickStyle.None;
            opacityTrack.BackColor = Theme.Sidebar;
            opacityTrack.ValueChanged += delegate
            {
                overlay.Opacity = opacityTrack.Value / 100.0;
                SaveConfigFromUi();
            };
            side.Controls.Add(opacityTrack);

            statusLabel = MakeLabel(side, "Client: procurando...", 16, 684, 172, 48, Theme.Body(8.5f), Theme.Muted);
            HudButton editor = MakeButton(side, "Editor", 16, 738, 54, 32, false);
            editor.Font = Theme.Title(8.5f);
            editor.Click += delegate { OpenBuildEditor(); };
            HudButton opgg = MakeButton(side, "OP.GG", 74, 738, 54, 32, false);
            opgg.Font = Theme.Title(8.5f);
            opgg.Click += delegate { OpenOpgg(); };
            HudButton pros = MakeButton(side, "PROS", 132, 738, 56, 32, true);
            pros.Font = Theme.Title(8.5f);
            pros.Click += delegate { OpenPros(); };
            HudButton shortcut = MakeButton(side, "Atalho na area de trabalho", 16, 774, 172, 28, false);
            shortcut.Font = Theme.Title(9f);
            shortcut.Click += delegate { CreateDesktopShortcut(); };
            MakeLabel(side, "v0.4.0 // Hextech Premium", 16, 806, 172, 20, Theme.Body(8f), Theme.Muted);
        }

        void BuildTopbar()
        {
            Panel top = new Panel();
            top.Location = new Point(200, 0); top.Size = new Size(1120, 54);
            top.BackColor = Theme.Bg;
            top.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(top);
            MakeLabel(top, "BUILD DO CAMPEAO", 24, 15, 260, 26, Theme.Title(13f), Theme.Text);
            searchBox = new TextBox();
            searchBox.Location = new Point(300, 12); searchBox.Size = new Size(280, 30);
            searchBox.BackColor = Theme.Panel2; searchBox.ForeColor = Theme.Text;
            searchBox.BorderStyle = BorderStyle.FixedSingle; searchBox.Font = Theme.Body(10f);
            top.Controls.Add(searchBox);
            MakeLabel(top, "buscar campeao + Enter", 592, 8, 190, 20, Theme.Body(8.5f), Theme.Muted);
            patchLabel = MakeLabel(top, "patch: buscando...", 592, 30, 190, 20, Theme.Body(8.5f), Theme.Orange);
            searchBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { SearchChampion(searchBox.Text); e.SuppressKeyPress = true; }
            };
            phaseLabel = MakeLabel(top, "CLIENT DESCONECTADO", 820, 15, 276, 26, Theme.Title(11f), Theme.Red);
            phaseLabel.TextAlign = ContentAlignment.MiddleRight;
        }

        void BuildHero()
        {
            heroPanel = new Panel();
            heroPanel.Location = new Point(224, 70); heroPanel.Size = new Size(752, 292);
            heroPanel.BackColor = Theme.Panel;
            heroPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(heroPanel);
            heroPanel.Paint += PaintHero;
            string[] variants = new string[] { "Padrao", "Vs AP", "Vs tanque/cura" };
            for (int i = 0; i < variants.Length; i++)
            {
                string captured = variants[i];
                HudButton vb = MakeButton(heroPanel, captured, 400 + i * 118, 246, 110, 32, i == 0);
                vb.Font = Theme.Title(9f);
                vb.Click += delegate
                {
                    selectedVariant = captured;
                    variantManual = true;
                    UpdateVariantButtons();
                    UpdateCards(previewBuild);
                    Log("Variante selecionada: " + captured);
                };
                variantButtons.Add(vb);
            }
        }
        void UpdateVariantButtons()
        {
            foreach (HudButton vb in variantButtons)
            {
                string name = vb.Text.Replace(" (sugerida)", "");
                vb.Primary = name == selectedVariant;
                vb.Text = name + (name == suggestedVariant && KnownCount(enemies) > 0 && name != "Padrao"
                    ? " (sugerida)" : "");
                vb.Invalidate();
            }
        }

        void PaintHero(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = heroPanel.Width, h = heroPanel.Height;
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, w, h), Color.FromArgb(10, 34, 56), Color.FromArgb(6, 16, 28), 0f))
                g.FillRectangle(bg, 0, 0, w, h);
            if (heroSplash != null)
            {
                int imgW = (int)(w * 0.62);
                Rectangle dest = new Rectangle(w - imgW, 0, imgW, h);
                float scale = Math.Max((float)dest.Width / heroSplash.Width, (float)dest.Height / heroSplash.Height);
                int srcW = (int)(dest.Width / scale), srcH = (int)(dest.Height / scale);
                Rectangle src = new Rectangle(heroSplash.Width - srcW, 0, srcW, srcH);
                g.DrawImage(heroSplash, dest, src, GraphicsUnit.Pixel);
                using (LinearGradientBrush fade = new LinearGradientBrush(
                    new Rectangle(w - imgW, 0, imgW, h),
                    Color.FromArgb(255, 8, 26, 44), Color.FromArgb(0, 8, 26, 44), 0f))
                    g.FillRectangle(fade, w - imgW, 0, imgW, h);
            }
            using (SolidBrush red = new SolidBrush(Theme.Red))
                g.FillRectangle(red, 0, 0, 6, h);
            using (Pen pen = new Pen(Theme.Border, 1.5f))
                g.DrawPolygon(pen, AngularPanel.Polygon(w, h, 22));

            TextRenderer.DrawText(g, heroTitle, Theme.Title(34f), new Point(30, 34), Theme.Text);
            TextRenderer.DrawText(g, heroSubtitle, Theme.Body(12f), new Point(32, 96), Theme.Muted);
            if (heroBadge.Length > 0)
            {
                Size size = TextRenderer.MeasureText(heroBadge, Theme.Title(10f));
                Rectangle badge = new Rectangle(32, 140, size.Width + 28, 34);
                using (SolidBrush brush = new SolidBrush(Theme.Red))
                    g.FillPolygon(brush, OffsetPolygon(AngularPanel.Polygon(badge.Width, badge.Height, 10), badge.X, badge.Y));
                TextRenderer.DrawText(g, heroBadge, Theme.Title(10f), badge, Theme.Bg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            TextRenderer.DrawText(g, "IMPORTACAO AUTOMATICA // RUNAS + FEITICOS + ITENS",
                Theme.Title(9f), new Point(32, h - 42), Theme.Orange);
        }
        Point[] OffsetPolygon(Point[] pts, int dx, int dy)
        {
            Point[] result = new Point[pts.Length];
            for (int i = 0; i < pts.Length; i++) result[i] = new Point(pts[i].X + dx, pts[i].Y + dy);
            return result;
        }

        void BuildOverlayPreview()
        {
            AngularPanel panel = new AngularPanel();
            panel.Location = new Point(992, 70); panel.Size = new Size(304, 292);
            panel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(panel);
            MakeLabel(panel, "OVERLAY EM JOGO", 18, 14, 260, 26, Theme.Title(12f), Theme.Red);
            overlayPreview = MakeLabel(panel, "Aguardando partida...\n\nF8 mostra/esconde\nF9 click-through",
                18, 46, 268, 132, Theme.Mono(9f), Theme.Text);
            MakeLabel(panel, "ASSISTENTE //", 18, 184, 260, 24, Theme.Title(11f), Theme.Orange);
            assistantLabel = MakeLabel(panel, "Ban/pick e situacionais aparecem na selecao.",
                18, 210, 268, 76, Theme.Body(8.5f), Theme.Text);
        }

        AngularPanel MakeCard(int x, int y, int w, int h, string title)
        {
            AngularPanel card = new AngularPanel();
            card.Location = new Point(x, y); card.Size = new Size(w, h);
            Controls.Add(card);
            MakeLabel(card, title, 18, 12, w - 36, 26, Theme.Title(12f), Theme.Text);
            Panel rule = new Panel();
            rule.Location = new Point(18, 42); rule.Size = new Size(54, 3);
            rule.BackColor = Theme.Red;
            card.Controls.Add(rule);
            return card;
        }

        void BuildCards()
        {
            AngularPanel runes = MakeCard(224, 378, 368, 216, "RUNAS //");
            runesFlow = new FlowLayoutPanel();
            runesFlow.Location = new Point(14, 54); runesFlow.Size = new Size(340, 104);
            runesFlow.BackColor = Color.Transparent;
            runes.Controls.Add(runesFlow);
            runesInfo = MakeLabel(runes, "Aguardando campeao...", 18, 166, 332, 40, Theme.Body(9f), Theme.Muted);

            AngularPanel items = MakeCard(608, 378, 368, 216, "ITENS CORE //");
            itemsFlow = new FlowLayoutPanel();
            itemsFlow.Location = new Point(14, 54); itemsFlow.Size = new Size(340, 104);
            itemsFlow.BackColor = Color.Transparent;
            items.Controls.Add(itemsFlow);
            itemsInfo = MakeLabel(items, "Aguardando campeao...", 18, 166, 332, 40, Theme.Body(9f), Theme.Muted);

            AngularPanel matchup = MakeCard(992, 378, 304, 216, "MATCHUP //");
            matchup.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            matchupPanel = new Panel();
            matchupPanel.Location = new Point(14, 52); matchupPanel.Size = new Size(276, 152);
            matchupPanel.BackColor = Color.Transparent;
            matchup.Controls.Add(matchupPanel);
        }

        void BuildBottom()
        {
            AngularPanel skills = MakeCard(224, 610, 752, 118, "HABILIDADES + FEITICOS //");
            skillsLabel = MakeLabel(skills, "Q  >  W  >  E     R sempre que der", 18, 58, 430, 40, Theme.Title(16f), Theme.Text);
            spellsFlow = new FlowLayoutPanel();
            spellsFlow.Location = new Point(470, 48); spellsFlow.Size = new Size(260, 62);
            spellsFlow.BackColor = Color.Transparent;
            skills.Controls.Add(spellsFlow);

            AngularPanel actions = MakeCard(992, 610, 304, 118, "ACAO //");
            actions.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            HudButton importButton = MakeButton(actions, "IMPORTAR BUILD", 18, 50, 268, 40, true);
            importButton.Click += delegate { ImportCurrent(true); };

            HudButton edit = MakeButton(this, "Editar builds.json", 224, 742, 150, 34, false);
            edit.Click += delegate { OpenBuildsFile(); };
            HudButton reload = MakeButton(this, "Recarregar", 386, 742, 120, 34, false);
            reload.Click += delegate { LoadBuilds(); RefreshFavorites(); Log("builds.json recarregado: " + builds.Count + " build(s)."); };
            HudButton lockfile = MakeButton(this, "Apontar lockfile", 518, 742, 150, 34, false);
            lockfile.Click += delegate { PickLockfile(); };
            HudButton history = MakeButton(this, "HISTORICO", 680, 742, 130, 34, true);
            history.Click += delegate { OpenHistory(); };

            logBox = new TextBox();
            logBox.Location = new Point(822, 742); logBox.Size = new Size(474, 92);
            logBox.Multiline = true; logBox.ReadOnly = true; logBox.ScrollBars = ScrollBars.Vertical;
            logBox.BackColor = Color.FromArgb(8, 22, 38); logBox.ForeColor = Theme.Muted;
            logBox.BorderStyle = BorderStyle.FixedSingle; logBox.Font = Theme.Mono(8.5f);
            logBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(logBox);
        }

        void OpenBuildsFile()
        {
            try { System.Diagnostics.Process.Start(BuildsPath()); }
            catch (Exception ex) { Log("Nao abriu builds.json: " + ex.Message); }
        }

        // CONFIG: janela interna do app (nunca abre codigo direto).
        void OpenSettings()
        {
            Form dialog = new Form();
            dialog.Text = "Feeh Builds - Configuracoes";
            dialog.Icon = LoadAppIcon();
            dialog.Size = new Size(520, 820);
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.BackColor = Theme.Bg;
            dialog.ForeColor = Theme.Text;
            dialog.Font = Theme.Body(10f);
            dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
            dialog.MaximizeBox = false;
            dialog.MinimizeBox = false;

            MakeLabel(dialog, "CONFIGURACOES //", 24, 18, 320, 30, Theme.Title(16f), Theme.Text);
            MakeLabel(dialog, "Feeh Builds v0.4.0 // Hextech Premium" +
                (patchVersion.Length > 0 ? "  |  patch " + patchVersion : ""),
                24, 50, 460, 22, Theme.Body(9f), Theme.Muted);

            CheckBox auto = MakeCheck(dialog, "Importacao automatica (runas + feiticos + itens)", 24, 92, autoImportBox.Checked);
            auto.Size = new Size(460, 24);
            auto.CheckedChanged += delegate { autoImportBox.Checked = auto.Checked; };
            CheckBox riot = MakeCheck(dialog, "Runa recomendada da Riot quando nao ha build curada", 24, 124, riotFallbackBox.Checked);
            riot.Size = new Size(460, 24);
            riot.CheckedChanged += delegate { riotFallbackBox.Checked = riot.Checked; };
            CheckBox ovl = MakeCheck(dialog, "Overlay em jogo (F8 mostra/esconde, F9 click-through)", 24, 156, overlayBox.Checked);
            ovl.Size = new Size(460, 24);
            ovl.CheckedChanged += delegate { overlayBox.Checked = ovl.Checked; };
            CheckBox startup = MakeCheck(dialog, "Abrir com o Windows", 24, 188, startupBox.Checked);
            startup.Size = new Size(460, 24);
            startup.CheckedChanged += delegate { startupBox.Checked = startup.Checked; };

            MakeLabel(dialog, "Opacidade do overlay", 24, 228, 300, 22, Theme.Body(9f), Theme.Muted);
            TrackBar opacity = new TrackBar();
            opacity.Location = new Point(24, 252); opacity.Size = new Size(440, 34);
            opacity.Minimum = 40; opacity.Maximum = 100;
            opacity.Value = Math.Max(40, Math.Min(100, opacityTrack.Value));
            opacity.TickStyle = TickStyle.None;
            opacity.BackColor = Theme.Bg;
            opacity.ValueChanged += delegate { opacityTrack.Value = opacity.Value; };
            dialog.Controls.Add(opacity);

            bool hasKey = ConfigGet("riotApiKey", "").Length > 0;
            MakeLabel(dialog, "Scouting (API da Riot): " + (hasKey
                ? "chave configurada no config.txt."
                : "sem chave. Adicione riotApiKey=SUA_CHAVE no config.txt pra ativar."),
                24, 300, 470, 40, Theme.Body(9f), hasKey ? Theme.Green : Theme.Muted);

            HudButton shortcutBtn = MakeButton(dialog, "Criar atalho na area de trabalho", 24, 352, 228, 36, false);
            shortcutBtn.Click += delegate { CreateDesktopShortcut(); };
            HudButton lockBtn = MakeButton(dialog, "Apontar lockfile", 264, 352, 228, 36, false);
            lockBtn.Click += delegate { PickLockfile(); };
            HudButton folderBtn = MakeButton(dialog, "Abrir pasta do app", 24, 400, 228, 36, false);
            folderBtn.Click += delegate
            {
                try { System.Diagnostics.Process.Start(AppDir()); }
                catch (Exception ex) { Log("Pasta do app: " + ex.Message); }
            };
            HudButton buildsBtn = MakeButton(dialog, "Editar builds.json (avancado)", 264, 400, 228, 36, false);
            buildsBtn.Click += delegate { OpenBuildsFile(); };
            HudButton configBtn = MakeButton(dialog, "Abrir config.txt", 24, 448, 228, 36, false);
            configBtn.Click += delegate
            {
                try
                {
                    if (!File.Exists(ConfigPath())) SaveConfigFromUi();
                    System.Diagnostics.Process.Start(ConfigPath());
                }
                catch (Exception ex) { Log("config.txt: " + ex.Message); }
            };
            HudButton editorBtn = MakeButton(dialog, "Editor de builds", 264, 448, 228, 36, false);
            editorBtn.Click += delegate { OpenBuildEditor(); };

            CheckBox sound = MakeCheck(dialog, "Alertas sonoros (power spike e objetivo, bip curto)", 24, 496, soundAlerts);
            sound.Size = new Size(460, 24);
            sound.CheckedChanged += delegate { soundAlerts = sound.Checked; SaveConfigFromUi(); };
            MakeLabel(dialog, "Escala do overlay", 24, 526, 300, 22, Theme.Body(9f), Theme.Muted);
            TrackBar scaleTrack = new TrackBar();
            scaleTrack.Location = new Point(24, 548); scaleTrack.Size = new Size(440, 34);
            scaleTrack.Minimum = 70; scaleTrack.Maximum = 140;
            scaleTrack.Value = Math.Max(70, Math.Min(140, (int)(overlayScale * 100)));
            scaleTrack.TickStyle = TickStyle.None;
            scaleTrack.BackColor = Theme.Bg;
            scaleTrack.ValueChanged += delegate
            {
                overlayScale = scaleTrack.Value / 100.0;
                overlay.SetScale(overlayScale);
                SaveConfigFromUi();
            };
            dialog.Controls.Add(scaleTrack);

            MakeLabel(dialog, "ATUALIZACAO DO APP // versao atual " + AppVersion, 24, 592, 460, 22,
                Theme.Title(10f), Theme.Red);
            string updateUrl = ConfigGet("updateUrl", "https://raw.githubusercontent.com/felipeeaugusto98-hash/feeh-builds/main");
            Label updateStatus = MakeLabel(dialog, updateUrl.Length == 0
                ? "Atualizacao automatica nao configurada (defina updateUrl abaixo)."
                : "Fonte: " + updateUrl, 24, 616, 470, 22, Theme.Body(8.5f), Theme.Muted);
            TextBox urlBox = new TextBox();
            urlBox.Location = new Point(24, 642); urlBox.Size = new Size(320, 28);
            urlBox.Text = updateUrl;
            urlBox.BackColor = Theme.Panel2; urlBox.ForeColor = Theme.Text;
            urlBox.BorderStyle = BorderStyle.FixedSingle; urlBox.Font = Theme.Body(9f);
            dialog.Controls.Add(urlBox);
            HudButton saveUrl = MakeButton(dialog, "Salvar URL", 352, 642, 140, 30, false);
            saveUrl.Click += delegate
            {
                config["updateUrl"] = urlBox.Text.Trim();
                SaveConfig();
                updateStatus.Text = urlBox.Text.Trim().Length == 0
                    ? "Atualizacao automatica nao configurada."
                    : "Fonte salva: " + urlBox.Text.Trim();
                Log("updateUrl salvo no config.txt.");
            };
            CheckBox autoUpd = MakeCheck(dialog, "Atualizar automaticamente (sem perguntar)", 24, 678, autoUpdate);
            autoUpd.Size = new Size(340, 24);
            autoUpd.CheckedChanged += delegate { autoUpdate = autoUpd.Checked; SaveConfigFromUi(); };
            HudButton checkUpd = MakeButton(dialog, "Verificar atualizacoes", 24, 706, 228, 36, false);
            checkUpd.Click += delegate { CheckForUpdates(true); };

            MakeLabel(dialog, "As mudancas valem na hora e ficam salvas no config.txt.",
                24, 752, 470, 22, Theme.Body(8.5f), Theme.Muted);
            HudButton close = MakeButton(dialog, "FECHAR", 24, 776, 468, 42, true);
            close.Click += delegate { dialog.Close(); };

            dialog.ShowDialog(this);
            dialog.Dispose();
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == 1) overlayBox.Checked = !overlayBox.Checked;
                if (id == 2)
                {
                    overlay.ToggleClickThrough();
                    Log("Overlay click-through: " + (overlay.ClickThrough ? "LIGADO" : "desligado"));
                }
            }
            base.WndProc(ref m);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SaveConfigFromUi();
            if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); }
            UnregisterHotKey(Handle, 1);
            UnregisterHotKey(Handle, 2);
            base.OnFormClosed(e);
        }

        // ---------- dados locais ----------
        string AppDir() { return AppDomain.CurrentDomain.BaseDirectory; }
        string BuildsPath()
        {
            string besideExe = Path.Combine(AppDir(), "builds.json");
            if (File.Exists(besideExe)) return besideExe;
            return Path.Combine(Directory.GetCurrentDirectory(), "builds.json");
        }
        string ConfigPath() { return Path.Combine(AppDir(), "config.txt"); }
        void LoadConfig()
        {
            try
            {
                string cfg = ConfigPath();
                if (!File.Exists(cfg)) return;
                string[] lines = File.ReadAllLines(cfg, Encoding.UTF8);
                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0) continue;
                    int eq = line.IndexOf('=');
                    if (eq > 0) config[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                    else if (manualLockfile.Length == 0) manualLockfile = line; // formato antigo: so o caminho
                }
                string saved;
                if (config.TryGetValue("lockfile", out saved) && saved.Length > 0) manualLockfile = saved;
            }
            catch { }
        }
        string ConfigGet(string key, string fallback)
        {
            string value;
            return config.TryGetValue(key, out value) && value.Length > 0 ? value : fallback;
        }
        bool ConfigBool(string key, bool fallback)
        {
            string value = ConfigGet(key, fallback ? "1" : "0");
            return value == "1" || value.ToLowerInvariant() == "true";
        }
        void SaveConfig()
        {
            try
            {
                if (manualLockfile.Length > 0) config["lockfile"] = manualLockfile;
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string> pair in config)
                    sb.AppendLine(pair.Key + "=" + pair.Value);
                File.WriteAllText(ConfigPath(), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
        void SaveConfigFromUi()
        {
            if (loadingConfig) return;
            config["autoImport"] = autoImportBox.Checked ? "1" : "0";
            config["riotFallback"] = riotFallbackBox.Checked ? "1" : "0";
            config["overlay"] = overlayBox.Checked ? "1" : "0";
            config["startWithWindows"] = startupBox.Checked ? "1" : "0";
            config["overlayOpacity"] = opacityTrack.Value.ToString();
            config["soundAlerts"] = soundAlerts ? "1" : "0";
            config["overlayScale"] = overlayScale.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            config["autoUpdate"] = autoUpdate ? "1" : "0";
            config["overlayX"] = overlay.Location.X.ToString();
            config["overlayY"] = overlay.Location.Y.ToString();
            SaveConfig();
        }
        void ApplyConfigToUi()
        {
            loadingConfig = true;
            try
            {
                autoImportBox.Checked = ConfigBool("autoImport", true);
                riotFallbackBox.Checked = ConfigBool("riotFallback", true);
                overlayBox.Checked = ConfigBool("overlay", true);
                startupBox.Checked = ConfigBool("startWithWindows", false);
                int opacity;
                if (int.TryParse(ConfigGet("overlayOpacity", "92"), out opacity))
                    opacityTrack.Value = Math.Max(40, Math.Min(100, opacity));
                overlay.Opacity = opacityTrack.Value / 100.0;
                int ox, oy;
                if (int.TryParse(ConfigGet("overlayX", ""), out ox) && int.TryParse(ConfigGet("overlayY", ""), out oy))
                    overlay.Location = new Point(ox, oy);
                overlay.Moved = delegate { SaveConfigFromUi(); };
                soundAlerts = ConfigBool("soundAlerts", false);
                autoUpdate = ConfigBool("autoUpdate", false);
                double scale;
                if (double.TryParse(ConfigGet("overlayScale", "1.00"),
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out scale))
                    overlayScale = Math.Max(0.7, Math.Min(1.4, scale));
                overlay.SetScale(overlayScale);
            }
            finally { loadingConfig = false; }
        }
        string StartupBatPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "FeehBuilds.bat");
        }
        void ApplyStartupSetting()
        {
            if (loadingConfig) return;
            try
            {
                if (startupBox.Checked)
                {
                    string bat = "@echo off\r\nstart \"\" \"" + Application.ExecutablePath + "\"\r\n";
                    File.WriteAllText(StartupBatPath(), bat);
                    Log("Abrir com o Windows: LIGADO (" + StartupBatPath() + ")");
                }
                else
                {
                    if (File.Exists(StartupBatPath())) File.Delete(StartupBatPath());
                    Log("Abrir com o Windows: desligado.");
                }
            }
            catch (Exception ex) { Log("Startup: " + ex.Message); }
        }
        Icon LoadAppIcon()
        {
            try
            {
                string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FeehBuilds.ico");
                if (File.Exists(ico)) return new Icon(ico);
            }
            catch { }
            return SystemIcons.Application;
        }
        void SetupTrayIcon()
        {
            try
            {
                trayIcon = new NotifyIcon();
                trayIcon.Icon = LoadAppIcon();
                trayIcon.Text = "Feeh Builds v0.4.0";
                trayIcon.Visible = true;
                ContextMenuStrip menu = new ContextMenuStrip();
                ToolStripMenuItem show = new ToolStripMenuItem("Mostrar Feeh Builds");
                show.Click += delegate { Show(); WindowState = FormWindowState.Normal; Activate(); };
                ToolStripMenuItem shortcutItem = new ToolStripMenuItem("Criar atalho na area de trabalho");
                shortcutItem.Click += delegate { CreateDesktopShortcut(); };
                menu.Items.Add(shortcutItem);
                ToolStripMenuItem exit = new ToolStripMenuItem("Sair");
                exit.Click += delegate { Close(); };
                menu.Items.Add(show);
                menu.Items.Add(exit);
                trayIcon.ContextMenuStrip = menu;
                trayIcon.DoubleClick += delegate { Show(); WindowState = FormWindowState.Normal; Activate(); };
            }
            catch { }
        }
        void CreateDesktopShortcut()
        {
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string lnk = Path.Combine(desktop, "Feeh Builds.lnk");
                string exe = Application.ExecutablePath;
                string workDir = AppDir().TrimEnd('\\');
                string script =
                    "$ws = New-Object -ComObject WScript.Shell; " +
                    "$s = $ws.CreateShortcut('" + lnk.Replace("'", "''") + "'); " +
                    "$s.TargetPath = '" + exe.Replace("'", "''") + "'; " +
                    "$s.WorkingDirectory = '" + workDir.Replace("'", "''") + "'; " +
                    "$s.IconLocation = '" + Path.Combine(AppDir(), "FeehBuilds.ico").Replace("'", "''") + ",0'; " +
                    "$s.Description = 'Feeh Builds - builds do LoL'; " +
                    "$s.Save()";
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + script + "\"";
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                using (System.Diagnostics.Process proc = System.Diagnostics.Process.Start(psi))
                {
                    if (proc != null) proc.WaitForExit(10000);
                }
                if (File.Exists(lnk)) Log("Atalho criado na area de trabalho: Feeh Builds.lnk");
                else Log("Atalho nao foi criado. Tenta pelo CRIAR-ATALHO.bat na pasta do app.");
            }
            catch (Exception ex) { Log("Atalho falhou: " + ex.Message + " (tenta o CRIAR-ATALHO.bat)"); }
        }
        void PickLockfile()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Selecione o arquivo lockfile na pasta do League of Legends";
            dialog.Filter = "lockfile|lockfile|Todos os arquivos|*.*";
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                manualLockfile = dialog.FileName;
                SaveConfig();
                Log("Lockfile manual salvo: " + manualLockfile);
            }
        }
        void FetchPatchVersion()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                string version = "";
                try
                {
                    string text = HttpLocal.Request("GET",
                        "https://ddragon.leagueoflegends.com/api/versions.json", null, null, null, 4000);
                    List<object> versions = Json.AsList(Json.Parse(text));
                    if (versions.Count > 0) version = versions[0].ToString();
                }
                catch { }
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            if (version.Length > 0)
                            {
                                patchVersion = version;
                                InvalidateAutoCacheForPatch(version);
                                patchLabel.Text = "patch atual: " + version;
                                Log("Patch atual (Data Dragon): " + version);
                            }
                            else patchLabel.Text = "patch: sem internet";
                        }));
                    }
                    catch { }
                }
            });
        }
        void OpenOpgg()
        {
            if (previewChampionId <= 0) { Log("OP.GG: selecione um campeao primeiro."); return; }
            string slug = ChampionName(previewChampionId).ToLowerInvariant()
                .Replace(" ", "").Replace("'", "").Replace(".", "");
            string url = "https://www.op.gg/champions/" + slug + "/build";
            try { System.Diagnostics.Process.Start(url); Log("OP.GG aberto: " + url); }
            catch (Exception ex) { Log("OP.GG nao abriu: " + ex.Message); }
        }

        // ---------- PROS: partidas profissionais via Leaguepedia (Cargo API publica) ----------
        string HttpGetText(string url, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.UserAgent = "FeehBuilds/0.4.0 (app pessoal)";
            using (WebResponse resp = req.GetResponse())
            using (StreamReader reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return reader.ReadToEnd();
        }
        void EnsureEnglishItemMap()
        {
            if (itemIdsByEnglishName.Count > 0) return;
            try
            {
                string version = patchVersion.Length > 0 ? patchVersion : "16.24.1";
                string json = HttpGetText("https://ddragon.leagueoflegends.com/cdn/" + version +
                    "/data/en_US/item.json", 8000);
                Dictionary<string, object> root = Json.AsDict(Json.Parse(json));
                Dictionary<string, object> data = Json.AsDict(Json.Get(root, "data"));
                foreach (KeyValuePair<string, object> pair in data)
                {
                    Dictionary<string, object> item = Json.AsDict(pair.Value);
                    if (item == null) continue;
                    string name = Json.GetString(item, "name");
                    int id;
                    if (name.Length == 0 || !int.TryParse(pair.Key, out id)) continue;
                    Dictionary<string, object> maps = Json.AsDict(Json.Get(item, "maps"));
                    bool onRift = maps == null || Json.GetBool(maps, "11", true);
                    int existing;
                    if (!itemIdsByEnglishName.TryGetValue(name, out existing) ||
                        (onRift && id < existing))
                        itemIdsByEnglishName[name] = id;
                }
            }
            catch (Exception ex) { Log("PROS: mapa de itens nao carregou: " + ex.Message); }
        }
        List<Dictionary<string, string>> FetchProsMatches(string championName)
        {
            string where = "SP.Champion='" + championName.Replace("'", "''") + "'";
            string url = "https://lol.fandom.com/api.php?action=cargoquery" +
                "&tables=" + Uri.EscapeDataString("ScoreboardPlayers=SP,ScoreboardGames=SG") +
                "&join_on=" + Uri.EscapeDataString("SP.GameId=SG.GameId") +
                "&fields=" + Uri.EscapeDataString(
                    "SP.Name=Player,SP.Team=Team,SP.Champion=Champion,SP.Role=Role,SP.Items=Items," +
                    "SP.Kills=Kills,SP.Deaths=Deaths,SP.Assists=Assists,SP.PlayerWin=Win," +
                    "SG.Tournament=Tournament,SG.DateTime_UTC=Date") +
                "&where=" + Uri.EscapeDataString(where) +
                "&order_by=" + Uri.EscapeDataString("SG.DateTime_UTC DESC") +
                "&limit=15&format=json";
            string json = HttpGetText(url, 10000);
            Dictionary<string, object> root = Json.AsDict(Json.Parse(json));
            List<Dictionary<string, string>> rows = new List<Dictionary<string, string>>();
            foreach (object raw in Json.AsList(Json.Get(root, "cargoquery")))
            {
                Dictionary<string, object> entry = Json.AsDict(raw);
                Dictionary<string, object> title = entry == null ? null : Json.AsDict(Json.Get(entry, "title"));
                if (title == null) continue;
                Dictionary<string, string> row = new Dictionary<string, string>();
                foreach (KeyValuePair<string, object> pair in title)
                    row[pair.Key] = pair.Value == null ? "" : pair.Value.ToString();
                rows.Add(row);
            }
            return rows;
        }
        void OpenPros()
        {
            int championId = previewChampionId > 0 ? previewChampionId : currentChampionId;
            if (championId <= 0) { Log("PROS: selecione um campeao primeiro (busca ou favorito)."); return; }
            string championName = ChampionName(championId);

            Form dialog = new Form();
            dialog.Text = "Feeh Builds - PROS // " + championName;
            dialog.Icon = LoadAppIcon();
            dialog.Size = new Size(880, 660);
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.BackColor = Theme.Bg;
            dialog.ForeColor = Theme.Text;
            dialog.Font = Theme.Body(10f);
            MakeLabel(dialog, "PROS // " + championName.ToUpperInvariant(), 24, 16, 500, 30, Theme.Title(16f), Theme.Text);
            Label status = MakeLabel(dialog, "Buscando partidas de pros...", 24, 50, 700, 22, Theme.Body(9f), Theme.Muted);
            Panel list = new Panel();
            list.Location = new Point(24, 82); list.Size = new Size(832, 470);
            list.AutoScroll = true; list.BackColor = Theme.Panel;
            dialog.Controls.Add(list);
            string slug = championName.ToLowerInvariant().Replace(" ", "").Replace("'", "").Replace(".", "");
            HudButton probuilds = MakeButton(dialog, "Abrir probuilds.net", 24, 566, 200, 38, false);
            probuilds.Click += delegate
            {
                try { System.Diagnostics.Process.Start("https://probuilds.net/champions/details/" + slug); }
                catch (Exception ex) { Log("probuilds: " + ex.Message); }
            };
            HudButton golgg = MakeButton(dialog, "Abrir gol.gg", 236, 566, 160, 38, false);
            golgg.Click += delegate
            {
                try { System.Diagnostics.Process.Start("https://gol.gg/"); }
                catch (Exception ex) { Log("gol.gg: " + ex.Message); }
            };
            MakeLabel(dialog, "Fonte: Leaguepedia (lol.fandom.com), API publica.",
                420, 576, 300, 22, Theme.Body(8f), Theme.Muted);
            HudButton close = MakeButton(dialog, "FECHAR", 736, 566, 120, 38, true);
            close.Click += delegate { dialog.Close(); };
            dialog.Show(this);

            List<Dictionary<string, string>> cached;
            lock (prosCache) { prosCache.TryGetValue(championId, out cached); }
            if (cached != null) { RenderProsRows(list, status, cached, championName); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Dictionary<string, string>> rows = null;
                string error = "";
                try
                {
                    EnsureEnglishItemMap();
                    rows = FetchProsMatches(championName);
                    lock (prosCache) { prosCache[championId] = rows; }
                }
                catch (Exception ex) { error = ex.Message; }
                if (!dialog.IsDisposed && dialog.IsHandleCreated)
                {
                    try
                    {
                        dialog.BeginInvoke(new MethodInvoker(delegate
                        {
                            if (dialog.IsDisposed) return;
                            if (rows == null)
                                status.Text = "Nao consegui buscar na Leaguepedia (" + error +
                                    "). Tenta de novo ou usa os botoes abaixo.";
                            else RenderProsRows(list, status, rows, championName);
                        }));
                    }
                    catch { }
                }
            });
        }
        string RowGet(Dictionary<string, string> row, string key)
        {
            string v;
            return row.TryGetValue(key, out v) ? v : "";
        }
        void RenderProsRows(Panel list, Label status,
            List<Dictionary<string, string>> rows, string championName)
        {
            list.Controls.Clear();
            if (rows.Count == 0)
            {
                status.Text = "Sem partidas profissionais recentes de " + championName +
                    " na Leaguepedia. Usa os botoes abaixo.";
                return;
            }
            status.Text = rows.Count + " partidas profissionais mais recentes de " + championName + ":";
            int y = 8;
            foreach (Dictionary<string, string> row in rows)
            {
                Panel card = new Panel();
                card.Location = new Point(8, y); card.Size = new Size(796, 66);
                card.BackColor = Theme.Panel2;
                list.Controls.Add(card);
                string date = RowGet(row, "Date");
                if (date.Length > 10) date = date.Substring(0, 10);
                bool win = RowGet(row, "Win") == "Yes";
                MakeLabel(card, date + "  " + RowGet(row, "Player") + " (" + RowGet(row, "Team") + ")",
                    10, 6, 360, 22, Theme.Title(10f), Theme.Text);
                MakeLabel(card, RowGet(row, "Tournament") + "  |  " + RowGet(row, "Role"),
                    10, 30, 360, 20, Theme.Body(8.5f), Theme.Muted);
                MakeLabel(card, win ? "VITORIA" : "DERROTA", 380, 6, 90, 22,
                    Theme.Title(10f), win ? Theme.Green : Theme.Red);
                MakeLabel(card, RowGet(row, "Kills") + "/" + RowGet(row, "Deaths") + "/" + RowGet(row, "Assists"),
                    380, 30, 90, 20, Theme.Body(9f), Theme.Text);
                int ix = 480;
                foreach (string rawName in RowGet(row, "Items").Split(';'))
                {
                    string itemName = rawName.Trim();
                    if (itemName.Length == 0 || ix > 740) continue;
                    int itemId;
                    string icon = null;
                    if (itemIdsByEnglishName.TryGetValue(itemName, out itemId))
                        itemIcons.TryGetValue(itemId, out icon);
                    Panel tile = MakeIconTile(icon, itemName, 30);
                    tile.Location = new Point(ix, 4);
                    card.Controls.Add(tile);
                    ix += 52;
                }
                y += 74;
            }
        }
        // ---------- build automatica (API publica do OP.GG) ----------
        string OpggPosition(string position)
        {
            if (position == "top") return "TOP";
            if (position == "jungle") return "JUNGLE";
            if (position == "middle") return "MID";
            if (position == "bottom") return "ADC";
            if (position == "utility") return "SUPPORT";
            return "";
        }
        string AutoKey(int championId, string position)
        {
            return championId + ":" + (string.IsNullOrEmpty(position) ? "any" : position);
        }
        Build ResolveBuild(int championId, string position)
        {
            Build curated = FindBuild(championId, position);
            if (curated != null && curated.Enabled) return curated;
            Build auto;
            lock (autoBuilds)
            {
                if (autoBuilds.TryGetValue(AutoKey(championId, position), out auto) && auto != null)
                    return auto;
                if (autoBuilds.TryGetValue(AutoKey(championId, ""), out auto) && auto != null)
                    return auto;
            }
            return curated; // exemplo desativado ou null
        }
        List<int> IdList(object raw)
        {
            List<int> ids = new List<int>();
            foreach (object o in Json.AsList(raw))
            {
                try { int id = Convert.ToInt32(o); if (id > 0) ids.Add(id); } catch { }
            }
            return ids;
        }
        Dictionary<string, object> FirstDict(object raw)
        {
            foreach (object o in Json.AsList(raw))
            {
                Dictionary<string, object> d = Json.AsDict(o);
                if (d != null) return d;
            }
            return null;
        }
        Build FetchOpggBuild(int championId, string position)
        {
            string pos = OpggPosition(position);
            if (pos.Length == 0)
            {
                // Sem rota conhecida: testa as rotas e fica com a mais jogada.
                Build best = null;
                foreach (string candidate in new string[] { "bottom", "middle", "top", "jungle", "utility" })
                {
                    try
                    {
                        Build b = FetchOpggBuild(championId, candidate);
                        if (b != null && (best == null || b.PickRate > best.PickRate)) best = b;
                    }
                    catch { }
                }
                return best;
            }
            string url = "https://lol-api-champion.op.gg/api/global/champions/ranked/" +
                championId + "/" + pos;
            string json = HttpGetText(url, 6000);
            Dictionary<string, object> root = Json.AsDict(Json.Parse(json));
            Dictionary<string, object> data = Json.AsDict(Json.Get(root, "data"));
            if (data == null) return null;
            Build build = new Build();
            build.ChampionId = championId;
            build.ChampionName = ChampionName(championId);
            build.Position = position;
            build.Enabled = true;
            build.Source = "OP.GG";
            build.Patch = patchVersion;
            build.Name = "Feeh Builds - " + build.ChampionName + " (OP.GG)";
            Dictionary<string, object> summary = Json.AsDict(Json.Get(data, "summary"));
            Dictionary<string, object> posEntry = FirstDict(Json.Get(summary, "positions"));
            Dictionary<string, object> stats = posEntry == null ? null : Json.AsDict(Json.Get(posEntry, "stats"));
            if (stats != null)
            {
                build.WinRate = Json.GetDouble(stats, "win_rate");
                build.PickRate = Json.GetDouble(stats, "pick_rate");
            }
            Dictionary<string, object> runes = FirstDict(Json.Get(data, "runes"));
            if (runes != null)
            {
                build.PrimaryStyleId = Json.GetInt(runes, "primary_page_id");
                build.SubStyleId = Json.GetInt(runes, "secondary_page_id");
                build.SelectedPerkIds.AddRange(IdList(Json.Get(runes, "primary_rune_ids")));
                build.SelectedPerkIds.AddRange(IdList(Json.Get(runes, "secondary_rune_ids")));
                build.SelectedPerkIds.AddRange(IdList(Json.Get(runes, "stat_mod_ids")));
            }
            Dictionary<string, object> spells = FirstDict(Json.Get(data, "summoner_spells"));
            List<int> spellIds = spells == null ? new List<int>() : IdList(Json.Get(spells, "ids"));
            if (spellIds.Count >= 2) { build.Spell1Id = spellIds[0]; build.Spell2Id = spellIds[1]; }
            Dictionary<string, object> skills = FirstDict(Json.Get(data, "skill_masteries"));
            List<string> skillIds = new List<string>();
            if (skills != null)
                foreach (object o in Json.AsList(Json.Get(skills, "ids"))) skillIds.Add(o.ToString());
            if (skillIds.Count > 0) build.SkillOrder = string.Join(" > ", skillIds.ToArray()) + "  (R sempre que der)";
            Dictionary<string, object> starter = FirstDict(Json.Get(data, "starter_items"));
            if (starter != null)
                build.Blocks.Add(new KeyValuePair<string, List<int>>("Inicio", IdList(Json.Get(starter, "ids"))));
            Dictionary<string, object> core = FirstDict(Json.Get(data, "core_items"));
            List<int> coreIds = core == null ? new List<int>() : IdList(Json.Get(core, "ids"));
            Dictionary<string, object> boots = FirstDict(Json.Get(data, "boots"));
            List<int> bootIds = boots == null ? new List<int>() : IdList(Json.Get(boots, "ids"));
            List<int> coreBlock = new List<int>(coreIds);
            foreach (int id in bootIds) if (!coreBlock.Contains(id)) coreBlock.Add(id);
            if (coreBlock.Count > 0)
                build.Blocks.Add(new KeyValuePair<string, List<int>>("Core + Botas", coreBlock));
            List<int> lastIds = new List<int>();
            foreach (object raw in Json.AsList(Json.Get(data, "last_items")))
            {
                Dictionary<string, object> entry = Json.AsDict(raw);
                if (entry == null) continue;
                foreach (int id in IdList(Json.Get(entry, "ids")))
                    if (!coreBlock.Contains(id) && !lastIds.Contains(id) && lastIds.Count < 8) lastIds.Add(id);
            }
            if (lastIds.Count > 0)
                build.Blocks.Add(new KeyValuePair<string, List<int>>("Situacional (OP.GG)", lastIds));
            foreach (object raw in Json.AsList(Json.Get(data, "counters")))
            {
                Dictionary<string, object> entry = Json.AsDict(raw);
                if (entry == null) continue;
                int play = Json.GetInt(entry, "play");
                int win = Json.GetInt(entry, "win");
                if (play < 200) continue;
                CounterInfo c = new CounterInfo();
                c.ChampionId = Json.GetInt(entry, "champion_id");
                c.Name = ChampionName(c.ChampionId);
                c.Advantage = (int)Math.Round(100.0 * win / play);
                build.Counters.Add(c);
            }
            if (build.SelectedPerkIds.Count < 6 || build.Blocks.Count == 0) return null;
            return build;
        }
        void QueueAutoBuild(int championId, string position)
        {
            string key = AutoKey(championId, position);
            lock (autoBuilds)
            {
                if (autoBuilds.ContainsKey(key) || autoLoading.Contains(key)) return;
                autoLoading.Add(key);
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                Build fetched = null;
                try { fetched = FetchOpggBuild(championId, position); }
                catch (Exception ex) { Log("Build automatica OP.GG: " + ex.Message); }
                lock (autoBuilds)
                {
                    autoLoading.Remove(key);
                    if (fetched != null)
                    {
                        autoBuilds[key] = fetched;
                        autoBuilds[AutoKey(championId, fetched.Position)] = fetched;
                    }
                }
                if (fetched != null)
                {
                    SaveAutoCache();
                    Log("Build automatica: " + fetched.ChampionName + " " + PositionLabel(fetched.Position) +
                        " via OP.GG (WR " + (fetched.WinRate * 100).ToString("0.0") + "%).");
                }
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            if (previewChampionId == championId &&
                                (previewBuild == null || !previewBuild.Enabled))
                                UpdatePreview(championId, ResolveBuild(championId, currentPosition));
                        }));
                    }
                    catch { }
                }
            });
        }
        string AutoCachePath() { return Path.Combine(AppDir(), "cache-builds.json"); }
        Dictionary<string, object> BuildToDict(Build b)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["championId"] = b.ChampionId;
            d["championName"] = b.ChampionName;
            d["position"] = b.Position;
            d["name"] = b.Name;
            d["enabled"] = b.Enabled;
            d["primaryStyleId"] = b.PrimaryStyleId;
            d["subStyleId"] = b.SubStyleId;
            d["selectedPerkIds"] = b.SelectedPerkIds.ToArray();
            d["spell1Id"] = b.Spell1Id;
            d["spell2Id"] = b.Spell2Id;
            d["skillOrder"] = b.SkillOrder;
            d["notes"] = b.Notes;
            d["source"] = b.Source;
            d["winRate"] = b.WinRate;
            d["pickRate"] = b.PickRate;
            d["patch"] = b.Patch;
            List<object> blocks = new List<object>();
            foreach (KeyValuePair<string, List<int>> block in b.Blocks)
            {
                Dictionary<string, object> bd = new Dictionary<string, object>();
                bd["type"] = block.Key;
                bd["items"] = block.Value.ToArray();
                blocks.Add(bd);
            }
            d["blocks"] = blocks.ToArray();
            List<object> counters = new List<object>();
            foreach (CounterInfo c in b.Counters)
            {
                Dictionary<string, object> cd = new Dictionary<string, object>();
                cd["championId"] = c.ChampionId;
                cd["name"] = c.Name;
                cd["advantage"] = c.Advantage;
                cd["note"] = c.Note;
                counters.Add(cd);
            }
            d["counters"] = counters.ToArray();
            return d;
        }
        Build DictToBuild(Dictionary<string, object> d)
        {
            Build b = new Build();
            b.ChampionId = Json.GetInt(d, "championId");
            b.ChampionName = Json.GetString(d, "championName");
            b.Position = Json.GetString(d, "position").ToLowerInvariant();
            if (b.Position.Length == 0) b.Position = "any";
            b.Name = Json.GetString(d, "name");
            b.Enabled = Json.GetBool(d, "enabled", true);
            b.PrimaryStyleId = Json.GetInt(d, "primaryStyleId");
            b.SubStyleId = Json.GetInt(d, "subStyleId");
            b.SelectedPerkIds = IdList(Json.Get(d, "selectedPerkIds"));
            b.Spell1Id = Json.GetInt(d, "spell1Id");
            b.Spell2Id = Json.GetInt(d, "spell2Id");
            b.SkillOrder = Json.GetString(d, "skillOrder");
            b.Notes = Json.GetString(d, "notes");
            b.Source = Json.GetString(d, "source");
            b.WinRate = Json.GetDouble(d, "winRate");
            b.PickRate = Json.GetDouble(d, "pickRate");
            b.Patch = Json.GetString(d, "patch");
            foreach (object rawBlock in Json.AsList(Json.Get(d, "blocks")))
            {
                Dictionary<string, object> block = Json.AsDict(rawBlock);
                if (block == null) continue;
                b.Blocks.Add(new KeyValuePair<string, List<int>>(
                    Json.GetString(block, "type"), IdList(Json.Get(block, "items"))));
            }
            foreach (object rawCounter in Json.AsList(Json.Get(d, "counters")))
            {
                Dictionary<string, object> c = Json.AsDict(rawCounter);
                if (c == null) continue;
                CounterInfo info = new CounterInfo();
                info.ChampionId = Json.GetInt(c, "championId");
                info.Name = Json.GetString(c, "name");
                info.Advantage = Json.GetInt(c, "advantage");
                info.Note = Json.GetString(c, "note");
                b.Counters.Add(info);
            }
            return b;
        }
        void SaveAutoCache()
        {
            try
            {
                List<object> list = new List<object>();
                HashSet<string> seen = new HashSet<string>();
                lock (autoBuilds)
                {
                    foreach (KeyValuePair<string, Build> pair in autoBuilds)
                    {
                        if (pair.Value == null) continue;
                        string id = pair.Value.ChampionId + ":" + pair.Value.Position;
                        if (seen.Contains(id)) continue;
                        seen.Add(id);
                        list.Add(BuildToDict(pair.Value));
                    }
                }
                Dictionary<string, object> root = new Dictionary<string, object>();
                root["builds"] = list.ToArray();
                File.WriteAllText(AutoCachePath(), Json.Stringify(root), Encoding.UTF8);
            }
            catch { }
        }
        void LoadAutoCache()
        {
            try
            {
                if (!File.Exists(AutoCachePath())) return;
                Dictionary<string, object> root = Json.AsDict(Json.Parse(
                    File.ReadAllText(AutoCachePath(), Encoding.UTF8)));
                foreach (object raw in Json.AsList(Json.Get(root, "builds")))
                {
                    Dictionary<string, object> d = Json.AsDict(raw);
                    if (d == null) continue;
                    Build b = DictToBuild(d);
                    if (b.ChampionId > 0) autoBuilds[AutoKey(b.ChampionId, b.Position)] = b;
                }
            }
            catch { }
        }
        void InvalidateAutoCacheForPatch(string patch)
        {
            if (patch.Length == 0) return;
            bool changed = false;
            lock (autoBuilds)
            {
                List<string> drop = new List<string>();
                foreach (KeyValuePair<string, Build> pair in autoBuilds)
                    if (pair.Value != null && pair.Value.Patch.Length > 0 &&
                        !patch.StartsWith(pair.Value.Patch.Split('.')[0] + "." +
                            (pair.Value.Patch.Split('.').Length > 1 ? pair.Value.Patch.Split('.')[1] : "")))
                        drop.Add(pair.Key);
                foreach (string key in drop) { autoBuilds.Remove(key); changed = true; }
            }
            if (changed) { SaveAutoCache(); Log("Patch mudou: cache de builds automaticas limpo."); }
        }

        // ---------- variantes por situacao ----------
        string SuggestVariant()
        {
            if (KnownCount(enemies) == 0) return "Padrao";
            if (CountIn(enemies, ApChampions) >= 3) return "Vs AP";
            if (CountIn(enemies, TankChampions) >= 2 || CountIn(enemies, HealChampions) >= 2)
                return "Vs tanque/cura";
            return "Padrao";
        }
        Build ApplyVariant(Build baseBuild)
        {
            if (baseBuild == null) return null;
            Build b = baseBuild.Clone();
            bool iAmAp = ApChampions.Contains(b.ChampionId);
            if (selectedVariant == "Vs AP")
            {
                b.Blocks.Add(new KeyValuePair<string, List<int>>("Variante Vs AP",
                    new List<int>(new int[] { 3156, 3102, 3065, 4401 })));
                if (CountIn(enemies, HeavyCcChampions) >= 3 && b.Spell2Id != 11 && b.Spell1Id != 11)
                {
                    if (b.Spell1Id == 4) b.Spell2Id = 1; else b.Spell1Id = 1; // Cleanse
                }
            }
            else if (selectedVariant == "Vs tanque/cura")
            {
                List<int> items = new List<int>();
                if (iAmAp) { items.Add(3165); items.Add(3135); items.Add(4645); }
                else { items.Add(3033); items.Add(3036); items.Add(6694); }
                b.Blocks.Add(new KeyValuePair<string, List<int>>("Variante Vs tanque/cura", items));
            }
            if (selectedVariant != "Padrao")
                b.Name = b.Name + " [" + selectedVariant + "]";
            return b;
        }

        // ---------- notas por matchup ----------
        string NotesPath() { return Path.Combine(AppDir(), "notas.json"); }
        void LoadNotes()
        {
            try
            {
                if (!File.Exists(NotesPath())) return;
                Dictionary<string, object> root = Json.AsDict(Json.Parse(
                    File.ReadAllText(NotesPath(), Encoding.UTF8)));
                if (root == null) return;
                foreach (KeyValuePair<string, object> pair in root)
                    matchupNotes[pair.Key] = pair.Value == null ? "" : pair.Value.ToString();
            }
            catch { }
        }
        void SaveNotes()
        {
            try
            {
                Dictionary<string, object> root = new Dictionary<string, object>();
                foreach (KeyValuePair<string, string> pair in matchupNotes) root[pair.Key] = pair.Value;
                File.WriteAllText(NotesPath(), Json.Stringify(root), Encoding.UTF8);
            }
            catch { }
        }
        int LaneOpponentId()
        {
            foreach (EnemyInfo e in enemies)
                if (e.ChampionId > 0 && currentPosition.Length > 0 && e.Position == currentPosition)
                    return e.ChampionId;
            return 0;
        }
        string NoteKey()
        {
            int opponent = LaneOpponentId();
            return previewChampionId + ">" + (opponent > 0 ? opponent.ToString() : "geral");
        }

        // ---------- LP / elo via client local ----------
        int TierValue(string tier, string division, int lp)
        {
            string[] tiers = new string[] { "IRON", "BRONZE", "SILVER", "GOLD", "PLATINUM",
                "EMERALD", "DIAMOND", "MASTER", "GRANDMASTER", "CHALLENGER" };
            int tierIndex = Array.IndexOf(tiers, tier.ToUpperInvariant());
            if (tierIndex < 0) return -1;
            int div = division == "I" ? 3 : division == "II" ? 2 : division == "III" ? 1 : 0;
            if (tierIndex >= 7) div = 0;
            return tierIndex * 400 + div * 100 + lp;
        }
        bool FindRankedEntry(object data, ref string text, ref int total)
        {
            Dictionary<string, object> dict = Json.AsDict(data);
            if (dict != null)
            {
                string queue = Json.GetString(dict, "queueType");
                if (queue.Length == 0) queue = Json.GetString(dict, "queue");
                string tier = Json.GetString(dict, "tier");
                if (queue.ToUpperInvariant().Contains("SOLO") && tier.Length > 0)
                {
                    string division = Json.GetString(dict, "division");
                    if (division.Length == 0) division = Json.GetString(dict, "rank");
                    int lp = Json.GetInt(dict, "leaguePoints");
                    text = tier + " " + division + " - " + lp + " LP (" +
                        Json.GetInt(dict, "wins") + "V/" + Json.GetInt(dict, "losses") + "D)";
                    total = TierValue(tier, division, lp);
                    return true;
                }
                foreach (KeyValuePair<string, object> pair in dict)
                    if (FindRankedEntry(pair.Value, ref text, ref total)) return true;
                return false;
            }
            foreach (object item in Json.AsList(data))
                if (FindRankedEntry(item, ref text, ref total)) return true;
            return false;
        }
        void FetchRankedStats()
        {
            if ((DateTime.Now - lastLpFetch).TotalSeconds < 60) return;
            lastLpFetch = DateTime.Now;
            try
            {
                object data = lcu.GetJson("/lol-ranked/v1/current-ranked-stats");
                string text = "";
                int total = -1;
                if (FindRankedEntry(data, ref text, ref total))
                {
                    lpText = text;
                    lpTotal = total;
                }
            }
            catch { }
        }

        // ---------- historico ----------
        List<Dictionary<string, object>> LoadHistoryGames()
        {
            List<Dictionary<string, object>> games = new List<Dictionary<string, object>>();
            try
            {
                if (!File.Exists(HistoryPath())) return games;
                Dictionary<string, object> root = Json.AsDict(Json.Parse(
                    File.ReadAllText(HistoryPath(), Encoding.UTF8)));
                foreach (object raw in Json.AsList(Json.Get(root, "games")))
                {
                    Dictionary<string, object> g = Json.AsDict(raw);
                    if (g != null) games.Add(g);
                }
            }
            catch { }
            return games;
        }
        void OpenHistory()
        {
            List<Dictionary<string, object>> games = LoadHistoryGames();
            Form dialog = new Form();
            dialog.Text = "Feeh Builds - Historico";
            dialog.Icon = LoadAppIcon();
            dialog.Size = new Size(880, 680);
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.BackColor = Theme.Bg;
            dialog.ForeColor = Theme.Text;
            dialog.Font = Theme.Body(10f);
            MakeLabel(dialog, "HISTORICO //", 24, 16, 400, 30, Theme.Title(16f), Theme.Text);
            MakeLabel(dialog, lpText.Length > 0 ? "Solo/Duo: " + lpText
                : "Solo/Duo: abra o client pra ver seu elo/LP.",
                24, 50, 700, 22, Theme.Body(10f), Theme.Orange);
            if (games.Count == 0)
            {
                MakeLabel(dialog, "Nenhuma partida registrada ainda.\n\n" +
                    "Jogue com o Feeh Builds aberto: ao fim de cada partida ele salva\n" +
                    "campeao, KDA, CS/min, duracao e seu LP aqui pra acompanhar a evolucao.",
                    24, 100, 700, 90, Theme.Body(11f), Theme.Muted);
            }
            else
            {
                Dictionary<string, double[]> perChampion = new Dictionary<string, double[]>();
                int wins = 0, decided = 0;
                foreach (Dictionary<string, object> g in games)
                {
                    string champ = Json.GetString(g, "champion");
                    double[] agg;
                    if (!perChampion.TryGetValue(champ, out agg)) { agg = new double[4]; perChampion[champ] = agg; }
                    agg[0]++; agg[1] += Json.GetDouble(g, "csPerMin"); agg[2] += Json.GetDouble(g, "kda");
                    string result = Json.GetString(g, "result");
                    if (result == "win") { wins++; decided++; agg[3]++; }
                    else if (result == "loss") decided++;
                }
                string bestChamp = "";
                double bestKda = -1;
                foreach (KeyValuePair<string, double[]> pair in perChampion)
                {
                    double avgKda = pair.Value[2] / pair.Value[0];
                    if (pair.Value[0] >= 2 && avgKda > bestKda) { bestKda = avgKda; bestChamp = pair.Key; }
                }
                string summary = games.Count + " partida(s) registrada(s)" +
                    (decided > 0 ? "  |  winrate " + (100.0 * wins / decided).ToString("0") + "% (" +
                        wins + "V/" + (decided - wins) + "D)" : "  |  resultado nao registrado") +
                    (bestChamp.Length > 0 ? "  |  melhor campeao: " + bestChamp +
                        " (KDA medio " + bestKda.ToString("0.00") + ")" : "");
                MakeLabel(dialog, summary, 24, 80, 832, 24, Theme.Body(10f), Theme.Text);
                // Grafico simples: CS/min das ultimas 12 partidas.
                Panel chart = new Panel();
                chart.Location = new Point(24, 112); chart.Size = new Size(832, 120);
                chart.BackColor = Theme.Panel;
                dialog.Controls.Add(chart);
                List<Dictionary<string, object>> chartGames = games;
                chart.Paint += delegate(object s, PaintEventArgs e)
                {
                    Graphics g = e.Graphics;
                    int start = Math.Max(0, chartGames.Count - 12);
                    int count = chartGames.Count - start;
                    if (count == 0) return;
                    double max = 1;
                    for (int i = start; i < chartGames.Count; i++)
                        max = Math.Max(max, Json.GetDouble(chartGames[i], "csPerMin"));
                    int barW = Math.Max(18, (chart.Width - 40) / count - 10);
                    TextRenderer.DrawText(g, "CS/min ultimas partidas", Theme.Body(8.5f),
                        new Point(12, 6), Theme.Muted);
                    for (int i = 0; i < count; i++)
                    {
                        double value = Json.GetDouble(chartGames[start + i], "csPerMin");
                        int h = (int)(70 * value / max);
                        int x = 20 + i * (barW + 10);
                        using (SolidBrush brush = new SolidBrush(Theme.Orange))
                            g.FillRectangle(brush, x, chart.Height - 28 - h, barW, h);
                        TextRenderer.DrawText(g, value.ToString("0.0"), Theme.Body(7.5f),
                            new Point(x, chart.Height - 24), Theme.Text);
                    }
                };
                Panel list = new Panel();
                list.Location = new Point(24, 246); list.Size = new Size(832, 340);
                list.AutoScroll = true; list.BackColor = Theme.Panel;
                dialog.Controls.Add(list);
                int y = 8;
                for (int i = games.Count - 1; i >= 0; i--)
                {
                    Dictionary<string, object> g = games[i];
                    int gameLp = Json.GetInt(g, "lpTotal");
                    string lpDelta = "";
                    // Delta em relacao a partida anterior cronologica.
                    if (i > 0)
                    {
                        int beforeLp = Json.GetInt(games[i - 1], "lpTotal");
                        if (gameLp > 0 && beforeLp > 0)
                        {
                            int delta = gameLp - beforeLp;
                            lpDelta = "  LP " + (delta >= 0 ? "+" : "") + delta;
                        }
                    }
                    string result = Json.GetString(g, "result");
                    string resultText = result == "win" ? "VITORIA" : result == "loss" ? "DERROTA" : "-";
                    Panel row = new Panel();
                    row.Location = new Point(8, y); row.Size = new Size(796, 40);
                    row.BackColor = Theme.Panel2;
                    list.Controls.Add(row);
                    MakeLabel(row, Json.GetString(g, "date") + "  " + Json.GetString(g, "champion"),
                        10, 4, 300, 20, Theme.Title(10f), Theme.Text);
                    MakeLabel(row, resultText, 320, 4, 90, 20, Theme.Title(10f),
                        result == "win" ? Theme.Green : result == "loss" ? Theme.Red : Theme.Muted);
                    MakeLabel(row, "KDA " + Json.GetInt(g, "kills") + "/" + Json.GetInt(g, "deaths") + "/" +
                        Json.GetInt(g, "assists") + " (" + Json.GetDouble(g, "kda").ToString("0.00") + ")" +
                        "  CS/min " + Json.GetDouble(g, "csPerMin").ToString("0.0") +
                        "  " + FormatTime(Json.GetInt(g, "durationSeconds")) + lpDelta,
                        10, 22, 700, 18, Theme.Body(8.5f), Theme.Muted);
                    y += 48;
                }
                // Medias por campeao no rodape da lista.
                StringBuilder averages = new StringBuilder();
                foreach (KeyValuePair<string, double[]> pair in perChampion)
                    averages.Append(pair.Key + ": " + pair.Value[0] + " jogo(s), CS " +
                        (pair.Value[1] / pair.Value[0]).ToString("0.0") + "/min, KDA " +
                        (pair.Value[2] / pair.Value[0]).ToString("0.00") + "   ");
                MakeLabel(dialog, averages.ToString(), 24, 596, 832, 36, Theme.Body(8.5f), Theme.Muted);
            }
            HudButton close = MakeButton(dialog, "FECHAR", 736, 596, 120, 38, true);
            if (games.Count > 0) close.Location = new Point(736, 596);
            close.Click += delegate { dialog.Close(); };
            dialog.ShowDialog(this);
            dialog.Dispose();
        }

        // ---------- atualizador embutido ----------
        int CompareVersions(string a, string b)
        {
            string[] pa = a.Split('.'), pb = b.Split('.');
            for (int i = 0; i < Math.Max(pa.Length, pb.Length); i++)
            {
                int va = 0, vb = 0;
                if (i < pa.Length) int.TryParse(pa[i], out va);
                if (i < pb.Length) int.TryParse(pb[i], out vb);
                if (va != vb) return va.CompareTo(vb);
            }
            return 0;
        }
        void CheckForUpdates(bool manual)
        {
            string updateUrl = ConfigGet("updateUrl", "https://raw.githubusercontent.com/felipeeaugusto98-hash/feeh-builds/main").TrimEnd('/');
            if (updateUrl.Length == 0)
            {
                if (manual) Log("Atualizacao automatica nao configurada: defina updateUrl nas Configuracoes.");
                return;
            }
            if (!updateUrl.StartsWith("https://"))
            {
                Log("Atualizador: updateUrl precisa ser HTTPS. Ignorando.");
                return;
            }
            if (!manual && updateChecked) return;
            updateChecked = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string json = HttpGetText(updateUrl + "/version.json", 5000);
                    Dictionary<string, object> info = Json.AsDict(Json.Parse(json));
                    string version = Json.GetString(info, "version");
                    string zip = Json.GetString(info, "zip");
                    string notes = Json.GetString(info, "notes");
                    List<object> fileList = Json.AsList(Json.Get(info, "files"));
                    if (version.Length == 0 || (zip.Length == 0 && fileList.Count == 0))
                    {
                        Log("Atualizador: version.json invalido.");
                        return;
                    }
                    if (CompareVersions(version, AppVersion) <= 0)
                    {
                        if (manual) Log("Feeh Builds ja esta na versao mais nova (" + AppVersion + ").");
                        return;
                    }
                    Log("Atualizacao disponivel: v" + version + (notes.Length > 0 ? " - " + notes : ""));
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            bool apply = autoUpdate;
                            if (!apply)
                            {
                                DialogResult answer = MessageBox.Show(
                                    "Nova versao do Feeh Builds: v" + version + "\n" + notes +
                                    "\n\nBaixar e atualizar agora? Seus arquivos (config, builds, " +
                                    "historico, notas) sao preservados.",
                                    "Feeh Builds - atualizacao", MessageBoxButtons.YesNo,
                                    MessageBoxIcon.Question);
                                apply = answer == DialogResult.Yes;
                            }
                            if (apply) DownloadAndApplyUpdate(updateUrl, zip, version, fileList);
                            else Log("Atualizacao adiada. Verifique de novo nas Configuracoes.");
                        }));
                    }
                }
                catch (Exception ex) { Log("Atualizador: " + ex.Message); }
            });
        }
        void DownloadAndApplyUpdate(string updateUrl, string zip, string version, List<object> fileList)
        {
            Log("Baixando atualizacao v" + version + "...");
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string tempDir = Path.Combine(Path.GetTempPath(), "FeehBuilds-update-" + version);
                    string zipPath = Path.Combine(Path.GetTempPath(), "FeehBuilds-" + version + ".zip");
                    if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
                    Directory.CreateDirectory(tempDir);
                    if (fileList != null && fileList.Count > 0)
                    {
                        // Protocolo por arquivos (GitHub raw): baixa cada
                        // arquivo do programa e monta a pasta temporaria.
                        foreach (object rawPath in fileList)
                        {
                            string rel = rawPath as string;
                            if (rel == null || rel.Length == 0 || rel.Contains("..")) continue;
                            byte[] data = HttpLocal.RequestBytes("GET",
                                updateUrl + "/" + rel.Replace("\\", "/"), null, null, null, 60000);
                            string dest = Path.Combine(tempDir, rel.Replace('/', Path.DirectorySeparatorChar));
                            Directory.CreateDirectory(Path.GetDirectoryName(dest));
                            File.WriteAllBytes(dest, data);
                        }
                    }
                    else
                    {
                        byte[] bytes = HttpLocal.RequestBytes("GET", updateUrl + "/" + zip, null, null, null, 60000);
                        File.WriteAllBytes(zipPath, bytes);
                        ProcessStartInfo psi = new ProcessStartInfo();
                        psi.FileName = "powershell.exe";
                        psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Expand-Archive -Force '" +
                            zipPath.Replace("'", "''") + "' '" + tempDir.Replace("'", "''") + "'\"";
                        psi.CreateNoWindow = true;
                        psi.UseShellExecute = false;
                        using (Process proc = Process.Start(psi)) { proc.WaitForExit(60000); }
                    }
                    string sourceDir = tempDir;
                    if (!File.Exists(Path.Combine(sourceDir, "Program.cs")))
                    {
                        foreach (string sub in Directory.GetDirectories(tempDir))
                            if (File.Exists(Path.Combine(sub, "Program.cs"))) { sourceDir = sub; break; }
                    }
                    if (!File.Exists(Path.Combine(sourceDir, "Program.cs")))
                        throw new Exception("atualizacao sem Program.cs; cancelada.");
                    // Substitui SO arquivos do programa. Preserva config.txt,
                    // builds.json, historico.json, notas.json e caches.
                    string[] programFiles = new string[] { "Program.cs", "COMPILAR-E-ABRIR.bat",
                        "CRIAR-ATALHO.bat", "README.md", "FeehBuilds.ico", "FeehBuilds.png" };
                    foreach (string file in programFiles)
                    {
                        string from = Path.Combine(sourceDir, file);
                        if (File.Exists(from)) File.Copy(from, Path.Combine(AppDir(), file), true);
                    }
                    string testsFrom = Path.Combine(sourceDir, "tests");
                    if (Directory.Exists(testsFrom))
                    {
                        string testsTo = Path.Combine(AppDir(), "tests");
                        Directory.CreateDirectory(testsTo);
                        foreach (string file in Directory.GetFiles(testsFrom))
                            File.Copy(file, Path.Combine(testsTo, Path.GetFileName(file)), true);
                    }
                    Log("Atualizacao v" + version + " aplicada (seus arquivos preservados). Reiniciando...");
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            try
                            {
                                ProcessStartInfo restart = new ProcessStartInfo();
                                restart.FileName = Path.Combine(AppDir(), "COMPILAR-E-ABRIR.bat");
                                restart.WorkingDirectory = AppDir();
                                restart.UseShellExecute = true;
                                Process.Start(restart);
                            }
                            catch (Exception ex) { Log("Reiniciar: " + ex.Message); }
                            Close();
                        }));
                    }
                }
                catch (Exception ex)
                {
                    Log("Atualizacao falhou (" + ex.Message + "). Versao atual mantida.");
                }
            });
        }
        void PlayAlert()
        {
            if (!soundAlerts) return;
            try { System.Media.SystemSounds.Exclamation.Play(); } catch { }
        }

        void LoadBuilds()
        {
            builds.Clear();
            try
            {
                string path = BuildsPath();
                if (!File.Exists(path)) { Log("builds.json nao encontrado em " + path); return; }
                Dictionary<string, object> root = Json.AsDict(Json.Parse(File.ReadAllText(path, Encoding.UTF8)));
                foreach (object raw in Json.AsList(Json.Get(root, "builds")))
                {
                    Dictionary<string, object> d = Json.AsDict(raw);
                    if (d == null) continue;
                    builds.Add(DictToBuild(d));
                }
            }
            catch (Exception ex) { Log("Erro lendo builds.json: " + ex.Message); }
        }
        void Log(string message)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new MethodInvoker(delegate { Log(message); })); } catch { }
                return;
            }
            if (message == lastLogMessage && (DateTime.Now - lastLogTime).TotalSeconds < 15) return;
            lastLogMessage = message; lastLogTime = DateTime.Now;
            logBox.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + message + Environment.NewLine);
        }
        string ChampionName(int id)
        {
            string name;
            if (championNames.TryGetValue(id, out name)) return name;
            foreach (Build b in builds) if (b.ChampionId == id && b.ChampionName.Length > 0) return b.ChampionName;
            return "Campeao " + id;
        }
        string ItemName(int id)
        {
            string name;
            return itemNames.TryGetValue(id, out name) ? name : ("Item " + id);
        }
        string PositionLabel(string position)
        {
            if (position == "top") return "TOP";
            if (position == "jungle") return "JUNGLE";
            if (position == "middle") return "MID";
            if (position == "bottom") return "ADC";
            if (position == "utility") return "SUPORTE";
            return position.ToUpperInvariant();
        }

        // ---------- dados estaticos: cache em disco + carga em background ----------
        class StaticDataSet
        {
            public Dictionary<int, string> ChampionNames = new Dictionary<int, string>();
            public Dictionary<int, string> ChampionPortraits = new Dictionary<int, string>();
            public Dictionary<int, string> ItemNames = new Dictionary<int, string>();
            public Dictionary<int, int> ItemPrices = new Dictionary<int, int>();
            public Dictionary<int, string> ItemIcons = new Dictionary<int, string>();
            public Dictionary<int, string> PerkNames = new Dictionary<int, string>();
            public Dictionary<int, string> PerkIcons = new Dictionary<int, string>();
            public Dictionary<int, string> StyleNames = new Dictionary<int, string>();
            public Dictionary<int, string> SpellNames = new Dictionary<int, string>();
            public Dictionary<int, string> SpellIcons = new Dictionary<int, string>();
            public Dictionary<int, string> SplashPaths = new Dictionary<int, string>();
        }
        string StaticCachePath() { return Path.Combine(AppDir(), "cache-estatico.json"); }
        void ApplyStaticData(StaticDataSet set)
        {
            championNames = set.ChampionNames;
            championPortraits = set.ChampionPortraits;
            itemNames = set.ItemNames;
            itemPrices = set.ItemPrices;
            itemIcons = set.ItemIcons;
            perkNames = set.PerkNames;
            perkIcons = set.PerkIcons;
            styleNames = set.StyleNames;
            spellNames = set.SpellNames;
            spellIcons = set.SpellIcons;
            lock (splashPaths)
            {
                foreach (KeyValuePair<int, string> pair in set.SplashPaths)
                    if (!splashPaths.ContainsKey(pair.Key)) splashPaths[pair.Key] = pair.Value;
            }
        }
        Dictionary<string, object> ToJsonStringDict(Dictionary<int, string> source)
        {
            Dictionary<string, object> result = new Dictionary<string, object>();
            foreach (KeyValuePair<int, string> pair in source) result[pair.Key.ToString()] = pair.Value;
            return result;
        }
        Dictionary<string, object> ToJsonIntDict(Dictionary<int, int> source)
        {
            Dictionary<string, object> result = new Dictionary<string, object>();
            foreach (KeyValuePair<int, int> pair in source) result[pair.Key.ToString()] = pair.Value;
            return result;
        }
        void FromJsonStringDict(Dictionary<string, object> root, string key, Dictionary<int, string> target)
        {
            Dictionary<string, object> dict = Json.AsDict(Json.Get(root, key));
            if (dict == null) return;
            foreach (KeyValuePair<string, object> pair in dict)
            {
                int id;
                if (int.TryParse(pair.Key, out id) && pair.Value != null)
                    target[id] = pair.Value.ToString();
            }
        }
        void SaveStaticCache(StaticDataSet set)
        {
            try
            {
                Dictionary<string, object> root = new Dictionary<string, object>();
                root["version"] = 1;
                root["championNames"] = ToJsonStringDict(set.ChampionNames);
                root["championPortraits"] = ToJsonStringDict(set.ChampionPortraits);
                root["itemNames"] = ToJsonStringDict(set.ItemNames);
                root["itemPrices"] = ToJsonIntDict(set.ItemPrices);
                root["itemIcons"] = ToJsonStringDict(set.ItemIcons);
                root["perkNames"] = ToJsonStringDict(set.PerkNames);
                root["perkIcons"] = ToJsonStringDict(set.PerkIcons);
                root["styleNames"] = ToJsonStringDict(set.StyleNames);
                root["spellNames"] = ToJsonStringDict(set.SpellNames);
                root["spellIcons"] = ToJsonStringDict(set.SpellIcons);
                lock (splashPaths)
                {
                    foreach (KeyValuePair<int, string> pair in splashPaths)
                        if (!set.SplashPaths.ContainsKey(pair.Key)) set.SplashPaths[pair.Key] = pair.Value;
                }
                root["splashPaths"] = ToJsonStringDict(set.SplashPaths);
                File.WriteAllText(StaticCachePath(), Json.Stringify(root), Encoding.UTF8);
            }
            catch { }
        }
        void LoadStaticCache()
        {
            try
            {
                string path = StaticCachePath();
                if (!File.Exists(path)) return;
                Dictionary<string, object> root = Json.AsDict(Json.Parse(File.ReadAllText(path, Encoding.UTF8)));
                if (root == null) return;
                StaticDataSet set = new StaticDataSet();
                FromJsonStringDict(root, "championNames", set.ChampionNames);
                FromJsonStringDict(root, "championPortraits", set.ChampionPortraits);
                FromJsonStringDict(root, "itemNames", set.ItemNames);
                Dictionary<string, object> prices = Json.AsDict(Json.Get(root, "itemPrices"));
                if (prices != null)
                    foreach (KeyValuePair<string, object> pair in prices)
                    {
                        int id;
                        if (int.TryParse(pair.Key, out id))
                        {
                            try { set.ItemPrices[id] = Convert.ToInt32(pair.Value); } catch { }
                        }
                    }
                FromJsonStringDict(root, "itemIcons", set.ItemIcons);
                FromJsonStringDict(root, "perkNames", set.PerkNames);
                FromJsonStringDict(root, "perkIcons", set.PerkIcons);
                FromJsonStringDict(root, "styleNames", set.StyleNames);
                FromJsonStringDict(root, "spellNames", set.SpellNames);
                FromJsonStringDict(root, "spellIcons", set.SpellIcons);
                FromJsonStringDict(root, "splashPaths", set.SplashPaths);
                if (set.ChampionNames.Count == 0) return;
                ApplyStaticData(set);
                staticDataFromCache = true;
            }
            catch { }
        }
        void LoadStaticDataAsync()
        {
            if (staticDataLoaded || staticDataLoading || !lcu.Connected) return;
            if (lastStaticAttempt != DateTime.MinValue &&
                (DateTime.Now - lastStaticAttempt).TotalSeconds < 30) return;
            staticDataLoading = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Stopwatch sw = Stopwatch.StartNew();
                StaticDataSet set = new StaticDataSet();
                string error = "";
                try
                {
                    foreach (object raw in Json.AsList(lcu.GetJson("/lol-game-data/assets/v1/champion-summary.json")))
                    {
                        Dictionary<string, object> d = Json.AsDict(raw);
                        if (d == null) continue;
                        int id = Json.GetInt(d, "id");
                        if (id <= 0) continue;
                        string name = Json.GetString(d, "name");
                        if (name.Length > 0) set.ChampionNames[id] = name;
                        string portrait = Json.GetString(d, "squarePortraitPath");
                        if (portrait.Length > 0) set.ChampionPortraits[id] = portrait;
                    }
                    foreach (object raw in Json.AsList(lcu.GetJson("/lol-game-data/assets/v1/items.json")))
                    {
                        Dictionary<string, object> d = Json.AsDict(raw);
                        if (d == null) continue;
                        int id = Json.GetInt(d, "id");
                        if (id <= 0) continue;
                        string name = Json.GetString(d, "name");
                        if (name.Length > 0) set.ItemNames[id] = name;
                        int price = Json.GetInt(d, "priceTotal");
                        if (price > 0) set.ItemPrices[id] = price;
                        string icon = Json.GetString(d, "iconPath");
                        if (icon.Length > 0) set.ItemIcons[id] = icon;
                    }
                    LoadIconList("/lol-game-data/assets/v1/perks.json", set.PerkNames, set.PerkIcons);
                    LoadIconList("/lol-game-data/assets/v1/summoner-spells.json", set.SpellNames, set.SpellIcons);
                    try
                    {
                        foreach (object raw in Json.AsList(lcu.GetJson("/lol-perks/v1/styles")))
                        {
                            Dictionary<string, object> d = Json.AsDict(raw);
                            if (d == null) continue;
                            int id = Json.GetInt(d, "id");
                            string name = Json.GetString(d, "name");
                            if (id > 0 && name.Length > 0) set.StyleNames[id] = name;
                        }
                    }
                    catch { }
                    if (set.ChampionNames.Count == 0) throw new Exception("client nao retornou campeoes");
                    SaveStaticCache(set);
                }
                catch (Exception ex) { error = ex.Message; }
                long elapsed = sw.ElapsedMilliseconds;
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        staticDataLoading = false;
                        if (error.Length == 0)
                        {
                            ApplyStaticData(set);
                            staticDataLoaded = true;
                            Log("Dados do client em " + elapsed + " ms (abertura total " +
                                startupWatch.ElapsedMilliseconds + " ms): " + championNames.Count +
                                " campeoes, " + itemNames.Count + " itens, " + perkNames.Count + " runas.");
                            RefreshFavorites();
                            UpdatePreview(previewChampionId, previewBuild);
                        }
                        else
                        {
                            lastStaticAttempt = DateTime.Now;
                            Log("Dados estaticos nao carregaram agora (" +
                                (staticDataFromCache ? "sigo com o cache" : "uso IDs") +
                                "); tento de novo em 30s: " + error);
                        }
                    }));
                }
                catch { staticDataLoading = false; }
            });
        }
        void LoadIconList(string path, Dictionary<int, string> names, Dictionary<int, string> icons)
        {
            try
            {
                foreach (object raw in Json.AsList(lcu.GetJson(path)))
                {
                    Dictionary<string, object> d = Json.AsDict(raw);
                    if (d == null) continue;
                    int id = Json.GetInt(d, "id");
                    if (id <= 0) continue;
                    string name = Json.GetString(d, "name");
                    if (name.Length > 0) names[id] = name;
                    string icon = Json.GetString(d, "iconPath");
                    if (icon.Length > 0) icons[id] = icon;
                }
            }
            catch { }
        }

        // ---------- imagens dos assets locais (cache em disco + memoria) ----------
        string ImageCacheDir() { return Path.Combine(AppDir(), "cache-imagens"); }
        string ImageCachePath(string path)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(path));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return Path.Combine(ImageCacheDir(), sb.ToString() + ".img");
            }
        }
        Image ImageFromBytes(byte[] bytes)
        {
            using (MemoryStream ms = new MemoryStream(bytes))
            using (Image temp = Image.FromStream(ms))
                return new Bitmap(temp);
        }
        void GetImageAsync(string path, Action<Image> callback)
        {
            if (string.IsNullOrEmpty(path)) { callback(null); return; }
            lock (imageCache)
            {
                Image cached;
                if (imageCache.TryGetValue(path, out cached)) { callback(cached); return; }
                List<Action<Image>> waiters;
                if (imageWaiters.TryGetValue(path, out waiters)) { waiters.Add(callback); return; }
                imageWaiters[path] = new List<Action<Image>> { callback };
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                Image image = null;
                string cacheFile = "";
                try
                {
                    cacheFile = ImageCachePath(path);
                    if (File.Exists(cacheFile))
                    {
                        try { image = ImageFromBytes(File.ReadAllBytes(cacheFile)); }
                        catch { image = null; }
                    }
                    if (image == null && lcu.Connected)
                    {
                        byte[] bytes = lcu.GetBytes(path);
                        image = ImageFromBytes(bytes);
                        try
                        {
                            Directory.CreateDirectory(ImageCacheDir());
                            File.WriteAllBytes(cacheFile, bytes);
                        }
                        catch { }
                    }
                }
                catch { }
                List<Action<Image>> callbacks;
                lock (imageCache)
                {
                    if (image != null) imageCache[path] = image;
                    imageWaiters.TryGetValue(path, out callbacks);
                    imageWaiters.Remove(path);
                }
                if (callbacks == null) return;
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            foreach (Action<Image> cb in callbacks) cb(image);
                        }));
                    }
                    catch { }
                }
            });
        }
        void LoadSplash(int championId)
        {
            if (championId <= 0 || splashForChampion == championId) return;
            splashForChampion = championId;
            string knownPath;
            lock (splashPaths) splashPaths.TryGetValue(championId, out knownPath);
            if (!string.IsNullOrEmpty(knownPath))
            {
                GetImageAsync(knownPath, delegate(Image image)
                {
                    if (previewChampionId == championId)
                    {
                        heroSplash = image;
                        heroPanel.Invalidate();
                    }
                });
                return;
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                string splashPath = "";
                try
                {
                    Dictionary<string, object> champ = Json.AsDict(
                        lcu.GetJson("/lol-game-data/assets/v1/champions/" + championId + ".json"));
                    foreach (object raw in Json.AsList(Json.Get(champ, "skins")))
                    {
                        Dictionary<string, object> skin = Json.AsDict(raw);
                        if (skin == null) continue;
                        splashPath = Json.GetString(skin, "splashPath");
                        if (splashPath.Length > 0) break;
                    }
                }
                catch { }
                if (splashPath.Length == 0) return;
                lock (splashPaths) splashPaths[championId] = splashPath;
                GetImageAsync(splashPath, delegate(Image image)
                {
                    if (previewChampionId == championId)
                    {
                        heroSplash = image;
                        heroPanel.Invalidate();
                    }
                });
            });
        }

        // ---------- preview / cards ----------
        Panel MakeIconTile(string iconPath, string label, int size)
        {
            Panel tile = new Panel();
            tile.Size = new Size(size + 16, size + 34);
            tile.BackColor = Color.Transparent;
            tile.Margin = new Padding(3);
            PictureBox pic = new PictureBox();
            pic.Location = new Point(8, 0); pic.Size = new Size(size, size);
            pic.SizeMode = PictureBoxSizeMode.Zoom;
            pic.BackColor = Theme.Panel2;
            tile.Controls.Add(pic);
            Label l = new Label();
            l.Text = label; l.Location = new Point(0, size + 2); l.Size = new Size(size + 16, 30);
            l.Font = Theme.Body(7.5f); l.ForeColor = Theme.Muted;
            l.TextAlign = ContentAlignment.TopCenter; l.BackColor = Color.Transparent;
            tile.Controls.Add(l);
            GetImageAsync(iconPath, delegate(Image image) { if (image != null && !pic.IsDisposed) pic.Image = image; });
            return tile;
        }

        void RefreshFavorites()
        {
            favoritesPanel.Controls.Clear();
            int y = 0;
            foreach (Build b in builds)
            {
                if (y > 150) break; // 5 favoritos visiveis
                Panel row = new Panel();
                row.Location = new Point(0, y); row.Size = new Size(176, 36);
                row.BackColor = Color.Transparent; row.Cursor = Cursors.Hand;
                PictureBox pic = new PictureBox();
                pic.Location = new Point(4, 2); pic.Size = new Size(32, 32);
                pic.SizeMode = PictureBoxSizeMode.Zoom; pic.BackColor = Theme.Panel2;
                row.Controls.Add(pic);
                string portrait;
                if (championPortraits.TryGetValue(b.ChampionId, out portrait))
                {
                    PictureBox target = pic;
                    GetImageAsync(portrait, delegate(Image image) { if (image != null && !target.IsDisposed) target.Image = image; });
                }
                Label l = MakeLabel(row, ChampionName(b.ChampionId) + "\n" + PositionLabel(b.Position),
                    48, 2, 124, 38, Theme.Body(8.5f), Theme.Text);
                Build captured = b;
                EventHandler click = delegate { UpdatePreview(captured.ChampionId, captured); };
                row.Click += click; pic.Click += click; l.Click += click;
                favoritesPanel.Controls.Add(row);
                y += 38;
            }
        }

        void SearchChampion(string query)
        {
            if (string.IsNullOrEmpty(query)) return;
            string q = query.Trim().ToLowerInvariant();
            foreach (KeyValuePair<int, string> pair in championNames)
            {
                if (pair.Value.ToLowerInvariant().Contains(q))
                {
                    UpdatePreview(pair.Key, ResolveBuild(pair.Key, currentPosition));
                    Log("Preview: " + pair.Value);
                    return;
                }
            }
            foreach (Build b in builds)
            {
                if (b.ChampionName.ToLowerInvariant().Contains(q))
                {
                    UpdatePreview(b.ChampionId, b);
                    return;
                }
            }
            Log("Campeao nao encontrado: " + query);
        }

        Build FindBuild(int championId, string position)
        {
            Build fallback = null;
            foreach (Build b in builds)
            {
                if (b.ChampionId != championId) continue;
                if (b.Position == position) return b;
                if (b.Position == "any") fallback = b;
                else if (fallback == null) fallback = b;
            }
            return fallback;
        }

        void UpdatePreview(int championId, Build build)
        {
            previewChampionId = championId;
            previewBuild = build;
            if (championId <= 0)
            {
                heroTitle = "AGUARDANDO SELECAO";
                heroSubtitle = "Entre numa selecao de campeoes ou clique num favorito";
                heroBadge = "";
                heroSplash = null; splashForChampion = 0;
            }
            else
            {
                string position = build != null ? build.Position : currentPosition;
                heroTitle = ChampionName(championId).ToUpperInvariant() + " // " + PositionLabel(position);
                if (build != null && build.Source == "OP.GG")
                {
                    heroSubtitle = "Build automatica OP.GG | WR " + (build.WinRate * 100).ToString("0.0") +
                        "% | pick " + (build.PickRate * 100).ToString("0.0") + "%";
                    heroBadge = "OP.GG // BUILD COMPLETA";
                }
                else if (build != null && build.Enabled)
                {
                    heroSubtitle = build.Name;
                    heroBadge = "BUILD ATIVA";
                }
                else
                {
                    heroSubtitle = "Buscando build automatica (OP.GG)...";
                    heroBadge = "BUSCANDO BUILD";
                    QueueAutoBuild(championId, currentPosition);
                }
                LoadSplash(championId);
            }
            heroPanel.Invalidate();
            UpdateCards(build);
            UpdateMatchup();
            UpdateAssistant();
        }

        string RiotPreviewKey(int championId, string position)
        {
            return championId + ":" + (string.IsNullOrEmpty(position) ? "any" : position);
        }
        string StyleLine(Build build)
        {
            string primary, secondary;
            styleNames.TryGetValue(build.PrimaryStyleId, out primary);
            styleNames.TryGetValue(build.SubStyleId, out secondary);
            return (primary != null ? primary : "Primaria") + " + " +
                (secondary != null ? secondary : "Secundaria");
        }
        void DisplayRuneTiles(Build build)
        {
            foreach (int perkId in build.SelectedPerkIds)
            {
                string icon, name;
                perkIcons.TryGetValue(perkId, out icon);
                if (!perkNames.TryGetValue(perkId, out name)) name = "Runa " + perkId;
                runesFlow.Controls.Add(MakeIconTile(icon, name, 44));
            }
        }
        void QueueRiotPreview(int championId, string position)
        {
            string key = RiotPreviewKey(championId, position);
            lock (riotPreviewCache)
            {
                if (riotPreviewCache.ContainsKey(key) || riotPreviewLoading.Contains(key)) return;
                riotPreviewLoading.Add(key);
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                Build fetched = null;
                try
                {
                    if (lcu.Connected || lcu.Discover(manualLockfile))
                        fetched = FetchRiotRecommendedRunes(championId, position);
                    else Log("Preview: client fechado, sem runa recomendada pra " + ChampionName(championId) + ".");
                }
                catch (Exception ex) { Log("Preview runa Riot: " + ex.Message); }
                lock (riotPreviewCache)
                {
                    riotPreviewLoading.Remove(key);
                    riotPreviewCache[key] = fetched;
                }
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            if (previewChampionId == championId && previewBuild == null) UpdateCards(null);
                        }));
                    }
                    catch { }
                }
            });
        }
        void UpdateCards(Build build)
        {
            runesFlow.Controls.Clear();
            itemsFlow.Controls.Clear();
            spellsFlow.Controls.Clear();
            if (build == null)
            {
                skillsLabel.Text = previewChampionId > 0 ? "Ordem nao cadastrada" : "Aguardando campeao...";
                if (previewChampionId <= 0)
                {
                    runesInfo.Text = "Aguardando campeao...";
                    itemsInfo.Text = "Busque um campeao ou clique num favorito.";
                    return;
                }
                // Runa recomendada da Riot no preview (background + cache por campeao/rota).
                string key = RiotPreviewKey(previewChampionId, currentPosition);
                Build riotBuild;
                if (riotPreviewCache.TryGetValue(key, out riotBuild))
                {
                    if (riotBuild != null)
                    {
                        DisplayRuneTiles(riotBuild);
                        runesInfo.Text = StyleLine(riotBuild) + "  |  runa recomendada da Riot";
                    }
                    else runesInfo.Text = "Riot nao retornou runa recomendada pra esse campeao (detalhe no log).";
                }
                else
                {
                    runesInfo.Text = "Buscando build automatica OP.GG; runa da Riot como reserva...";
                    QueueRiotPreview(previewChampionId, currentPosition);
                }
                // Itens: situacionais da comp inimiga ou orientacao curta, nunca vazio.
                List<KeyValuePair<string, List<int>>> situational = SituationalBlocks();
                if (situational.Count > 0)
                {
                    List<string> names = new List<string>();
                    foreach (KeyValuePair<string, List<int>> block in situational)
                    {
                        names.Add(block.Key.Replace("Situacional: ", ""));
                        foreach (int itemId in block.Value)
                        {
                            string icon;
                            itemIcons.TryGetValue(itemId, out icon);
                            itemsFlow.Controls.Add(MakeIconTile(icon, ItemName(itemId), 44));
                        }
                    }
                    itemsInfo.Text = "Sem build curada. Situacional vs comp inimiga: " +
                        string.Join(", ", names.ToArray()) + ".";
                }
                else
                {
                    itemsInfo.Text = "Buscando build completa no OP.GG... Se nao vier, " +
                        "IMPORTAR BUILD traz a runa recomendada da Riot.";
                }
                return;
            }
            foreach (int perkId in build.SelectedPerkIds)
            {
                string icon, name;
                perkIcons.TryGetValue(perkId, out icon);
                if (!perkNames.TryGetValue(perkId, out name)) name = "Runa " + perkId;
                runesFlow.Controls.Add(MakeIconTile(icon, name, 44));
            }
            runesInfo.Text = StyleLine(build) + (build.Enabled ? "" : "  |  EXEMPLO desativado") +
                (build.Source == "OP.GG" ? "  |  OP.GG WR " + (build.WinRate * 100).ToString("0.0") + "%" : "");

            foreach (int itemId in build.CoreItems())
            {
                string icon;
                itemIcons.TryGetValue(itemId, out icon);
                itemsFlow.Controls.Add(MakeIconTile(icon, ItemName(itemId), 44));
            }
            List<string> blockNames = new List<string>();
            foreach (KeyValuePair<string, List<int>> block in ApplyVariant(build).Blocks) blockNames.Add(block.Key);
            itemsInfo.Text = "Variante: " + selectedVariant + "  |  Blocos: " +
                string.Join("  |  ", blockNames.ToArray());

            skillsLabel.Text = build.SkillOrder.Length > 0 ? build.SkillOrder : "Ordem nao cadastrada";
            foreach (int spellId in new int[] { build.Spell1Id, build.Spell2Id })
            {
                if (spellId <= 0) continue;
                string icon, name;
                spellIcons.TryGetValue(spellId, out icon);
                if (!spellNames.TryGetValue(spellId, out name)) name = "Feitico " + spellId;
                spellsFlow.Controls.Add(MakeIconTile(icon, name, 40));
            }
        }

        void UpdateMatchup()
        {
            matchupPanel.Controls.Clear();
            if (enemies.Count == 0)
            {
                MakeLabel(matchupPanel, "Time inimigo aparece\ndurante a selecao.", 6, 8, 260, 48, Theme.Body(9f), Theme.Muted);
                if (previewBuild != null && previewBuild.Counters.Count > 0)
                {
                    List<CounterInfo> sorted = new List<CounterInfo>(previewBuild.Counters);
                    sorted.Sort(delegate(CounterInfo a, CounterInfo b) { return a.Advantage.CompareTo(b.Advantage); });
                    int y = 52;
                    foreach (CounterInfo c in sorted)
                    {
                        if (y > 86) break;
                        AddMatchupRow(y, c.ChampionId,
                            c.Name.Length > 0 ? c.Name : ChampionName(c.ChampionId), "", c.Advantage);
                        y += 34;
                    }
                }
                AddNoteControls();
                return;
            }
            int rowY = 0;
            foreach (EnemyInfo enemy in enemies)
            {
                if (enemy.ChampionId <= 0 || rowY > 86) continue;
                int advantage = -1;
                if (previewBuild != null)
                {
                    CounterInfo c = previewBuild.CounterFor(enemy.ChampionId);
                    if (c != null) advantage = c.Advantage;
                }
                AddMatchupRow(rowY, enemy.ChampionId, ChampionName(enemy.ChampionId), enemy.Position, advantage);
                rowY += 34;
            }
            if (rowY == 0)
                MakeLabel(matchupPanel, "Inimigos ainda escolhendo...", 6, 8, 260, 30, Theme.Body(9f), Theme.Muted);
            AddNoteControls();
        }
        void AddNoteControls()
        {
            if (previewChampionId <= 0) return;
            string key = NoteKey();
            string existing;
            matchupNotes.TryGetValue(key, out existing);
            int opponent = LaneOpponentId();
            MakeLabel(matchupPanel, opponent > 0
                ? "Sua nota vs " + ChampionName(opponent) + ":"
                : "Sua nota deste campeao:", 6, 112, 260, 18, Theme.Body(8f), Theme.Muted);
            noteBox = new TextBox();
            noteBox.Location = new Point(6, 130); noteBox.Size = new Size(196, 24);
            noteBox.Text = existing != null ? existing : "";
            noteBox.BackColor = Theme.Panel2; noteBox.ForeColor = Theme.Text;
            noteBox.BorderStyle = BorderStyle.FixedSingle; noteBox.Font = Theme.Body(8.5f);
            matchupPanel.Controls.Add(noteBox);
            HudButton save = MakeButton(matchupPanel, "Salvar", 208, 130, 62, 24, false);
            save.Font = Theme.Title(8f);
            TextBox captured = noteBox;
            save.Click += delegate
            {
                matchupNotes[key] = captured.Text.Trim();
                SaveNotes();
                Log("Nota salva (" + key + ").");
            };
        }

        void AddMatchupRow(int y, int championId, string name, string position, int advantage)
        {
            PictureBox pic = new PictureBox();
            pic.Location = new Point(4, y); pic.Size = new Size(30, 30);
            pic.SizeMode = PictureBoxSizeMode.Zoom; pic.BackColor = Theme.Panel2;
            matchupPanel.Controls.Add(pic);
            string portrait;
            if (championPortraits.TryGetValue(championId, out portrait))
                GetImageAsync(portrait, delegate(Image image) { if (image != null && !pic.IsDisposed) pic.Image = image; });
            MakeLabel(matchupPanel, name + (position.Length > 0 ? "  " + PositionLabel(position) : ""),
                42, y, 150, 20, Theme.Body(9f), Theme.Text);
            Panel barBg = new Panel();
            barBg.Location = new Point(42, y + 21); barBg.Size = new Size(170, 6);
            barBg.BackColor = Color.FromArgb(24, 44, 66);
            matchupPanel.Controls.Add(barBg);
            if (advantage >= 0)
            {
                Panel bar = new Panel();
                bar.Location = new Point(42, y + 21);
                bar.Size = new Size(Math.Max(4, 170 * advantage / 100), 6);
                bar.BackColor = advantage >= 50 ? Theme.Green : Theme.Red;
                matchupPanel.Controls.Add(bar);
                MakeLabel(matchupPanel, advantage + "%", 220, y + 8, 50, 20, Theme.Title(9f),
                    advantage >= 50 ? Theme.Green : Theme.Red);
            }
            else
            {
                MakeLabel(matchupPanel, "sem dados", 220, y + 8, 56, 20, Theme.Body(7.5f), Theme.Muted);
            }
        }


        // ---------- build adaptativa + assistente de selecao ----------
        static HashSet<int> MakeSet(params int[] ids)
        {
            HashSet<int> set = new HashSet<int>();
            foreach (int id in ids) set.Add(id);
            return set;
        }
        static readonly HashSet<int> ApChampions = MakeSet(
            1,3,4,7,8,9,10,13,17,25,26,27,30,34,37,38,43,45,50,55,57,60,61,63,68,69,74,76,
            85,90,99,101,103,105,112,115,117,127,131,134,136,142,143,147,161,163,164,166,
            200,221,233,234,235,245,246,267,350,412,427,432,497,517,518,523,526,555,711,
            777,800,875,888,893,895,897,902,904,910,950);
        static readonly HashSet<int> TankChampions = MakeSet(
            3,12,14,19,24,27,31,32,36,44,54,57,58,59,72,75,77,78,79,82,86,89,98,102,106,
            111,113,201,223,412,420,421,516,526,799,875,897,902,910);
        static readonly HashSet<int> HealChampions = MakeSet(
            12,16,19,23,24,27,36,37,39,43,44,50,57,58,64,76,77,82,105,117,154,200,233,
            234,266,267,350,420,421,497,555,875,888,901,950);
        static readonly HashSet<int> HeavyCcChampions = MakeSet(
            1,3,9,12,14,22,32,34,37,44,53,54,59,60,61,72,79,85,89,90,99,111,113,117,120,
            127,134,143,150,154,201,233,412,497,516,526,799,897);
        int CountIn(List<EnemyInfo> team, HashSet<int> set)
        {
            int count = 0;
            foreach (EnemyInfo e in team) if (e.ChampionId > 0 && set.Contains(e.ChampionId)) count++;
            return count;
        }
        int KnownCount(List<EnemyInfo> team)
        {
            int count = 0;
            foreach (EnemyInfo e in team) if (e.ChampionId > 0) count++;
            return count;
        }
        // Blocos situacionais sugeridos contra a comp inimiga atual.
        List<KeyValuePair<string, List<int>>> SituationalBlocks()
        {
            List<KeyValuePair<string, List<int>>> blocks = new List<KeyValuePair<string, List<int>>>();
            if (KnownCount(enemies) == 0) return blocks;
            bool iAmAp = ApChampions.Contains(previewChampionId);
            if (CountIn(enemies, HealChampions) >= 2)
                blocks.Add(new KeyValuePair<string, List<int>>("Situacional: anti-cura",
                    iAmAp ? new List<int>(new int[] { 3165, 3916 }) : new List<int>(new int[] { 3033, 3123, 3076 })));
            if (CountIn(enemies, TankChampions) >= 2)
                blocks.Add(new KeyValuePair<string, List<int>>("Situacional: penetracao (tanks)",
                    iAmAp ? new List<int>(new int[] { 3135, 4645 }) : new List<int>(new int[] { 3036, 6694 })));
            if (CountIn(enemies, ApChampions) >= 3)
                blocks.Add(new KeyValuePair<string, List<int>>("Situacional: resistencia magica",
                    new List<int>(new int[] { 3156, 3102, 3065, 4401 })));
            if (KnownCount(enemies) - CountIn(enemies, ApChampions) >= 3)
                blocks.Add(new KeyValuePair<string, List<int>>("Situacional: armadura",
                    new List<int>(new int[] { 3075, 3143, 6333 })));
            if (CountIn(enemies, HeavyCcChampions) >= 3)
                blocks.Add(new KeyValuePair<string, List<int>>("Situacional: anti-CC (QSS)",
                    new List<int>(new int[] { 3140, 3139 })));
            return blocks;
        }
        void UpdateAssistant()
        {
            if (assistantLabel == null) return;
            List<string> lines = new List<string>();
            // Sugestao de ban: pior counter conhecido da pool de favoritos.
            suggestedVariant = SuggestVariant();
            if (!variantManual && KnownCount(enemies) > 0) selectedVariant = suggestedVariant;
            UpdateVariantButtons();
            if (suggestedVariant != "Padrao")
                lines.Add("Variante sugerida: " + suggestedVariant);
            CounterInfo worst = null;
            Build worstBuild = null;
            List<Build> pool = new List<Build>(builds);
            if (previewBuild != null && previewBuild.Source == "OP.GG") pool.Add(previewBuild);
            foreach (Build b in pool)
                foreach (CounterInfo c in b.Counters)
                    if (worst == null || c.Advantage < worst.Advantage) { worst = c; worstBuild = b; }
            if (worst != null)
                lines.Add("Ban sugerido: " + worst.Name + " (counter de " +
                    ChampionName(worstBuild.ChampionId) + ", " + worst.Advantage + "%)");
            // Sugestao de pick entre favoritos contra a comp inimiga.
            Build bestPick = null;
            double bestScore = -1;
            foreach (Build b in builds)
            {
                double score = 50;
                int known = 0;
                foreach (EnemyInfo e in enemies)
                {
                    CounterInfo c = b.CounterFor(e.ChampionId);
                    if (c != null) { score += (c.Advantage - 50); known++; }
                }
                if (currentPosition.Length > 0 && b.Position == currentPosition) score += 5;
                if (score > bestScore) { bestScore = score; bestPick = b; }
            }
            if (bestPick != null)
                lines.Add("Pick da sua pool: " + ChampionName(bestPick.ChampionId) +
                    " " + PositionLabel(bestPick.Position));
            // Equilibrio AD/AP do time aliado (aproximado pela lista curada).
            int allyKnown = KnownCount(allies);
            if (allyKnown > 0)
            {
                int allyAp = CountIn(allies, ApChampions);
                lines.Add("Seu time: " + allyAp + " AP / " + (allyKnown - allyAp) + " AD (aprox.)");
            }
            List<KeyValuePair<string, List<int>>> situational = SituationalBlocks();
            if (situational.Count > 0)
            {
                List<string> names = new List<string>();
                foreach (KeyValuePair<string, List<int>> block in situational)
                    names.Add(block.Key.Replace("Situacional: ", ""));
                lines.Add("Situacional: " + string.Join(", ", names.ToArray()));
            }
            else if (KnownCount(enemies) > 0) lines.Add("Situacional: comp inimiga equilibrada.");
            assistantLabel.Text = lines.Count > 0
                ? string.Join("\n", lines.ToArray())
                : "Ban/pick e situacionais aparecem na selecao.";
            // Reflete situacionais no card de itens sem duplicar.
            if (itemsInfo != null)
            {
                string baseText = itemsInfo.Text;
                int cut = baseText.IndexOf(" | Situacional:");
                if (cut >= 0) baseText = baseText.Substring(0, cut);
                if (situational.Count > 0)
                {
                    List<string> itemNamesList = new List<string>();
                    foreach (KeyValuePair<string, List<int>> block in situational)
                        if (block.Value.Count > 0) itemNamesList.Add(ItemName(block.Value[0]));
                    itemsInfo.Text = baseText + " | Situacional: " + string.Join(", ", itemNamesList.ToArray());
                }
                else itemsInfo.Text = baseText;
            }
        }

        // ---------- editor de builds ----------
        List<int> ParseIntList(string text)
        {
            List<int> result = new List<int>();
            foreach (string part in text.Split(','))
            {
                int value;
                if (int.TryParse(part.Trim(), out value) && value > 0) result.Add(value);
            }
            return result;
        }
        string JoinInts(List<int> values)
        {
            List<string> parts = new List<string>();
            foreach (int v in values) parts.Add(v.ToString());
            return string.Join(",", parts.ToArray());
        }
        void SaveBuildsJson()
        {
            List<object> list = new List<object>();
            foreach (Build b in builds)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["championId"] = b.ChampionId;
                d["championName"] = b.ChampionName;
                d["position"] = b.Position;
                d["name"] = b.Name;
                d["enabled"] = b.Enabled;
                d["primaryStyleId"] = b.PrimaryStyleId;
                d["subStyleId"] = b.SubStyleId;
                d["selectedPerkIds"] = b.SelectedPerkIds.ToArray();
                d["spell1Id"] = b.Spell1Id;
                d["spell2Id"] = b.Spell2Id;
                d["skillOrder"] = b.SkillOrder;
                d["notes"] = b.Notes;
                List<object> blocks = new List<object>();
                foreach (KeyValuePair<string, List<int>> block in b.Blocks)
                {
                    Dictionary<string, object> bd = new Dictionary<string, object>();
                    bd["type"] = block.Key;
                    bd["items"] = block.Value.ToArray();
                    blocks.Add(bd);
                }
                d["blocks"] = blocks.ToArray();
                List<object> counters = new List<object>();
                foreach (CounterInfo c in b.Counters)
                {
                    Dictionary<string, object> cd = new Dictionary<string, object>();
                    cd["championId"] = c.ChampionId;
                    cd["name"] = c.Name;
                    cd["advantage"] = c.Advantage;
                    cd["note"] = c.Note;
                    counters.Add(cd);
                }
                d["counters"] = counters.ToArray();
                list.Add(d);
            }
            Dictionary<string, object> root = new Dictionary<string, object>();
            root["builds"] = list.ToArray();
            string path = BuildsPath();
            if (!File.Exists(path)) path = Path.Combine(AppDir(), "builds.json");
            File.WriteAllText(path, Json.Stringify(root), Encoding.UTF8);
        }
        void OpenBuildEditor()
        {
            Build source = previewBuild;
            Form dialog = new Form();
            dialog.Text = "Editor de builds - Feeh Builds v0.4.0";
            dialog.Size = new Size(520, 560);
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.BackColor = Theme.Bg;
            dialog.ForeColor = Theme.Text;
            dialog.Font = Theme.Body(9.5f);
            string[] labels = new string[] {
                "Nome da build", "Campeao (nome)", "Champion ID", "Posicao (top/jungle/middle/bottom/utility)",
                "Estilo primario ID", "Estilo secundario ID", "Runas (9 IDs separados por virgula)",
                "Feitico 1 ID", "Feitico 2 ID", "Ordem de habilidades", "Itens core (IDs separados por virgula)"
            };
            string[] values = new string[] {
                source != null ? source.Name : "",
                source != null ? ChampionName(source.ChampionId) : ChampionName(previewChampionId),
                source != null ? source.ChampionId.ToString() : previewChampionId.ToString(),
                source != null ? source.Position : (currentPosition.Length > 0 ? currentPosition : "bottom"),
                source != null ? source.PrimaryStyleId.ToString() : "8000",
                source != null ? source.SubStyleId.ToString() : "8300",
                source != null ? JoinInts(source.SelectedPerkIds) : "",
                source != null ? source.Spell1Id.ToString() : "4",
                source != null ? source.Spell2Id.ToString() : "7",
                source != null ? source.SkillOrder : "Q > W > E",
                source != null ? JoinInts(source.CoreItems()) : ""
            };
            TextBox[] boxes = new TextBox[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                MakeLabel(dialog, labels[i], 20, 14 + i * 42, 300, 20, Theme.Body(9f), Theme.Muted);
                boxes[i] = new TextBox();
                boxes[i].Location = new Point(20, 34 + i * 42);
                boxes[i].Size = new Size(460, 24);
                boxes[i].Text = values[i];
                boxes[i].BackColor = Theme.Panel2;
                boxes[i].ForeColor = Theme.Text;
                boxes[i].BorderStyle = BorderStyle.FixedSingle;
                dialog.Controls.Add(boxes[i]);
            }
            // Reposiciona: rotulos e campos alternados nao cabem; usa grade compacta.
            for (int i = 0; i < labels.Length; i++)
            {
                boxes[i].Location = new Point(250, 14 + i * 40);
                boxes[i].Size = new Size(240, 24);
            }
            int labelIndex = 0;
            foreach (Control control in dialog.Controls)
            {
                Label l = control as Label;
                if (l != null) { l.Location = new Point(20, 16 + labelIndex * 40); l.Size = new Size(225, 32); labelIndex++; }
            }
            CheckBox enabledBox = new CheckBox();
            enabledBox.Text = "Build ativada (importacao automatica)";
            enabledBox.Location = new Point(20, 462); enabledBox.Size = new Size(320, 24);
            enabledBox.Checked = source == null || source.Enabled;
            enabledBox.ForeColor = Theme.Text;
            dialog.Controls.Add(enabledBox);
            HudButton save = MakeButton(dialog, "SALVAR BUILD", 20, 492, 220, 36, true);
            HudButton cancel = MakeButton(dialog, "Cancelar", 260, 492, 140, 36, false);
            cancel.Click += delegate { dialog.DialogResult = DialogResult.Cancel; dialog.Close(); };
            save.Click += delegate
            {
                int championId, primary, secondary, spell1, spell2;
                if (!int.TryParse(boxes[2].Text.Trim(), out championId) || championId <= 0 ||
                    !int.TryParse(boxes[4].Text.Trim(), out primary) ||
                    !int.TryParse(boxes[5].Text.Trim(), out secondary) ||
                    !int.TryParse(boxes[7].Text.Trim(), out spell1) ||
                    !int.TryParse(boxes[8].Text.Trim(), out spell2))
                {
                    MessageBox.Show("Confira os campos numericos (IDs).", "Feeh Builds");
                    return;
                }
                List<int> perks = ParseIntList(boxes[6].Text);
                if (perks.Count != 9)
                {
                    MessageBox.Show("Runas: preciso de exatamente 9 IDs separados por virgula.", "Feeh Builds");
                    return;
                }
                string position = boxes[3].Text.Trim().ToLowerInvariant();
                Build existing = null;
                foreach (Build b in builds)
                    if (b.ChampionId == championId && b.Position == position) existing = b;
                Build target = existing != null ? existing : new Build();
                target.ChampionId = championId;
                target.ChampionName = boxes[1].Text.Trim();
                target.Position = position;
                target.Name = boxes[0].Text.Trim();
                target.Enabled = enabledBox.Checked;
                target.PrimaryStyleId = primary;
                target.SubStyleId = secondary;
                target.SelectedPerkIds = perks;
                target.Spell1Id = spell1;
                target.Spell2Id = spell2;
                target.SkillOrder = boxes[9].Text.Trim();
                List<int> core = ParseIntList(boxes[10].Text);
                if (existing == null || target.Blocks.Count == 0)
                {
                    target.Blocks.Clear();
                    target.Blocks.Add(new KeyValuePair<string, List<int>>("Core", core));
                }
                else
                {
                    int coreIndex = target.Blocks.Count > 1 ? 1 : 0;
                    target.Blocks[coreIndex] = new KeyValuePair<string, List<int>>(target.Blocks[coreIndex].Key, core);
                }
                if (existing == null) builds.Add(target);
                try
                {
                    SaveBuildsJson();
                    LoadBuilds();
                    RefreshFavorites();
                    UpdatePreview(championId, FindBuild(championId, position));
                    Log("Build salva pelo editor: " + target.Name);
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                }
                catch (Exception ex) { MessageBox.Show("Nao salvou: " + ex.Message, "Feeh Builds"); }
            };
            dialog.ShowDialog(this);
            dialog.Dispose();
        }

        // ---------- polling / champ select ----------
        void SetIdleOverlay()
        {
            string idle = "Aguardando partida...\n\nF8 mostra/esconde\nF9 click-through";
            overlay.SetText(idle);
            if (overlayPreview.Text != idle) overlayPreview.Text = idle;
        }
        void Poll()
        {
            if (pollRunning) return;
            pollRunning = true;
            try
            {
                if (!lcu.Discover(manualLockfile))
                {
                    statusLabel.Text = "Client: nao encontrado.\nAbra o LoL ou aponte\no lockfile.";
                    phaseLabel.Text = "CLIENT DESCONECTADO";
                    phaseLabel.ForeColor = Theme.Red;
                    phase = "";
                    // Sem client nao ha Live Client pra consultar; so se uma
                    // partida estava em andamento, tenta fechar o pos-jogo.
                    if (inGame) UpdateOverlayFromLive();
                    else SetIdleOverlay();
                    return;
                }
                LoadStaticDataAsync();
                phase = lcu.Request("GET", "/lol-gameflow/v1/gameflow-phase", null).Trim().Trim('"');
                FetchRankedStats();
                statusLabel.Text = "Client conectado\n" + championNames.Count + " campeoes // " + itemNames.Count + " itens" +
                    (lpText.Length > 0 ? "\n" + lpText : "");
                phaseLabel.Text = "CLIENT CONECTADO // " + phase.ToUpperInvariant();
                phaseLabel.ForeColor = Theme.Green;

                if (phase == "ChampSelect") PollChampSelect();
                else if (phase != "InProgress" && phase != "GameStart")
                {
                    currentChampionId = 0; currentBuild = null;
                    candidateKey = ""; candidateCount = 0; lastImportedKey = "";
                    if (enemies.Count > 0 || allies.Count > 0)
                    {
                        enemies.Clear(); allies.Clear(); enemiesKey = "";
                        UpdateMatchup(); UpdateAssistant();
                    }
                }
                // Live Client so durante a partida (ou uma vez ao sair dela,
                // pra fechar o relatorio pos-jogo). Fora disso, nada de
                // bater na porta 2999 a cada segundo.
                if (phase == "InProgress" || phase == "GameStart" || inGame)
                    UpdateOverlayFromLive();
                else
                    SetIdleOverlay();
            }
            catch (Exception ex)
            {
                phaseLabel.Text = "ERRO DE COMUNICACAO LOCAL";
                phaseLabel.ForeColor = Theme.Red;
                Log("Poll: " + ex.Message);
            }
            finally { pollRunning = false; }
        }

        void PollChampSelect()
        {
            Dictionary<string, object> session = Json.AsDict(lcu.GetJson("/lol-champ-select/v1/session"));
            if (session == null) return;
            int localCell = Json.GetInt(session, "localPlayerCellId");
            Dictionary<string, object> me = null;
            foreach (object raw in Json.AsList(Json.Get(session, "myTeam")))
            {
                Dictionary<string, object> player = Json.AsDict(raw);
                if (player != null && Json.GetInt(player, "cellId") == localCell) { me = player; break; }
            }

            List<EnemyInfo> newAllies = new List<EnemyInfo>();
            foreach (object raw in Json.AsList(Json.Get(session, "myTeam")))
            {
                Dictionary<string, object> player = Json.AsDict(raw);
                if (player == null) continue;
                EnemyInfo ally = new EnemyInfo();
                ally.ChampionId = Json.GetInt(player, "championId");
                ally.Position = Json.GetString(player, "assignedPosition").ToLowerInvariant();
                newAllies.Add(ally);
            }
            List<EnemyInfo> newEnemies = new List<EnemyInfo>();
            StringBuilder keyBuilder = new StringBuilder();
            foreach (EnemyInfo ally in newAllies)
                keyBuilder.Append("A").Append(ally.ChampionId).Append(":").Append(ally.Position).Append(";");
            foreach (object raw in Json.AsList(Json.Get(session, "theirTeam")))
            {
                Dictionary<string, object> player = Json.AsDict(raw);
                if (player == null) continue;
                EnemyInfo enemy = new EnemyInfo();
                enemy.ChampionId = Json.GetInt(player, "championId");
                enemy.Position = Json.GetString(player, "assignedPosition").ToLowerInvariant();
                newEnemies.Add(enemy);
                keyBuilder.Append(enemy.ChampionId).Append(":").Append(enemy.Position).Append(";");
            }
            if (keyBuilder.ToString() != enemiesKey)
            {
                enemies = newEnemies;
                allies = newAllies;
                enemiesKey = keyBuilder.ToString();
                UpdateMatchup();
                UpdateAssistant();
            }

            if (me == null) return;
            int championId = Json.GetInt(me, "championId");
            string position = Json.GetString(me, "assignedPosition").ToLowerInvariant();
            currentChampionId = championId;
            currentPosition = position;

            if (championId <= 0)
            {
                candidateKey = ""; candidateCount = 0;
                UpdateAssistant();
                return;
            }
            if (currentChampionId != championId) variantManual = false;
            currentBuild = ResolveBuild(championId, position);
            if (currentBuild == null || !currentBuild.Enabled) QueueAutoBuild(championId, position);
            if (previewChampionId != championId || previewBuild != currentBuild)
                UpdatePreview(championId, currentBuild);

            string key = championId + ":" + position + ":" + (currentBuild != null ? currentBuild.Name : "riot");
            if (key == candidateKey) candidateCount++;
            else { candidateKey = key; candidateCount = 1; }

            if (autoImportBox.Checked && candidateCount >= 2 && key != lastImportedKey)
            {
                if (currentBuild != null && !currentBuild.Enabled)
                {
                    Log("Build de exemplo desativada para " + ChampionName(championId) + ". Use IMPORTAR BUILD se quiser testar.");
                    lastImportedKey = key;
                }
                else
                {
                    ImportCurrent(false);
                    lastImportedKey = key;
                }
            }
        }

        // ---------- importacao ----------
        void ImportCurrent(bool manual)
        {
            try
            {
                if (!lcu.Connected && !lcu.Discover(manualLockfile)) { Log("Importacao: client nao encontrado."); return; }
                // Manual fora da selecao importa o campeao em preview.
                int targetChampion = currentChampionId;
                string targetPosition = currentPosition;
                Build build = currentBuild;
                if (targetChampion <= 0 && manual && previewChampionId > 0)
                {
                    targetChampion = previewChampionId;
                    build = previewBuild;
                    if (build != null) targetPosition = build.Position;
                }
                if (targetChampion <= 0) { Log("Importacao: selecione um campeao (busca ou favorito) ou entre na selecao."); return; }
                bool fromRiot = false;
                if (build == null || !build.Enabled)
                {
                    Build auto = null;
                    lock (autoBuilds) { autoBuilds.TryGetValue(AutoKey(targetChampion, targetPosition), out auto); }
                    if (auto == null)
                    {
                        try { auto = FetchOpggBuild(targetChampion, targetPosition); }
                        catch (Exception ex) { Log("Build automatica OP.GG: " + ex.Message); }
                        if (auto != null)
                        {
                            lock (autoBuilds) { autoBuilds[AutoKey(targetChampion, auto.Position)] = auto; }
                            SaveAutoCache();
                        }
                    }
                    if (auto != null) build = auto;
                }
                if (build == null)
                {
                    if (!riotFallbackBox.Checked && !manual) return;
                    string key = RiotPreviewKey(targetChampion, targetPosition);
                    lock (riotPreviewCache) { riotPreviewCache.TryGetValue(key, out build); }
                    if (build == null) build = FetchRiotRecommendedRunes(targetChampion, targetPosition);
                    fromRiot = build != null;
                    if (build == null) { Log("Riot nao retornou runa recomendada para " + ChampionName(targetChampion) + "."); return; }
                    lock (riotPreviewCache) { riotPreviewCache[key] = build; }
                }
                if (manual && !build.Enabled)
                {
                    DialogResult answer = MessageBox.Show(
                        "Esta e uma build de EXEMPLO, pode estar fora do patch atual.\nImportar mesmo assim para testar o fluxo?",
                        "Feeh Builds", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (answer != DialogResult.Yes) return;
                }
                build = ApplyVariant(build);
                ImportRunes(build);
                if (!fromRiot)
                {
                    ImportSpells(build);
                    ImportItemSet(build);
                }
                else
                {
                    ImportItemSet(build);
                    if (previewChampionId == targetChampion && previewBuild == null) UpdateCards(null);
                }
                Log("Importado: " + build.Name + (fromRiot ? " (runas da Riot)" : " (runas + feiticos + item set)"));
                heroBadge = "IMPORTADO";
                heroPanel.Invalidate();
            }
            catch (Exception ex) { Log("Importacao falhou: " + ex.Message); }
        }

        Build FetchRiotRecommendedRunes(int championId, string position)
        {
            List<string> positions = new List<string>();
            positions.Add(position.ToUpperInvariant());
            positions.Add(position.ToLowerInvariant());
            if (position == "bottom") { positions.Add("adc"); positions.Add("ADC"); positions.Add("bot"); }
            if (position == "middle") { positions.Add("mid"); positions.Add("MID"); }
            if (position == "utility") { positions.Add("support"); positions.Add("SUPPORT"); }
            positions.Add("MIDDLE"); positions.Add("BOTTOM"); positions.Add("TOP");
            positions.Add("JUNGLE"); positions.Add("UTILITY");
            positions.Add("middle"); positions.Add("bottom"); positions.Add("top");
            positions.Add("jungle"); positions.Add("utility");
            HashSet<string> tried = new HashSet<string>();
            object firstRaw = null;
            foreach (string pos in positions)
            {
                if (pos.Length == 0 || tried.Contains(pos)) continue;
                tried.Add(pos);
                try
                {
                    string path = "/lol-perks/v1/recommended-pages/champion/" + championId + "/position/" + pos + "/map/11";
                    object raw = lcu.GetJson(path);
                    if (firstRaw == null && raw != null) firstRaw = raw;
                    Dictionary<string, object> page = FindRunePage(raw);
                    if (page == null) continue;
                    Build b = new Build();
                    b.ChampionId = championId;
                    b.ChampionName = ChampionName(championId);
                    b.Position = position;
                    b.Name = "Feeh Builds - " + ChampionName(championId) + " (Riot)";
                    b.PrimaryStyleId = GetAnyInt(page, "primaryStyleId", "primaryStyle", "styleId", "primaryPathId");
                    b.SubStyleId = GetAnyInt(page, "subStyleId", "subStyle", "secondaryStyleId", "subPathId");
                    foreach (int perk in GetPerkIds(page)) b.SelectedPerkIds.Add(perk);
                    if (b.PrimaryStyleId > 0 && b.SelectedPerkIds.Count >= 6) return b;
                }
                catch (Exception ex) { Log("Runa recomendada (" + pos + "): " + ex.Message); }
            }
            if (lastRiotDiagChampion != championId)
            {
                lastRiotDiagChampion = championId;
                Log("Diagnostico runa Riot: resposta " + DescribeShape(firstRaw) + " (posicao: " + (position.Length > 0 ? position : "sem rota") + ").");
            }
            return null;
        }
        string DescribeShape(object raw)
        {
            if (raw == null) return "vazia";
            Dictionary<string, object> dict = Json.AsDict(raw);
            if (dict != null)
            {
                List<string> keys = new List<string>();
                foreach (KeyValuePair<string, object> pair in dict) keys.Add(pair.Key);
                return "objeto com chaves [" + string.Join(", ", keys.ToArray()) + "]";
            }
            List<object> list = Json.AsList(raw);
            if (list.Count == 0) return "lista vazia";
            Dictionary<string, object> first = Json.AsDict(list[0]);
            if (first != null)
            {
                List<string> keys = new List<string>();
                foreach (KeyValuePair<string, object> pair in first) keys.Add(pair.Key);
                return "lista de " + list.Count + ", primeiro item com chaves [" + string.Join(", ", keys.ToArray()) + "]";
            }
            return "lista de " + list.Count + " itens simples";
        }
        int GetAnyInt(Dictionary<string, object> dict, params string[] keys)
        {
            foreach (string key in keys)
            {
                int value = Json.GetInt(dict, key);
                if (value > 0) return value;
            }
            return 0;
        }
        List<int> GetPerkIds(Dictionary<string, object> dict)
        {
            string[] keys = new string[] { "selectedPerkIds", "perks", "perkIds", "selectedPerks", "runeIds" };
            foreach (string key in keys)
            {
                List<int> ids = new List<int>();
                foreach (object raw in Json.AsList(Json.Get(dict, key)))
                {
                    Dictionary<string, object> entry = Json.AsDict(raw);
                    if (entry != null)
                    {
                        int id = GetAnyInt(entry, "id", "perkId", "runeId");
                        if (id > 0) ids.Add(id);
                    }
                    else
                    {
                        try { int id = Convert.ToInt32(raw); if (id > 0) ids.Add(id); } catch { }
                    }
                }
                if (ids.Count >= 6) return ids;
            }
            return new List<int>();
        }
        Dictionary<string, object> FindRunePage(object data)
        {
            Dictionary<string, object> dict = Json.AsDict(data);
            if (dict != null)
            {
                if (GetAnyInt(dict, "primaryStyleId", "primaryStyle", "styleId", "primaryPathId") > 0
                    && GetPerkIds(dict).Count >= 6)
                    return dict;
                foreach (KeyValuePair<string, object> pair in dict)
                {
                    Dictionary<string, object> found = FindRunePage(pair.Value);
                    if (found != null) return found;
                }
                return null;
            }
            foreach (object item in Json.AsList(data))
            {
                Dictionary<string, object> found = FindRunePage(item);
                if (found != null) return found;
            }
            return null;
        }
        Dictionary<string, object> RunePayload(Build build)
        {
            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["name"] = build.Name.StartsWith("Feeh Builds") ? build.Name : "Feeh Builds - " + build.Name;
            payload["primaryStyleId"] = build.PrimaryStyleId;
            payload["subStyleId"] = build.SubStyleId;
            payload["selectedPerkIds"] = build.SelectedPerkIds.ToArray();
            payload["current"] = true;
            return payload;
        }
        void ImportRunes(Build build)
        {
            Dictionary<string, object> payload = RunePayload(build);
            foreach (object raw in Json.AsList(lcu.GetJson("/lol-perks/v1/pages")))
            {
                Dictionary<string, object> page = Json.AsDict(raw);
                if (page == null) continue;
                if (Json.GetBool(page, "isEditable", true) && Json.GetString(page, "name").StartsWith("Feeh Builds"))
                {
                    long id = Json.GetLong(page, "id");
                    payload["id"] = id;
                    lcu.Request("PUT", "/lol-perks/v1/pages/" + id, Json.Stringify(payload));
                    try { lcu.Request("PUT", "/lol-perks/v1/currentpage", id.ToString()); } catch { }
                    Log("Runas: pagina Feeh Builds atualizada e ativada.");
                    return;
                }
            }
            try
            {
                lcu.Request("POST", "/lol-perks/v1/pages", Json.Stringify(payload));
                Log("Runas: pagina Feeh Builds criada e ativada.");
            }
            catch (Exception ex)
            {
                Log("Runas: nao consegui criar pagina (provavel limite). Livre 1 pagina no client. Detalhe: " + ex.Message);
                throw;
            }
        }
        void ImportSpells(Build build)
        {
            if (build.Spell1Id <= 0 || build.Spell2Id <= 0) return;
            Dictionary<string, object> payload = new Dictionary<string, object>();
            payload["spell1Id"] = build.Spell1Id;
            payload["spell2Id"] = build.Spell2Id;
            lcu.Request("PATCH", "/lol-champ-select/v1/session/my-selection", Json.Stringify(payload));
            Log("Feiticos importados.");
        }
        void ImportItemSet(Build build)
        {
            List<KeyValuePair<string, List<int>>> situational = SituationalBlocks();
            if (build.Blocks.Count == 0 && situational.Count == 0) return;
            Dictionary<string, object> summoner = Json.AsDict(lcu.GetJson("/lol-summoner/v1/current-summoner"));
            long summonerId = Json.GetLong(summoner, "summonerId");
            long accountId = Json.GetLong(summoner, "accountId");
            if (summonerId <= 0) { Log("Item set: summonerId nao encontrado."); return; }
            string path = "/lol-item-sets/v1/item-sets/" + summonerId + "/sets";
            Dictionary<string, object> collection = null;
            try { collection = Json.AsDict(lcu.GetJson(path)); } catch { }
            if (collection == null) collection = new Dictionary<string, object>();

            List<object> sets = new List<object>();
            foreach (object raw in Json.AsList(Json.Get(collection, "itemSets")))
            {
                Dictionary<string, object> set = Json.AsDict(raw);
                if (set == null) continue;
                bool oursSameChampion = false;
                if (Json.GetString(set, "title").StartsWith("Feeh Builds"))
                {
                    foreach (object champ in Json.AsList(Json.Get(set, "associatedChampions")))
                        if (Convert.ToInt32(champ) == build.ChampionId) oursSameChampion = true;
                }
                if (!oursSameChampion) sets.Add(set);
            }
            List<object> blocks = new List<object>();
            List<KeyValuePair<string, List<int>>> allBlocks =
                new List<KeyValuePair<string, List<int>>>(build.Blocks);
            foreach (KeyValuePair<string, List<int>> block in situational) allBlocks.Add(block);
            foreach (KeyValuePair<string, List<int>> block in allBlocks)
            {
                List<object> items = new List<object>();
                foreach (int itemId in block.Value)
                {
                    Dictionary<string, object> item = new Dictionary<string, object>();
                    item["id"] = itemId.ToString();
                    item["count"] = 1;
                    items.Add(item);
                }
                Dictionary<string, object> blockDict = new Dictionary<string, object>();
                blockDict["type"] = block.Key;
                blockDict["items"] = items.ToArray();
                blocks.Add(blockDict);
            }
            Dictionary<string, object> newSet = new Dictionary<string, object>();
            newSet["title"] = "Feeh Builds - " + ChampionName(build.ChampionId);
            newSet["type"] = "custom";
            newSet["map"] = "any";
            newSet["mode"] = "any";
            newSet["associatedMaps"] = new int[] { 11 };
            newSet["associatedChampions"] = new int[] { build.ChampionId };
            newSet["preferredItemSlots"] = new object[0];
            newSet["sortrank"] = 1;
            newSet["startedFrom"] = "blank";
            newSet["priority"] = false;
            newSet["uid"] = "feeh-builds-" + build.ChampionId;
            newSet["blocks"] = blocks.ToArray();
            sets.Add(newSet);
            collection["accountId"] = accountId;
            collection["itemSets"] = sets.ToArray();
            collection["timestamp"] = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
            lcu.Request("PUT", path, Json.Stringify(collection));
            Log("Item set importado" + (situational.Count > 0 ? " com " + situational.Count + " bloco(s) situacional(is)" : "") + " (aparece na loja).");
        }

        // ---------- overlay in-game ----------
        string ObjectiveLine(string label, double nextAt, double gameTime)
        {
            if (nextAt < 0) return "";
            double remaining = nextAt - gameTime;
            if (remaining <= 0) return label + ": AGORA (aprox.)";
            return label + " em " + FormatTime(remaining) + " (aprox.)";
        }
        List<string> ObjectiveTimers(Dictionary<string, object> data, double gameTime)
        {
            double dragonAt = 300, baronAt = 1200, heraldAt = 840, inhibAt = -1;
            Dictionary<string, object> eventsRoot = Json.AsDict(Json.Get(data, "events"));
            foreach (object raw in Json.AsList(Json.Get(eventsRoot, "Events")))
            {
                Dictionary<string, object> ev = Json.AsDict(raw);
                if (ev == null) continue;
                string name = Json.GetString(ev, "EventName");
                double at = Json.GetDouble(ev, "EventTime");
                if (name == "DragonKill") dragonAt = at + 300;
                else if (name == "BaronKill") baronAt = at + 360;
                else if (name == "HeraldKill") heraldAt = -1;
                else if (name == "InhibKilled") inhibAt = at + 300;
            }
            List<string> lines = new List<string>();
            string dragon = ObjectiveLine("Dragao", dragonAt, gameTime);
            string baron = ObjectiveLine("Barao", baronAt, gameTime);
            string herald = ObjectiveLine("Arauto", heraldAt, gameTime);
            string inhib = ObjectiveLine("Inibidor", inhibAt, gameTime);
            if (dragon.Length > 0) lines.Add(dragon);
            if (herald.Length > 0 && gameTime < 1200) lines.Add(herald);
            if (baron.Length > 0) lines.Add(baron);
            if (inhib.Length > 0) lines.Add(inhib);
            return lines;
        }
        int ItemsValue(Dictionary<string, object> player)
        {
            int total = 0;
            foreach (object rawItem in Json.AsList(Json.Get(player, "items")))
            {
                Dictionary<string, object> item = Json.AsDict(rawItem);
                if (item == null) continue;
                int price;
                if (itemPrices.TryGetValue(Json.GetInt(item, "itemID"), out price))
                    total += price * Math.Max(1, Json.GetInt(item, "count"));
            }
            return total;
        }
        void MaybeSnapshot(double gameTime, int cs, int gold)
        {
            if (gameTime - lastSnapshotAt < 60) return;
            lastSnapshotAt = gameTime;
            Dictionary<string, object> snap = new Dictionary<string, object>();
            snap["time"] = (int)gameTime;
            snap["cs"] = cs;
            snap["gold"] = gold;
            snap["kills"] = lastKills;
            snap["deaths"] = lastDeaths;
            snap["assists"] = lastAssists;
            snap["level"] = lastLevel;
            snapshots.Add(snap);
        }
        string HistoryPath() { return Path.Combine(AppDir(), "historico.json"); }
        void FinishGameReport()
        {
            if (!inGame) return;
            inGame = false;
            scoutedThisGame = false;
            try
            {
                double minutes = Math.Max(1, lastGameTime / 60.0);
                double csPerMin = lastCs / minutes;
                double kda = (lastKills + lastAssists) / (double)Math.Max(1, lastDeaths);
                List<object> games = new List<object>();
                if (File.Exists(HistoryPath()))
                {
                    Dictionary<string, object> old = Json.AsDict(Json.Parse(File.ReadAllText(HistoryPath(), Encoding.UTF8)));
                    foreach (object raw in Json.AsList(Json.Get(old, "games"))) games.Add(raw);
                }
                double sumCs = 0, sumKda = 0;
                int sameChampion = 0;
                foreach (object raw in games)
                {
                    Dictionary<string, object> g = Json.AsDict(raw);
                    if (g == null || Json.GetString(g, "champion") != gameChampion) continue;
                    sumCs += Json.GetDouble(g, "csPerMin");
                    sumKda += Json.GetDouble(g, "kda");
                    sameChampion++;
                }
                Dictionary<string, object> game = new Dictionary<string, object>();
                game["champion"] = gameChampion;
                game["date"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                game["durationSeconds"] = (int)lastGameTime;
                game["cs"] = lastCs;
                game["csPerMin"] = Math.Round(csPerMin, 2);
                game["kills"] = lastKills;
                game["deaths"] = lastDeaths;
                game["assists"] = lastAssists;
                game["kda"] = Math.Round(kda, 2);
                game["snapshots"] = snapshots.ToArray();
                if (lpTotal > 0) { game["lpTotal"] = lpTotal; game["lpText"] = lpText; }
                games.Add(game);
                Dictionary<string, object> root = new Dictionary<string, object>();
                root["games"] = games.ToArray();
                File.WriteAllText(HistoryPath(), Json.Stringify(root), Encoding.UTF8);
                Log("Pos-jogo " + gameChampion + ": " + FormatTime(lastGameTime) + ", CS " + lastCs +
                    " (" + csPerMin.ToString("0.0") + "/min), KDA " + lastKills + "/" + lastDeaths + "/" + lastAssists +
                    " (" + kda.ToString("0.00") + "). Salvo em historico.json.");
                if (sameChampion > 0)
                    Log("Sua media de " + gameChampion + " (" + sameChampion + " jogo(s)): CS " +
                        (sumCs / sameChampion).ToString("0.0") + "/min, KDA " + (sumKda / sameChampion).ToString("0.00") + ".");
                else Log("Primeiro jogo registrado de " + gameChampion + " - vira sua referencia.");
            }
            catch (Exception ex) { Log("Pos-jogo nao salvou: " + ex.Message); }
            snapshots.Clear();
            lastSnapshotAt = -100;
            lastLevel = 0;
            lastCoreOwned = -1;
            spikeMessage = "";
        }
        void MaybeScout(List<Dictionary<string, object>> players)
        {
            if (scoutedThisGame) return;
            scoutedThisGame = true;
            string apiKey = ConfigGet("riotApiKey", "");
            if (apiKey.Length == 0)
            {
                if (!scoutHintLogged)
                {
                    scoutHintLogged = true;
                    Log("Scouting desligado. Pra ativar: gere uma chave em developer.riotgames.com e adicione a linha riotApiKey=SUA_CHAVE no config.txt (nunca mande a chave no chat).");
                }
                return;
            }
            List<string> riotIds = new List<string>();
            foreach (Dictionary<string, object> player in players)
            {
                string name = Json.GetString(player, "riotIdGameName");
                string tag = Json.GetString(player, "riotIdTagLine");
                if (name.Length > 0 && tag.Length > 0) riotIds.Add(name + "#" + tag);
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<string> lines = new List<string>();
                foreach (string riotId in riotIds)
                {
                    try
                    {
                        string[] parts = riotId.Split('#');
                        string accountUrl = "https://americas.api.riotgames.com/riot/account/v1/accounts/by-riot-id/" +
                            Uri.EscapeDataString(parts[0]) + "/" + Uri.EscapeDataString(parts[1]);
                        Dictionary<string, object> account = Json.AsDict(Json.Parse(HttpLocal.RequestRiotApi(accountUrl, apiKey)));
                        string puuid = Json.GetString(account, "puuid");
                        if (puuid.Length == 0) continue;
                        string leagueUrl = "https://br1.api.riotgames.com/lol/league/v4/entries/by-puuid/" +
                            Uri.EscapeDataString(puuid);
                        string rank = "sem rank solo";
                        foreach (object raw in Json.AsList(Json.Parse(HttpLocal.RequestRiotApi(leagueUrl, apiKey))))
                        {
                            Dictionary<string, object> entry = Json.AsDict(raw);
                            if (entry == null || Json.GetString(entry, "queueType") != "RANKED_SOLO_5x5") continue;
                            rank = Json.GetString(entry, "tier") + " " + Json.GetString(entry, "rank") +
                                " " + Json.GetInt(entry, "leaguePoints") + " LP (" +
                                Json.GetInt(entry, "wins") + "V/" + Json.GetInt(entry, "losses") + "D)";
                        }
                        lines.Add("Scout " + riotId + ": " + rank);
                    }
                    catch (Exception ex) { lines.Add("Scout " + riotId + ": falhou (" + ex.Message + ")"); }
                }
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            foreach (string line in lines) Log(line);
                        }));
                    }
                    catch { }
                }
            });
        }
        void UpdateOverlayFromLive()
        {
            try
            {
                string text = HttpLocal.Request("GET", "https://127.0.0.1:2999/liveclientdata/allgamedata", null, null, null);
                Dictionary<string, object> data = Json.AsDict(Json.Parse(text));
                if (data == null) return;
                Dictionary<string, object> active = Json.AsDict(Json.Get(data, "activePlayer"));
                Dictionary<string, object> gameData = Json.AsDict(Json.Get(data, "gameData"));
                double gold = Json.GetDouble(active, "currentGold");
                int level = Json.GetInt(active, "level");
                double gameTime = Json.GetDouble(gameData, "gameTime");
                string myName = Json.GetString(active, "riotIdGameName");
                if (myName.Length == 0) myName = Json.GetString(active, "summonerName");
                Dictionary<string, object> me = null;
                List<Dictionary<string, object>> players = new List<Dictionary<string, object>>();
                foreach (object raw in Json.AsList(Json.Get(data, "allPlayers")))
                {
                    Dictionary<string, object> player = Json.AsDict(raw);
                    if (player == null) continue;
                    players.Add(player);
                    string name = Json.GetString(player, "riotIdGameName");
                    if (name.Length == 0) name = Json.GetString(player, "summonerName");
                    if (myName.Length > 0 && string.Equals(name, myName, StringComparison.OrdinalIgnoreCase)) { me = player; continue; }
                    if (me == null && previewChampionId > 0 && Json.GetString(player, "championName") == ChampionName(previewChampionId)) me = player;
                }
                if (!inGame)
                {
                    inGame = true;
                    snapshots.Clear();
                    lastSnapshotAt = -100;
                    lastLevel = level;
                    lastCoreOwned = -1;
                    lastNextAffordable = false;
                    spikeMessage = "";
                    scoutedThisGame = false;
                    gameChampion = me != null ? Json.GetString(me, "championName") : ChampionName(previewChampionId);
                    Log("Partida detectada: " + gameChampion + ". Gravando snapshots pro pos-jogo.");
                }
                lastGameTime = gameTime;
                // Power spikes de nivel.
                if ((level >= 6 && lastLevel < 6) || (level >= 11 && lastLevel < 11) || (level >= 16 && lastLevel < 16))
                {
                    spikeMessage = "POWER SPIKE: nivel " + level + "!";
                    spikeUntil = gameTime + 15;
                    PlayAlert();
                }
                if (level > 0) lastLevel = level;

                StringBuilder sb = new StringBuilder();
                string champ = me != null ? Json.GetString(me, "championName") : ChampionName(previewChampionId);
                sb.AppendLine(champ.ToUpperInvariant() + "  NV " + level + "  " + FormatTime(gameTime));
                if (spikeMessage.Length > 0 && gameTime <= spikeUntil) sb.AppendLine(spikeMessage);
                Build build = previewBuild;
                if (build != null)
                {
                    if (build.SkillOrder.Length > 0) sb.AppendLine(build.SkillOrder);
                    HashSet<int> owned = new HashSet<int>();
                    if (me != null)
                        foreach (object rawItem in Json.AsList(Json.Get(me, "items")))
                        {
                            Dictionary<string, object> item = Json.AsDict(rawItem);
                            if (item != null) owned.Add(Json.GetInt(item, "itemID"));
                        }
                    int nextItem = 0;
                    int coreOwned = 0;
                    foreach (int itemId in build.CoreItems())
                    {
                        sb.AppendLine((owned.Contains(itemId) ? "[x] " : "[ ] ") + ItemName(itemId));
                        if (owned.Contains(itemId)) coreOwned++;
                        if (nextItem == 0 && !owned.Contains(itemId)) nextItem = itemId;
                    }
                    if (lastCoreOwned >= 0 && coreOwned > lastCoreOwned)
                    {
                        spikeMessage = "POWER SPIKE: item core fechado!";
                        spikeUntil = gameTime + 15;
                    }
                    lastCoreOwned = coreOwned;
                    if (nextItem > 0)
                    {
                        int price;
                        if (itemPrices.TryGetValue(nextItem, out price))
                        {
                            int missing = price - (int)gold;
                            bool affordable = missing <= 0;
                            if (affordable && !lastNextAffordable)
                            {
                                spikeMessage = "POWER SPIKE: ouro pro " + ItemName(nextItem) + "!";
                                spikeUntil = gameTime + 15;
                            }
                            lastNextAffordable = affordable;
                            sb.AppendLine(missing > 0
                                ? "PROXIMO: faltam " + missing + " de ouro"
                                : "PROXIMO: JA DA PRA COMPRAR");
                        }
                    }
                }
                else sb.AppendLine("Sem build curada nesta partida.");
                if (me != null)
                {
                    Dictionary<string, object> scores = Json.AsDict(Json.Get(me, "scores"));
                    lastCs = Json.GetInt(scores, "creepScore");
                    lastKills = Json.GetInt(scores, "kills");
                    lastDeaths = Json.GetInt(scores, "deaths");
                    lastAssists = Json.GetInt(scores, "assists");
                    sb.AppendLine("OURO " + (int)gold + "  CS " + lastCs +
                        "  KDA " + lastKills + "/" + lastDeaths + "/" + lastAssists);
                    // Lane diff contra o oponente da mesma rota.
                    string myPosition = Json.GetString(me, "position");
                    string myTeam = Json.GetString(me, "team");
                    foreach (Dictionary<string, object> other in players)
                    {
                        if (other == me) continue;
                        if (Json.GetString(other, "team") == myTeam) continue;
                        if (myPosition.Length == 0 || Json.GetString(other, "position") != myPosition) continue;
                        Dictionary<string, object> os = Json.AsDict(Json.Get(other, "scores"));
                        int csDiff = lastCs - Json.GetInt(os, "creepScore");
                        int levelDiff = level - Json.GetInt(other, "level");
                        int valueDiff = ItemsValue(me) - ItemsValue(other);
                        sb.AppendLine("LANE vs " + Json.GetString(other, "championName") +
                            ": CS " + (csDiff >= 0 ? "+" : "") + csDiff +
                            "  NV " + (levelDiff >= 0 ? "+" : "") + levelDiff +
                            "  itens " + (valueDiff >= 0 ? "+" : "") + valueDiff + "g");
                        sb.AppendLine("KDA dele: " + Json.GetInt(os, "kills") + "/" +
                            Json.GetInt(os, "deaths") + "/" + Json.GetInt(os, "assists"));
                        break;
                    }
                    MaybeSnapshot(gameTime, lastCs, (int)gold);
                }
                foreach (string line in ObjectiveTimers(data, gameTime))
                {
                    sb.AppendLine(line);
                    if (line.Contains(" em 00:30 "))
                    {
                        string alertKey = line.Split(' ')[0] + ":" + (int)(gameTime / 60);
                        if (!objectiveAlerted.Contains(alertKey))
                        {
                            objectiveAlerted.Add(alertKey);
                            PlayAlert();
                        }
                    }
                }
                MaybeScout(players);
                sb.AppendLine("F8 overlay // F9 click-through");
                string overlayText = sb.ToString();
                overlay.SetText(overlayText);
                if (overlayPreview.Text != overlayText) overlayPreview.Text = overlayText;
            }
            catch
            {
                if (inGame && phase != "InProgress" && phase != "GameStart") FinishGameReport();
                if (phase != "InProgress") SetIdleOverlay();
            }
        }
        string FormatTime(double seconds)
        {
            int total = (int)seconds;
            return string.Format("{0:00}:{1:00}", total / 60, total % 60);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
