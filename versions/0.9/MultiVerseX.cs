using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

public class Game { public string Name; public string Platform; public string Path; }
public class Config { public string Platform; public string Executable; }
public class LibraryData { public List<Game> Games = new List<Game>(); public List<Config> Emulators = new List<Config>(); }
public class PlatformInfo {
    public string Name, Emulator, Url, Args, Status;
    public bool Local;
    public PlatformInfo(string n,string e,string u,string a,string s,bool l){Name=n;Emulator=e;Url=u;Args=a;Status=s;Local=l;}
}
static class Program {
    [STAThread] static void Main(string[] args){if(args.Length==2&&args[0]=="--apply-update"){int pid;if(int.TryParse(args[1],out pid))UpdateService.Apply(pid);return;}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length==1&&args[0]=="--install-playstation"){PlayStationGames.InstallBoth();return;}
        Application.Run(new MainForm());}
}
static class UpdateService {
    public const string CurrentVersion="0.9";
    const string Feed="https://raw.githubusercontent.com/socortes5555-sudo/MultiVersex/main/";
    static readonly string InstallDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MultiVerseX");
    public static string[] Check(){
        ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
        using(var web=new WebClient()){
            var parts=web.DownloadString(Feed+"latest.txt").Trim().Split(new[]{' ','\r','\n','\t'},StringSplitOptions.RemoveEmptyEntries);
            Version v;if(parts.Length!=2||!Version.TryParse(parts[0],out v)||parts[1].Length!=64||parts[1].Any(c=>!Uri.IsHexDigit(c)))throw new Exception("Manifesto de atualização inválido.");
            return v>new Version(CurrentVersion)?parts:null;
        }
    }
    static string Hash(byte[] data){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","");}
    public static void Prepare(string[] release){
        if(!string.Equals(Path.GetFullPath(Application.ExecutablePath),Path.Combine(InstallDir,"MultiVerseX.exe"),StringComparison.OrdinalIgnoreCase))throw new Exception("Execute o MultiVerse X instalado pelo atalho da área de trabalho.");
        string stage=Path.Combine(InstallDir,"update-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
        byte[] source;using(var web=new WebClient())source=web.DownloadData(Feed+"versions/"+release[0]+"/MultiVerseX.cs");
        if(!string.Equals(Hash(source),release[1],StringComparison.OrdinalIgnoreCase))throw new Exception("A integridade da atualização não confere.");
        string cs=Path.Combine(stage,"MultiVerseX.cs"), next=Path.Combine(stage,"MultiVerseX.next.exe");File.WriteAllBytes(cs,source);
        string csc=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Microsoft.NET","Framework64","v4.0.30319","csc.exe");
        if(!File.Exists(csc))csc=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Microsoft.NET","Framework","v4.0.30319","csc.exe");
        if(!File.Exists(csc))throw new Exception("Compilador .NET Framework não encontrado.");
        var start=new ProcessStartInfo(csc,"/nologo /optimize+ /target:winexe /platform:anycpu /out:\""+next+"\" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xml.dll \""+cs+"\""){UseShellExecute=false,CreateNoWindow=true};
        using(var compiler=Process.Start(start)){if(!compiler.WaitForExit(120000)||compiler.ExitCode!=0||!File.Exists(next))throw new Exception("Falha na compilação. Sua instalação não foi alterada.");}
        string helper=Path.Combine(stage,"Updater.exe");File.Copy(Application.ExecutablePath,helper);Process.Start(new ProcessStartInfo(helper,"--apply-update "+Process.GetCurrentProcess().Id){UseShellExecute=false});
    }
    public static void Apply(int pid){
        try{
            string stage=AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);if(!string.Equals(Path.GetDirectoryName(stage),InstallDir,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(stage).StartsWith("update-"))return;
            try{using(var old=Process.GetProcessById(pid)){if(!old.WaitForExit(30000))throw new Exception("Feche todas as janelas do MultiVerse X e tente novamente.");}}catch(ArgumentException){}
            string target=Path.Combine(InstallDir,"MultiVerseX.exe"),next=Path.Combine(stage,"MultiVerseX.next.exe"),backup=Path.Combine(stage,"MultiVerseX.backup.exe");
            File.Replace(next,target,backup);try{Process.Start(new ProcessStartInfo(target){WorkingDirectory=InstallDir,UseShellExecute=false});}catch{File.Replace(backup,target,null);throw;}
        }catch(Exception ex){MessageBox.Show("Não foi possível concluir a atualização: "+ex.Message,"MultiVerse X");}
    }
}
public class MainForm : Form {
    readonly Color Bg=Color.FromArgb(8,12,27), PanelColor=Color.FromArgb(20,30,52), Accent=Color.FromArgb(28,119,218), Muted=Color.FromArgb(181,194,222);
    readonly string dataPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MultiVerseX","library.xml");
    readonly List<PlatformInfo> platforms = new List<PlatformInfo>{
        new PlatformInfo("PlayStation 1","DuckStation","https://github.com/stenzek/duckstation","{file}","Emulador externo",true),
        new PlatformInfo("PlayStation 2","PCSX2","https://pcsx2.net/","{file}","Emulador externo",true),
        new PlatformInfo("PlayStation 3","RPCS3","https://rpcs3.net/","{file}","Emulador externo • requer configuração",true),
        new PlatformInfo("PlayStation 4","shadPS4","https://github.com/shadps4-emu/shadPS4/releases/tag/v.0.21.0","{file}","Compatibilidade por jogo",true),
        new PlatformInfo("PlayStation 5","SharpEmu","https://github.com/sharpemu/sharpemu/releases/tag/v0.0.8-release.2","{file}","Experimental • compatibilidade por jogo",true),
        new PlatformInfo("Xbox","xemu","https://xemu.app/","-dvd_path {file}","Emulador externo",true),
        new PlatformInfo("Xbox 360","Xenia","https://xenia.jp/","{file}","Emulador externo",true),
        new PlatformInfo("Xbox One","Xbox para PC","https://www.xbox.com/pt-BR/apps/xbox-app-for-pc","","Serviço oficial • não emula o console",false),
        new PlatformInfo("Xbox Series X/S","Xbox para PC","https://www.xbox.com/pt-BR/apps/xbox-app-for-pc","","Serviço oficial • não emula o console",false),
        new PlatformInfo("Nintendo 64","Project64","https://www.pj64-emu.com/","{file}","Emulador externo",true),
        new PlatformInfo("GameCube","Dolphin","https://dolphin-emu.org/","-e {file}","Emulador externo",true),
        new PlatformInfo("Wii","Dolphin","https://dolphin-emu.org/","-e {file}","Emulador externo",true),
        new PlatformInfo("Wii U","Cemu","https://cemu.info/","-g {file}","Emulador externo",true),
        new PlatformInfo("Nintendo Switch","Configuração manual","https://www.nintendo.com/","","Compatibilidade experimental • sem emulador incluído",true),
        new PlatformInfo("PC","Jogos instalados","https://store.steampowered.com/","","Executáveis locais e serviços oficiais",true)
    };
    readonly ListBox menu=new ListBox(); readonly TextBox search=new TextBox(); readonly FlowLayoutPanel grid=new FlowLayoutPanel(); readonly Label heading=new Label(), info=new Label(); readonly FlowLayoutPanel actions=new FlowLayoutPanel();
    readonly Dictionary<string,string> packages=new Dictionary<string,string>{{"DuckStation","Stenzek.DuckStation"},{"PCSX2","PCSX2Team.PCSX2"},{"xemu","xemu-project.xemu"},{"Xenia","Xenia.Xenia"},{"Project64","Project64.Project64"},{"Cemu","Cemu.Cemu"}};
    readonly Dictionary<string,string[]> executableNames=new Dictionary<string,string[]>{{"DuckStation",new[]{"duckstation-qt-x64-ReleaseLTCG.exe","duckstation-qt-x64-Release.exe","duckstation-qt.exe","duckstation.exe"}},{"PCSX2",new[]{"pcsx2-qt.exe","pcsx2.exe"}},{"RPCS3",new[]{"rpcs3.exe"}},{"xemu",new[]{"xemu.exe"}},{"Xenia",new[]{"xenia.exe","xenia_canary.exe"}},{"Project64",new[]{"Project64.exe"}},{"Dolphin",new[]{"Dolphin.exe"}},{"Cemu",new[]{"Cemu.exe"}},{"shadPS4",new[]{"shadPS4.exe"}},{"SharpEmu",new[]{"SharpEmu.exe"}}};
    LibraryData library=new LibraryData();
    public MainForm(){
        Text="MultiVerse X | Central de jogos "+UpdateService.CurrentVersion;Size=new Size(1160,760);MinimumSize=new Size(850,600);StartPosition=FormStartPosition.CenterScreen;WindowState=FormWindowState.Maximized;BackColor=Bg;ForeColor=Color.White;Font=new Font("Segoe UI",10);
        ReadData();
        var outer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,BackColor=Bg};outer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,245));outer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Controls.Add(outer);
        var sidebar=new TableLayoutPanel{Dock=DockStyle.Fill,BackColor=Color.FromArgb(10,17,34),Padding=new Padding(12),RowCount=3,ColumnCount=1};sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute,100));sidebar.RowStyles.Add(new RowStyle(SizeType.Percent,100));sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute,48));outer.Controls.Add(sidebar,0,0);
        var logo=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom};TryPicture(logo,"logo.png");sidebar.Controls.Add(logo,0,0);
        menu.Dock=DockStyle.Fill;menu.BorderStyle=BorderStyle.None;menu.BackColor=sidebar.BackColor;menu.ForeColor=Color.White;menu.Font=new Font("Segoe UI",11);menu.IntegralHeight=false;menu.Items.Add("Início");menu.Items.Add("Catálogo de jogos");menu.Items.Add(Ps5Highlights.MenuName);menu.Items.Add("Onde baixar jogos");menu.Items.Add("PlayStation no GitHub");foreach(var p in platforms)menu.Items.Add(p.Name);menu.Items.Add("Minha biblioteca");sidebar.Controls.Add(menu,0,1);sidebar.Controls.Add(new Label{Text="VERSÃO "+UpdateService.CurrentVersion+" • WINDOWS",ForeColor=Muted,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter},0,2);
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(22),RowCount=5,ColumnCount=1};body.RowStyles.Add(new RowStyle(SizeType.Absolute,58));body.RowStyles.Add(new RowStyle(SizeType.Absolute,44));body.RowStyles.Add(new RowStyle(SizeType.Absolute,46));body.RowStyles.Add(new RowStyle(SizeType.Percent,100));body.RowStyles.Add(new RowStyle(SizeType.Absolute,110));outer.Controls.Add(body,1,0);
        heading.Dock=DockStyle.Fill;heading.Font=new Font("Segoe UI",24,FontStyle.Bold);heading.ForeColor=Color.White;heading.TextAlign=ContentAlignment.MiddleLeft;body.Controls.Add(heading,0,0);
        info.Dock=DockStyle.Fill;info.ForeColor=Muted;info.TextAlign=ContentAlignment.MiddleLeft;body.Controls.Add(info,0,1);
        search.Dock=DockStyle.Top;search.Height=34;search.BackColor=PanelColor;search.ForeColor=Color.White;search.BorderStyle=BorderStyle.FixedSingle;search.TextChanged+=delegate{Render();};body.Controls.Add(search,0,2);
        grid.Dock=DockStyle.Fill;grid.AutoScroll=true;grid.Padding=new Padding(0,6,12,6);grid.BackColor=Bg;grid.WrapContents=true;grid.FlowDirection=FlowDirection.LeftToRight;body.Controls.Add(grid,0,3);
        actions.Dock=DockStyle.Fill;actions.WrapContents=true;actions.AutoScroll=true;actions.Padding=new Padding(0,7,0,0);body.Controls.Add(actions,0,4);
        menu.SelectedIndexChanged+=delegate{search.Text="";Render();};menu.SelectedIndex=0;Shown+=delegate{CheckUpdates(false);};
    }
    bool checkingUpdates;
    void CheckUpdates(bool manual){
        if(checkingUpdates)return;checkingUpdates=true;
        ThreadPool.QueueUserWorkItem(delegate{
            string[] release=null;string error=null;try{release=UpdateService.Check();}catch(Exception ex){error=ex.Message;}
            if(IsDisposed||!IsHandleCreated)return;
            BeginInvoke((MethodInvoker)delegate{
                checkingUpdates=false;if(error!=null){if(manual)MessageBox.Show(error,"Atualizações");return;}if(release==null){if(manual)MessageBox.Show("Você já está na versão mais recente.","Atualizações");return;}
                if(MessageBox.Show("Versão "+release[0]+" disponível. Instalar agora e reiniciar? Seus jogos e configurações serão mantidos.","MultiVerse X",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                checkingUpdates=true;ThreadPool.QueueUserWorkItem(delegate{string failure=null;try{UpdateService.Prepare(release);}catch(Exception ex){failure=ex.Message;}if(IsDisposed||!IsHandleCreated)return;BeginInvoke((MethodInvoker)delegate{checkingUpdates=false;if(failure!=null)MessageBox.Show(failure,"Falha na atualização");else Close();});});
            });
        });
    }
    void TryPicture(PictureBox box,string file){try{string p=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets",file);if(File.Exists(p))box.Image=Image.FromFile(p);}catch{}}
    void ReadData(){try{if(File.Exists(dataPath)){using(var f=File.OpenRead(dataPath))library=(LibraryData)new XmlSerializer(typeof(LibraryData)).Deserialize(f);}}catch(Exception){MessageBox.Show("Não foi possível ler a biblioteca anterior. Os arquivos dos jogos não foram alterados.","MultiVerse X");}}
    bool SaveData(){try{Directory.CreateDirectory(Path.GetDirectoryName(dataPath));string temporary=dataPath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                using(var f=File.Create(temporary))new XmlSerializer(typeof(LibraryData)).Serialize(f,library);
                if(File.Exists(dataPath))File.Replace(temporary,dataPath,null);
                else File.Move(temporary,dataPath);
            }finally{if(File.Exists(temporary))File.Delete(temporary);}
            return true;}catch(Exception e){MessageBox.Show(e.Message,"Erro ao salvar");return false;}}
    Button MakeButton(string text,EventHandler handler){var b=new Button{Text=text,AutoSize=true,Height=40,MinimumSize=new Size(105,38),BackColor=Accent,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Padding=new Padding(8,3,8,3),Margin=new Padding(3)};b.FlatAppearance.BorderSize=0;if(handler!=null)b.Click+=handler;return b;}
    void Action(string text,EventHandler action){actions.Controls.Add(MakeButton(text,action));}
    void Clear(Control.ControlCollection controls){while(controls.Count>0)controls[0].Dispose();}
    string Current{get{return menu.SelectedItem as string??"Início";}}
    PlatformInfo Find(string n){return platforms.FirstOrDefault(p=>p.Name==n);}
    string Configured(PlatformInfo p){var c=library.Emulators.FirstOrDefault(x=>x.Platform==p.Name);return c==null?"":c.Executable;}
    bool Matches(string value){return string.IsNullOrWhiteSpace(search.Text)||value.IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0;}
    void Tile(string title,string subtitle,string status,EventHandler open,string buttonText="Abrir"){var card=new Panel{Width=225,Height=160,Margin=new Padding(7),BackColor=PanelColor};var h=new Label{Text=title,ForeColor=Color.White,Font=new Font("Segoe UI",14,FontStyle.Bold),Location=new Point(14,12),Size=new Size(197,48)};var d=new Label{Text=subtitle,ForeColor=Muted,Location=new Point(14,65),Size=new Size(197,32)};var s=new Label{Text=status,ForeColor=Color.FromArgb(92,197,255),Location=new Point(14,99),Size=new Size(197,23)};var b=MakeButton(buttonText,open);b.Enabled=open!=null;b.Location=new Point(14,121);b.Height=32;b.MinimumSize=new Size(88,30);b.AutoSize=false;card.Controls.AddRange(new Control[]{h,d,s,b});grid.Controls.Add(card);}
    void Render(){
        if(menu.SelectedIndex<0)return;Clear(grid.Controls);Clear(actions.Controls);Action("Verificar atualizações",delegate{CheckUpdates(true);});heading.Text=Current;var p=Find(Current);
        if(Current=="Catálogo de jogos"){
            info.Text="Explore jogos de PC por título ou gênero. Abra a página oficial para instalar.";
            string[][] catalog={
                new[]{"eFootball","Futebol","Steam"},new[]{"Warframe","Ação e RPG","Steam"},new[]{"Path of Exile","RPG de ação","Steam"},new[]{"War Thunder","Combate e veículos","Steam"},new[]{"Destiny 2","Tiro e ação","Steam"},new[]{"Delta Force","Tiro tático","Steam"},new[]{"Brawlhalla","Luta","Steam"},new[]{"World of Tanks Blitz","Combate e veículos","Steam"},new[]{"Dota 2","Estratégia competitiva","Steam"},new[]{"Once Human","Sobrevivência","Steam"},new[]{"The First Descendant","Ação e tiro","Steam"},new[]{"SuperTuxKart","Corrida","https://supertuxkart.net/Download"},new[]{"Xonotic","Tiro em primeira pessoa","https://xonotic.org/download/"},new[]{"Warzone 2100","Estratégia 3D","https://github.com/Warzone2100/warzone2100/releases"},new[]{"OpenRA","Estratégia","https://github.com/OpenRA/OpenRA/releases"}
            };
            foreach(var row in catalog){var item=row;if(!Matches(item[0]+" "+item[1]))continue;string url=item[2]=="Steam"?"https://store.steampowered.com/search/?term="+Uri.EscapeDataString(item[0]):item[2];Tile(item[0],item[1],item[2]=="Steam"?"Steam • gratuito para jogar":"Projeto gratuito",delegate{OpenUrl(url);});}
            Action(Ps5Highlights.MenuName,delegate{menu.SelectedItem=Ps5Highlights.MenuName;});Action("Minha biblioteca",delegate{menu.SelectedItem="Minha biblioteca";});Action("Adicionar jogo instalado",delegate{AddGame(Find("PC"));});return;
        }
        if(Current==Ps5Highlights.MenuName){
            RenderPs5Highlights();
            return;
        }
        if(Current==GitHubGames.MenuName){
            RenderGitHubGames();
            return;
        }
        if(Current=="Onde baixar jogos"){
            info.Text="Jogos completos gratuitos, projetos GitHub e fontes oficiais. Clique para baixar no site do autor.";
            string[][] sources={
                new[]{"Warzone 2100","PC • estratégia 3D","GitHub • gratuito","https://github.com/Warzone2100/warzone2100/releases"},
                new[]{"SuperTuxKart","PC • corrida 3D","GitHub • gratuito","https://github.com/supertuxkart/stk-code/releases"},
                new[]{"OpenRA","PC • estratégia em tempo real","GitHub • gratuito","https://github.com/OpenRA/OpenRA/releases"},
                new[]{"OpenTTD","PC • simulação e gestão","GitHub • gratuito","https://github.com/OpenTTD/OpenTTD/releases"},
                new[]{"Xonotic","PC • tiro em primeira pessoa","Site oficial • gratuito","https://xonotic.org/download/"},
                new[]{"0 A.D.","PC • estratégia histórica","Site oficial • gratuito","https://play0ad.com/download/win/"},
                new[]{"Bomba Patch","PS2 • futebol","Site do projeto • verificar versão","https://bombapatch.com.br/bombapatch/"},
                new[]{"Steam","PC • loja de jogos","Loja oficial","https://store.steampowered.com/"},
                new[]{"Epic Games Store","PC • loja de jogos","Loja oficial","https://store.epicgames.com/"},
                new[]{"Xbox para PC","PC • jogos e assinaturas","Serviço oficial","https://www.xbox.com/pt-BR/apps/xbox-app-for-pc"}
            };
            foreach(var src in sources){var s=src;if(Matches(s[0]+" "+s[1]+" "+s[2]))Tile(s[0],s[1],s[2],delegate{OpenUrl(s[3]);});}
            Action("PlayStation no GitHub",delegate{OpenGitHubGames(null);});Action("Adicionar jogo do PC",delegate{AddGame(Find("PC"));});Action("Minha biblioteca",delegate{menu.SelectedItem="Minha biblioteca";});return;
        }
        if(Current=="Início"){
            info.Text="Todos os universos. Uma só plataforma. Escolha um console.";
            if(string.IsNullOrWhiteSpace(search.Text)){var banner=new PictureBox{Width=710,Height=160,SizeMode=PictureBoxSizeMode.Zoom,Margin=new Padding(7)};TryPicture(banner,"hero.png");grid.Controls.Add(banner);grid.SetFlowBreak(banner,true);}
            foreach(var platform in platforms.Where(x=>Matches(x.Name)||Matches(x.Emulator))){var item=platform;Tile(item.Name,item.Emulator,item.Status,delegate{menu.SelectedItem=item.Name;});}
            Action(Ps5Highlights.MenuName,delegate{menu.SelectedItem=Ps5Highlights.MenuName;});Action("Catálogo de jogos",delegate{menu.SelectedItem="Catálogo de jogos";});Action("Onde baixar jogos",delegate{menu.SelectedItem="Onde baixar jogos";});Action("Minha biblioteca",delegate{menu.SelectedItem="Minha biblioteca";});return;
        }
        if(p!=null){if(p.Name=="PlayStation 5")Action(Ps5Highlights.MenuName,delegate{menu.SelectedItem=Ps5Highlights.MenuName;});if(PlayStationGames.IsSupported(p.Name))Action("Jogos no GitHub",delegate{OpenGitHubGames(p.Name=="PlayStation 4"?"PS4":"PS5");});info.Text=p.Emulator+" • "+p.Status+(File.Exists(EmulatorFor(p))?" • Configurado":"");Action("Site oficial",delegate{OpenUrl(p.Url);});if(p.Local&&p.Name!="PC"){if(p.Emulator!="Configuração manual")Action("Instalar emulador",delegate{InstallEmulator(p);});if(executableNames.ContainsKey(p.Emulator))Action("Localizar emulador",delegate{DetectEmulator(p);});Action("Configurar emulador",delegate{Configure(p);});if(p.Name!="PlayStation 4")Action("Abrir emulador",delegate{Launch(p,null);});}if(p.Local){Action("Adicionar jogo próprio",delegate{AddGame(p);});if(p.Name!="PC")Action("Importar pasta de jogos",delegate{ImportFolder(p);});}Action("Onde baixar jogos",delegate{menu.SelectedItem="Onde baixar jogos";});}
        else{info.Text="Jogos que você adicionou no seu computador.";}
        var games=library.Games.Where(g=>(p==null||g.Platform==p.Name)&&Matches(g.Name)).ToList();
        foreach(var game in games){var g=game;Tile(g.Name,g.Platform,GameStatus(g),delegate{Launch(Find(g.Platform),g);},"Jogar");grid.Controls[grid.Controls.Count-1].ContextMenuStrip=new ContextMenuStrip();grid.Controls[grid.Controls.Count-1].ContextMenuStrip.Items.Add("Gerenciar jogo",null,delegate{GameDetails(g);});}
        if(games.Count==0)grid.Controls.Add(new Label{Text="Nenhum jogo adicionado. A MultiVerse X não distribui jogos comerciais nem firmware.",ForeColor=Muted,AutoSize=true,MaximumSize=new Size(680,0),Margin=new Padding(14)});
    }
    string ps5Genre="Todos";
    bool ps5FreeOnly;

    void RenderPs5Highlights(){
        info.Text="PS5 • "+ps5Genre+(ps5FreeOnly?" • Gratuitos":" • Jogos pagos");
        Action(ps5FreeOnly?"Ver jogos pagos":"Ver gratuitos",delegate{ps5FreeOnly=!ps5FreeOnly;Render();});
        Action("Importar meu jogo de PS5",delegate{AddGame(Find("PlayStation 5"));});
        Action("Minha biblioteca",delegate{menu.SelectedItem="Minha biblioteca";});
        foreach(var genre in new[]{"Todos","Luta","Simulação","Futebol","Corrida","Ação e aventura","RPG","Plataforma"}){
            string selected=genre;
            Action(selected,delegate{ps5Genre=selected;Render();});
        }
        foreach(var entry in Ps5Highlights.Entries){
            var item=entry;
            if((ps5FreeOnly!=item.IsFree)||(ps5Genre!="Todos"&&ps5Genre!=item.Genre)||
               !Matches(item.Name+" "+item.Genre+" "+item.SearchAliases))continue;
            Tile(item.Name,"PS5 • "+item.Genre,item.IsFree?item.Access:"Edição paga",
                delegate{OpenUrl(item.Url);},item.IsFree?"Baixar grátis":"Ver na loja");
            if(!item.IsFree){
                var gameMenu=new ContextMenuStrip();
                gameMenu.Items.Add("Importar minha cópia",null,delegate{AddGame(Find("PlayStation 5"),item.Name);});
                grid.Controls[grid.Controls.Count-1].ContextMenuStrip=gameMenu;
            }
        }
        if(grid.Controls.Count==0)
            grid.Controls.Add(new Label{Text="Nenhum jogo nesta busca.",ForeColor=Muted,AutoSize=true,Margin=new Padding(14)});
    }

    void OpenGitHubGames(string platform){
        menu.SelectedItem=GitHubGames.MenuName;
        search.Text=platform??"";
    }

    bool downloadingDoom;
    void RenderGitHubGames(){
        info.Text="Downloads dos autores. Confira os requisitos de cada jogo para usar no emulador.";
        Action("Todos",delegate{search.Text="";});
        Action("PS5",delegate{search.Text="PS5";});
        Action("PS4",delegate{search.Text="PS4";});
        Action("Minha biblioteca",delegate{menu.SelectedItem="Minha biblioteca";});

        foreach(var entry in GitHubGames.Entries){
            var item=entry;
            if(!Matches(item.Name+" "+item.Platform+" "+item.Version))continue;
            string subtitle=item.Platform+" • "+item.Version;
            if(item.Repository!=GitHubGames.DoomRepository){
                Tile(item.Name,subtitle,"Requer verificação no emulador",delegate{OpenUrl(item.ReleasePage);},"Ver no GitHub");
                continue;
            }

            var installed=library.Games.FirstOrDefault(g=>g.Platform=="PlayStation 5"&&
                string.Equals(g.Path,GitHubGames.DoomPath,StringComparison.OrdinalIgnoreCase)&&File.Exists(g.Path));
            if(installed!=null){
                Tile(item.Name,subtitle,"Demo • suporte experimental",delegate{Launch(Find(installed.Platform),installed);},"Jogar");
            }else if(downloadingDoom){
                Tile(item.Name,subtitle,"Baixando do GitHub…",null,"Aguarde");
            }else{
                Tile(item.Name,subtitle,"Demo • suporte experimental",delegate{DownloadDoomDemo();},"Baixar demo");
            }
            var doomMenu=new ContextMenuStrip();
            doomMenu.Items.Add("Abrir página do autor",null,delegate{OpenUrl(item.ReleasePage);});
            grid.Controls[grid.Controls.Count-1].ContextMenuStrip=doomMenu;
        }
    }

    void DownloadDoomDemo(){
        if(downloadingDoom)return;
        downloadingDoom=true;
        Render();
        ThreadPool.QueueUserWorkItem(delegate{
            string path=null,error=null;
            try{path=GitHubGames.InstallDoomDemo();}
            catch(Exception ex){error=ex.Message;}
            if(IsDisposed||!IsHandleCreated)return;
            BeginInvoke((MethodInvoker)delegate{
                downloadingDoom=false;
                if(error!=null){
                    Render();
                    MessageBox.Show(error,"DOOM para PS5");
                    return;
                }
                if(!library.Games.Any(g=>g.Platform=="PlayStation 5"&&string.Equals(g.Path,path,StringComparison.OrdinalIgnoreCase))){
                    var game=new Game{Name="DOOM (demo)",Platform="PlayStation 5",Path=path};
                    library.Games.Add(game);
                    if(!SaveData())library.Games.Remove(game);
                }
                Render();
            });
        });
    }

    void OpenUrl(string url){try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(Exception e){MessageBox.Show(e.Message,"Não foi possível abrir o site");}}
    void ImportFolder(PlatformInfo p){
        using(var picker=new FolderBrowserDialog{Description="Escolha a pasta de jogos obtidos legalmente",ShowNewFolderButton=false}){
            if(picker.ShowDialog()!=DialogResult.OK)return;
            try{var allowed=new HashSet<string>(new[]{".iso",".chd",".cue",".pbp",".elf",".gcm",".wbfs",".rvz",".wud",".wux",".rpx",".n64",".z64",".v64",".xex",".xci",".nsp"},StringComparer.OrdinalIgnoreCase);var existing=new HashSet<string>(library.Games.Where(x=>x.Platform==p.Name).Select(x=>x.Path),StringComparer.OrdinalIgnoreCase);var files=PlayStationGames.IsSupported(p.Name)?PlayStationGames.FindFiles(p.Name,picker.SelectedPath):Directory.GetFiles(picker.SelectedPath).Where(f=>allowed.Contains(Path.GetExtension(f)));var candidates=files.Where(f=>!existing.Contains(f)).ToList();if(candidates.Count==0){MessageBox.Show("Não encontrei novos arquivos compatíveis nessa pasta.",p.Name);return;}
                if(MessageBox.Show("Adicionar "+candidates.Count+" arquivo(s) à biblioteca de "+p.Name+"? Os arquivos originais não serão movidos.",p.Name,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                var imported=candidates.Select(f=>new Game{Name=PlayStationGames.GameName(p.Name,f),Platform=p.Name,Path=f}).ToList();
                library.Games.AddRange(imported);
                if(!SaveData())library.Games.RemoveRange(library.Games.Count-imported.Count,imported.Count);
                Render();
            }catch(Exception e){MessageBox.Show("Não foi possível importar a pasta: "+e.Message,p.Name);}
        }
    }
    void InstallEmulator(PlatformInfo p){
        if(PlayStationGames.IsSupported(p.Name)){InstallPlayStation(p);return;}
        string id;if(!packages.TryGetValue(p.Emulator,out id)){MessageBox.Show("Este emulador precisa ser baixado pelo site oficial. Depois de instalar ou extrair, use Localizar emulador ou Configurar emulador.",p.Emulator);OpenUrl(p.Url);return;}
        string winget=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft","WindowsApps","winget.exe");
        if(!File.Exists(winget)){MessageBox.Show("O Windows Package Manager não está disponível. Abrirei o site oficial do emulador.",p.Emulator);OpenUrl(p.Url);return;}
        if(MessageBox.Show("Instalar "+p.Emulator+" pelo Windows Package Manager?\n\nO Windows exibirá os avisos e solicitações de instalação. Nenhum jogo ou BIOS será baixado.","Instalar emulador",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        try{Process.Start(new ProcessStartInfo(winget,"install --id "+id+" --exact --source winget --interactive"){UseShellExecute=true});MessageBox.Show("Quando a instalação terminar, volte aqui e clique em Localizar emulador. Se não for encontrado, use Configurar emulador.",p.Emulator);}catch(Exception e){MessageBox.Show("Não foi possível iniciar o instalador: "+e.Message,p.Emulator);OpenUrl(p.Url);}
    }
    void DetectEmulator(PlatformInfo p){
        string[] names;if(!executableNames.TryGetValue(p.Emulator,out names))return;
        var folders=new List<string>();string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        foreach(string root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Path.Combine(local,"Programs"),Path.Combine(local,"Microsoft","WinGet","Packages")}){
            if(string.IsNullOrWhiteSpace(root)||!Directory.Exists(root))continue;
            try{foreach(var d in Directory.GetDirectories(root)){string n=Path.GetFileName(d);if(n.IndexOf(p.Emulator,StringComparison.OrdinalIgnoreCase)>=0)folders.Add(d);}}catch{}
        }
        var matches=new List<string>();foreach(string d in folders)try{foreach(string n in names)matches.AddRange(Directory.GetFiles(d,n,SearchOption.AllDirectories));}catch{}
        matches=matches.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if(matches.Count!=1){MessageBox.Show(matches.Count==0?"Não encontrei o emulador nos locais comuns. Escolha o executável manualmente.":"Encontrei mais de uma instalação. Escolha qual deseja utilizar.",p.Emulator);Configure(p);return;}
        if(MessageBox.Show("Usar este executável?\n\n"+matches[0],p.Emulator,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        StoreConfig(p,matches[0]);Render();
    }
    void StoreConfig(PlatformInfo p,string executable){var c=library.Emulators.FirstOrDefault(x=>x.Platform==p.Name);if(c==null){c=new Config{Platform=p.Name};library.Emulators.Add(c);}c.Executable=executable;SaveData();}
    void Configure(PlatformInfo p){using(var picker=new OpenFileDialog{Filter="Aplicativo Windows (*.exe)|*.exe",Title="Selecione o executável oficial de "+p.Emulator,CheckFileExists=true}){if(picker.ShowDialog()!=DialogResult.OK)return;
        if(PlayStationGames.IsSupported(p.Name)&&!PlayStationGames.IsEmulator(p.Name,picker.FileName)){
            MessageBox.Show("Selecione "+PlayStationGames.ExecutableName(p.Name)+".",p.Name);return;
        }
        StoreConfig(p,picker.FileName);Render();MessageBox.Show("Emulador configurado. A instalação e os requisitos do emulador são independentes da MultiVerse X.",p.Name);}}
    void AddGame(PlatformInfo p,string catalogTitle=null){
        string filter="Arquivos de jogos|*.iso;*.chd;*.cue;*.bin;*.pbp;*.elf;*.gcm;*.wbfs;*.rvz;*.wud;*.wux;*.rpx;*.n64;*.z64;*.v64;*.xex;*.xci;*.nsp|Todos os arquivos|*.*";
        if(p.Name=="PC")filter="Jogo instalado (*.exe)|*.exe";
        else if(p.Name=="PlayStation 4")filter="Jogo de PS4 (eboot.bin ou ELF)|eboot.bin;*.elf";
        else if(p.Name=="PlayStation 5")filter="Jogo de PS5 (eboot.bin)|eboot.bin";

        using(var picker=new OpenFileDialog{Filter=filter,Title="Selecione um jogo obtido legalmente",CheckFileExists=true}){
            if(picker.ShowDialog()!=DialogResult.OK)return;
            if(PlayStationGames.IsSupported(p.Name)&&!PlayStationGames.IsGame(p.Name,picker.FileName)){
                MessageBox.Show("Selecione o eboot.bin na pasta do jogo.",p.Name);return;
            }
            if(library.Games.Any(x=>x.Platform==p.Name&&string.Equals(x.Path,picker.FileName,StringComparison.OrdinalIgnoreCase))){
                MessageBox.Show("Esse arquivo já está na biblioteca.");return;
            }
            var game=new Game{Name=catalogTitle??PlayStationGames.GameName(p.Name,picker.FileName),Platform=p.Name,Path=picker.FileName};
            library.Games.Add(game);
            if(!SaveData())library.Games.Remove(game);
            Render();
        }
    }
    void GameDetails(Game g){var result=MessageBox.Show("Abrir "+g.Name+"?\n\nSim: iniciar jogo/emulador.\nNão: remover da biblioteca (o arquivo original não será apagado).\nCancelar: voltar.",g.Name,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);if(result==DialogResult.Yes)Launch(Find(g.Platform),g);if(result==DialogResult.No&&MessageBox.Show("Remover somente o atalho da biblioteca?",g.Name,MessageBoxButtons.YesNo)==DialogResult.Yes){library.Games.Remove(g);SaveData();Render();}}
    internal static string GameArguments(PlatformInfo platform,string path){
        return platform.Args.Replace("{file}","\""+path+"\"");
    }
    string GameStatus(Game game){
        if(!File.Exists(game.Path))return "Arquivo não localizado";
        if(!PlayStationGames.IsSupported(game.Platform))return "Pronto para abrir";
        if(!PlayStationGames.IsGame(game.Platform,game.Path))return "Adicione o eboot.bin";
        return File.Exists(EmulatorFor(Find(game.Platform)))?"Abrir no emulador":"Emulador pendente";
    }

    string EmulatorFor(PlatformInfo p){
        string configured=Configured(p);
        if(!PlayStationGames.IsSupported(p.Name))return configured;
        if(PlayStationGames.IsEmulator(p.Name,configured)&&File.Exists(configured))return configured;
        return PlayStationGames.InstalledEmulator(p.Name);
    }

    readonly HashSet<string> installingPlayStation=new HashSet<string>();
    void InstallPlayStation(PlatformInfo p){
        if(!installingPlayStation.Add(p.Name))return;
        info.Text="Baixando "+p.Emulator+" do GitHub oficial…";
        ThreadPool.QueueUserWorkItem(delegate{
            string error=null;
            try{PlayStationGames.Install(p.Name);}
            catch(Exception ex){error=ex.Message;}
            if(IsDisposed||!IsHandleCreated)return;
            BeginInvoke((MethodInvoker)delegate{
                installingPlayStation.Remove(p.Name);
                Render();
                if(error!=null){
                    MessageBox.Show("Falha ao instalar "+p.Emulator+": "+error,p.Name);
                    return;
                }
                MessageBox.Show(p.Emulator+" instalado. Adicione o jogo e clique em Jogar.",p.Name);
            });
        });
    }

    void Launch(PlatformInfo p,Game g){
        if(p==null)return;
        if(g!=null&&!File.Exists(g.Path)){MessageBox.Show("Arquivo não encontrado. Verifique o caminho do jogo.");return;}
        try{
            if(g!=null&&PlayStationGames.IsSupported(p.Name)&&!PlayStationGames.IsGame(p.Name,g.Path)){
                MessageBox.Show("Adicione o eboot.bin na pasta do jogo. Para PS4 você também pode selecionar um ELF compatível.",p.Name);return;
            }
            string exe=p.Name=="PC"&&g!=null?g.Path:EmulatorFor(p);
            if(string.IsNullOrEmpty(exe)||!File.Exists(exe)){
                MessageBox.Show("Use Instalar emulador ou Configurar emulador antes de jogar.",p.Name);return;
            }
            if(!string.Equals(Path.GetExtension(exe),".exe",StringComparison.OrdinalIgnoreCase)){
                MessageBox.Show("Selecione um aplicativo .exe válido.");return;
            }
            string args="";
            if(g!=null&&p.Name!="PC"){
                if(string.IsNullOrEmpty(p.Args))MessageBox.Show("O emulador será aberto. Selecione o jogo manualmente nele.",p.Name);
                else args=GameArguments(p,g.Path);
            }
            using(Process.Start(new ProcessStartInfo(exe,args){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false})) {}
        }catch(Exception e){MessageBox.Show("Não foi possível iniciar: "+e.Message,p.Name);}
    }
}

static class PlayStationGames {
    const string Ps4 = "PlayStation 4";
    const string Ps5 = "PlayStation 5";

    public static bool IsSupported(string platform){return platform==Ps4||platform==Ps5;}

    public static string ExecutableName(string platform){
        return platform==Ps4?"shadPS4.exe":"SharpEmu.exe";
    }

    public static bool IsEmulator(string platform,string path){
        return string.Equals(Path.GetFileName(path),ExecutableName(platform),StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsGame(string platform,string path){
        return string.Equals(Path.GetFileName(path),"eboot.bin",StringComparison.OrdinalIgnoreCase)
            || (platform==Ps4&&string.Equals(Path.GetExtension(path),".elf",StringComparison.OrdinalIgnoreCase));
    }

    public static string GameName(string platform,string path){
        if(IsSupported(platform)&&string.Equals(Path.GetFileName(path),"eboot.bin",StringComparison.OrdinalIgnoreCase))
            return Path.GetFileName(Path.GetDirectoryName(path));
        return Path.GetFileNameWithoutExtension(path);
    }

    public static IEnumerable<string> FindFiles(string platform,string root){
        var folders=new Stack<string>();
        folders.Push(root);
        while(folders.Count>0){
            string folder=folders.Pop();
            string[] files;
            try{
                files=Directory.GetFiles(folder);
                foreach(string child in Directory.GetDirectories(folder)){
                    if((File.GetAttributes(child)&FileAttributes.ReparsePoint)==0)folders.Push(child);
                }
            }catch(IOException){continue;}
            catch(UnauthorizedAccessException){continue;}

            string boot=files.FirstOrDefault(file=>string.Equals(Path.GetFileName(file),"eboot.bin",StringComparison.OrdinalIgnoreCase));
            if(boot!=null){
                yield return boot;
                continue;
            }
            foreach(string file in files.Where(file=>IsGame(platform,file)))yield return file;
        }
    }

    static string InstallFolder(string platform){
        string version=platform==Ps4?"shadPS4-0.21.0":"SharpEmu-0.0.8-release.2";
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MultiVerseX","emulators",version);
    }

    public static string InstalledEmulator(string platform){
        string folder=InstallFolder(platform);
        if(!Directory.Exists(folder))return null;
        return Directory.GetFiles(folder,ExecutableName(platform),SearchOption.AllDirectories).SingleOrDefault();
    }

    static string PowerShellLiteral(string value){return "'"+value.Replace("'","''")+"'";}

    public static void Install(string platform){
        if(!IsSupported(platform))throw new ArgumentException("Console inválido.", "platform");
        if(!Environment.Is64BitOperatingSystem)throw new InvalidOperationException("É necessário Windows de 64 bits.");
        if(File.Exists(InstalledEmulator(platform)))return;

        string repository=platform==Ps4?"shadps4-emu/shadPS4":"sharpemu/sharpemu";
        string tag=platform==Ps4?"v.0.21.0":"v0.0.8-release.2";
        string file=platform==Ps4?"shadps4-win64-sdl-0.21.0.zip":"sharpemu-0.0.8-release.2-win-x64.zip";
        string releaseUrl="https://api.github.com/repos/"+repository+"/releases/tags/"+tag;
        string archiveUrl="https://github.com/"+repository+"/releases/download/"+tag+"/"+file;
        string script=
            "$metadata="+PowerShellLiteral(releaseUrl)+"\n"+
            "$archive="+PowerShellLiteral(archiveUrl)+"\n"+
            "$archiveName="+PowerShellLiteral(file)+"\n"+
            "$expectedExe="+PowerShellLiteral(ExecutableName(platform))+"\n"+
            "$target="+PowerShellLiteral(InstallFolder(platform))+"\n"+
            @"$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
$parent=[IO.Path]::GetDirectoryName($target)
[IO.Directory]::CreateDirectory($parent) | Out-Null
$stage=Join-Path $parent ([Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage) | Out-Null
try {
    $release=Invoke-RestMethod -Uri $metadata -UserAgent 'MultiVerseX/0.6' -TimeoutSec 45
    $matchesFound=@($release.assets | Where-Object { $_.name -ceq $archiveName })
    if($matchesFound.Count -ne 1 -or $matchesFound[0].browser_download_url -cne $archive -or
       $matchesFound[0].digest -notmatch '^sha256:[0-9a-f]{64}$'){throw 'Arquivo ou SHA-256 ausente na publicação oficial.'}
    $asset=$matchesFound[0]
    $zip=Join-Path $stage 'download.zip'
    Invoke-WebRequest -UseBasicParsing -Uri $archive -OutFile $zip -TimeoutSec 180
    if((Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash -ine $asset.digest.Substring(7)){
        throw 'A integridade do download nao confere.'
    }
    $expanded=Join-Path $stage 'emulador'
    Expand-Archive -LiteralPath $zip -DestinationPath $expanded
    if(@(Get-ChildItem -LiteralPath $expanded -Recurse -File -Filter $expectedExe).Count -ne 1){
        throw 'Executavel esperado ausente ou duplicado.'
    }
    try {[IO.Directory]::Move($expanded,$target)}
    catch [IO.IOException] {
        if(@(Get-ChildItem -LiteralPath $target -Recurse -File -Filter $expectedExe).Count -ne 1){throw}
    }
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
} finally {
    Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
}";
        string encoded=Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));
        string powershell=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"System32","WindowsPowerShell","v1.0","powershell.exe");
        var command=new ProcessStartInfo(powershell,"-NoProfile -NonInteractive -EncodedCommand "+encoded){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true
        };
        using(var process=Process.Start(command)){
            string error=process.StandardError.ReadToEnd().Trim();
            process.WaitForExit();
            if(process.ExitCode!=0||!File.Exists(InstalledEmulator(platform))){
                // Windows PowerShell can return a structured CLIXML stream on redirected stderr.
                throw new IOException(string.IsNullOrEmpty(error)||error.StartsWith("#< CLIXML")
                    ?"Confira a conexão ou tente baixar pelo botão Site oficial.":error);
            }
        }
    }

    public static void InstallBoth(){
        var errors=new List<string>();
        foreach(string platform in new[]{Ps4,Ps5}){
            try{Install(platform);}
            catch(Exception ex){errors.Add(platform+": "+ex.Message);}
        }
        if(errors.Count>0)MessageBox.Show(string.Join("\n\n",errors),"Download dos emuladores");
    }
}


static class GitHubGames {
    public const string MenuName="PlayStation no GitHub";
    public const string DoomRepository="https://github.com/lowbit/ps5-doom";
    const string DoomAsset=DoomRepository+"/releases/download/v1.1.1/PPSA99666.zip";
    const string DoomSha256="4d8e5b785b61696fbf1988c2d0d87c5c977734ff60b1ce11cc49134b0e711b5f";
    static readonly string GamesRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MultiVerseX","games");
    static readonly string DoomFolder=Path.Combine(GamesRoot,"doom-ps5-v1.1.1");
    public static readonly string DoomPath=Path.Combine(DoomFolder,"PPSA99666","eboot.bin");

    public sealed class Entry {
        public readonly string Name,Platform,Version,Repository;
        public Entry(string name,string platform,string version,string repository){
            Name=name;Platform=platform;Version=version;Repository=repository;
        }
        public string ReleasePage{get{return Repository+"/releases";}}
    }

    public static readonly Entry[] Entries={
        new Entry("Lantern Miner","PS5","v0.11.0-beta","https://github.com/RedHotBallBag/lantern-miner-ps5"),
        new Entry("ProjectCadence","PS5","v3.0.0","https://github.com/actuallyssstaris/ProjectCadence"),
        new Entry("ClanBomber","PS5","v2.0","https://github.com/GUMMIBRI/ClanBomber-PS5"),
        new Entry("Pulse","PS5","v01.000.001","https://github.com/shwan-ps5/pulse"),
        new Entry("PSteroid5","PS5","v01.004.002","https://github.com/futurepr0n/PSteroid5"),
        new Entry("Apotris","PS5","v1.0.0","https://github.com/darkxex/Apotris-PS5"),
        new Entry("Quake3e","PS5","v1.4.0","https://github.com/griches/PS5_Quake3e"),
        new Entry("Doom 3 BFG","PS5","v1.0","https://github.com/griches/PS5_Doom3"),
        new Entry("Syobon Action","PS5","v01.001.000","https://github.com/kvaps/syobon-action-ps5"),
        new Entry("SuperTuxKart","PS5","v00.001.000","https://github.com/Marice/stk-ps5"),
        new Entry("XashPS5","PS5","v1.3","https://github.com/GordonProsperoMan/xash3d-ps5"),
        new Entry("OpenRCT2","PS5","v1.0.0","https://github.com/lowbit/ps5-openrct2"),
        new Entry("DOOM","PS5","v1.1.1","https://github.com/lowbit/ps5-doom"),
        new Entry("OpenMW","PS5","v1.0.1","https://github.com/mshivam019/morrowind-ps5"),
        new Entry("vkQuake","PS5","v1.0","https://github.com/mihawk-99/PS5_vkQuake"),
        new Entry("SuperTuxKart","PS4","v0.11.0","https://github.com/shitastical/supertuxkart-ps4"),
        new Entry("Yamagi Quake II","PS4","v8.70-r1","https://github.com/ps4-homebrew-dev/yquake2"),
        new Entry("PsyDoom","PS4","v0.02-ps4-test","https://github.com/NichlasEk/PsyDoom-PS4"),
        new Entry("Serious Sam RADV","PS4","v1.0.0","https://github.com/JarnoVos/SeriousSamPS4-RADV"),
        new Entry("Doom 3","PS4","v0.18.0","https://github.com/NichlasEk/Doom3-Ps4"),
        new Entry("Clone Hero PS4","PS4","v1.63","https://github.com/rieuxmin/Clone-Hero-PS4"),
        new Entry("MundoCraft","PS4","v0.3.20-beta1","https://github.com/giruai/mundocraft-ps4"),
        new Entry("Descent","PS4","v0.07","https://github.com/NichlasEk/Descent-PS4"),
        new Entry("Fallout 2 CE","PS4","build-20","https://github.com/jaca772/fallout2-ce-ps4"),
        new Entry("ioquake3","PS4","v1.8","https://github.com/Mayo1970/ioQuake3-PS4"),
        new Entry("Freedoom","PS4","v1.5","https://github.com/gen04177/freedoom-ps4"),
        new Entry("DevilutionX","PS4","v1.5.5","https://github.com/diasurgical/DevilutionX"),
        new Entry("Relic Hunters Zero","PS4","v1.0.0","https://github.com/MDashK/Relic-Hunters-Zero-PS4"),
    };

    public static string InstallDoomDemo(){
        if(File.Exists(DoomPath))return DoomPath;
        string stage=Path.Combine(GamesRoot,Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try{
            string archive=Path.Combine(stage,"DOOM.zip");
            string expanded=Path.Combine(stage,"expanded");
            ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
            using(var web=new WebClient())web.DownloadFile(DoomAsset,archive);
            string digest;
            using(var sha=SHA256.Create())
            using(var data=File.OpenRead(archive))
                digest=BitConverter.ToString(sha.ComputeHash(data)).Replace("-","");
            if(!string.Equals(digest,DoomSha256,StringComparison.OrdinalIgnoreCase))
                throw new IOException("O arquivo do DOOM não corresponde à publicação do autor.");

            string script="$ErrorActionPreference='Stop'; Expand-Archive -LiteralPath '"+
                archive.Replace("'","''")+"' -DestinationPath '"+expanded.Replace("'","''")+"'";
            string encoded=Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));
            string powershell=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                "System32","WindowsPowerShell","v1.0","powershell.exe");
            using(var process=Process.Start(new ProcessStartInfo(powershell,"-NoProfile -NonInteractive -EncodedCommand "+encoded){
                UseShellExecute=false,CreateNoWindow=true
            })){
                process.WaitForExit();
                if(process.ExitCode!=0||!File.Exists(Path.Combine(expanded,"PPSA99666","eboot.bin")))
                    throw new IOException("Não foi possível extrair a demo de DOOM.");
            }
            try{Directory.Move(expanded,DoomFolder);}
            catch(IOException){if(!File.Exists(DoomPath))throw;}
            return DoomPath;
        }finally{Directory.Delete(stage,true);}
    }
}


static class Ps5Highlights {
    public const string MenuName="Destaques de PS5";

    public sealed class Entry {
        public readonly string Name,Genre,Url,SearchAliases,Access;
        public bool IsFree{get{return !string.IsNullOrEmpty(Access);}}
        public Entry(string name,string genre,string url,string searchAliases="",string access=""){
            Name=name;Genre=genre;Url=url;SearchAliases=searchAliases;Access=access;
        }
    }

    const string PlayStation="https://www.playstation.com/pt-br/games/";
    public static readonly Entry[] Entries={
        new Entry("Grand Theft Auto VI","Ação e aventura",PlayStation+"grand-theft-auto-vi/","GTA VI GTA 6"),
        new Entry("Ghost of Yōtei","Ação e aventura",PlayStation+"ghost-of-yotei/","Ghost of Yotei"),
        new Entry("Death Stranding 2: On the Beach","Ação e aventura",PlayStation+"death-stranding-2-on-the-beach/"),
        new Entry("God of War Ragnarök","Ação e aventura",PlayStation+"god-of-war-ragnarok/"),
        new Entry("Marvel’s Spider-Man 2","Ação e aventura",PlayStation+"marvels-spider-man-2/"),
        new Entry("The Last of Us Parte I","Ação e aventura",PlayStation+"the-last-of-us-part-i/"),
        new Entry("Resident Evil 4 Remake","Ação e aventura",PlayStation+"resident-evil-4-remake/"),
        new Entry("Cyberpunk 2077","RPG",PlayStation+"cyberpunk-2077/"),
        new Entry("Elden Ring","RPG",PlayStation+"elden-ring/"),
        new Entry("Clair Obscur: Expedition 33","RPG",PlayStation+"clair-obscur--expedition-33/"),
        new Entry("Astro Bot","Plataforma",PlayStation+"astro-bot/"),
        new Entry("Tekken 8","Luta",PlayStation+"tekken-8/"),
        new Entry("Street Fighter 6","Luta",PlayStation+"street-fighter-6/"),
        new Entry("Mortal Kombat 1","Luta",PlayStation+"mortal-kombat-1/"),
        new Entry("EA Sports UFC 6","Luta",PlayStation+"ea-sports-ufc/"),
        new Entry("WWE 2K26","Luta",PlayStation+"wwe-2k/"),
        new Entry("Forza Horizon 5","Corrida",PlayStation+"forza-horizon-5/"),
        new Entry("Gran Turismo 7","Simulação",PlayStation+"gran-turismo-7/"),
        new Entry("Microsoft Flight Simulator 2024","Simulação",PlayStation+"microsoft-flight-simulator-2024/"),
        new Entry("Farming Simulator 25","Simulação",PlayStation+"farming-simulator-25/"),
        new Entry("F1 25","Simulação",PlayStation+"f1/","Temporada 2026"),
        new Entry("NBA 2K27","Simulação",PlayStation+"nba-2k/"),
        new Entry("EA Sports FC 27","Futebol",PlayStation+"ea-sports-fc/"),
        new Entry("EA Sports FC 26","Futebol","https://store.playstation.com/pt-br/concept/10011898/","FIFA 26"),
        new Entry("eFootball","Futebol",PlayStation+"efootball/",access:"Gratuito para baixar"),
        new Entry("UFL","Futebol","https://store.playstation.com/pt-br/product/EP7449-PPSA21422_00-0178621419327299",access:"Gratuito para baixar"),
        new Entry("2XKO","Luta","https://store.playstation.com/pt-br/concept/10005841/",access:"Gratuito para baixar"),
        new Entry("Granblue Fantasy Versus: Rising","Luta","https://store.playstation.com/pt-br/product/UP5460-PPSA16602_00-GBVSRFREE0000001",access:"Edição grátis limitada"),
        new Entry("My First Gran Turismo","Simulação",PlayStation+"gran-turismo-7/my-first-gran-turismo/",access:"Experiência gratuita"),
        new Entry("Trackmania","Simulação","https://store.playstation.com/pt-br/product/UP0001-PPSA02194_00-GAME000000000000",access:"Acesso inicial grátis"),
        new Entry("Asphalt Legends","Corrida",PlayStation+"asphalt-legends/",access:"Corrida arcade gratuita")
    };
}
