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
    [STAThread] static void Main(string[] args){if(args.Length==2&&args[0]=="--apply-update"){int pid;if(int.TryParse(args[1],out pid))UpdateService.Apply(pid);return;}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new MainForm());}
}
static class UpdateService {
    public const string CurrentVersion="0.5";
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
        new PlatformInfo("PlayStation 4","shadPS4","https://github.com/shadps4-emu/shadPS4","","Experimental • abertura manual",true),
        new PlatformInfo("PlayStation 5","SharpEmu","https://github.com/SharpEmu/SharpEmu","","Experimental • abertura manual",true),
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
        menu.Dock=DockStyle.Fill;menu.BorderStyle=BorderStyle.None;menu.BackColor=sidebar.BackColor;menu.ForeColor=Color.White;menu.Font=new Font("Segoe UI",11);menu.IntegralHeight=false;menu.Items.Add("Início");menu.Items.Add("Catálogo de jogos");menu.Items.Add("Onde baixar jogos");foreach(var p in platforms)menu.Items.Add(p.Name);menu.Items.Add("Minha biblioteca");sidebar.Controls.Add(menu,0,1);sidebar.Controls.Add(new Label{Text="VERSÃO "+UpdateService.CurrentVersion+" • WINDOWS",ForeColor=Muted,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter},0,2);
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
    bool SaveData(){try{Directory.CreateDirectory(Path.GetDirectoryName(dataPath));using(var f=File.Create(dataPath))new XmlSerializer(typeof(LibraryData)).Serialize(f,library);return true;}catch(Exception e){MessageBox.Show(e.Message,"Erro ao salvar");return false;}}
    Button MakeButton(string text,EventHandler handler){var b=new Button{Text=text,AutoSize=true,Height=40,MinimumSize=new Size(105,38),BackColor=Accent,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Padding=new Padding(8,3,8,3),Margin=new Padding(3)};b.FlatAppearance.BorderSize=0;b.Click+=handler;return b;}
    void Action(string text,EventHandler action){actions.Controls.Add(MakeButton(text,action));}
    void Clear(Control.ControlCollection controls){while(controls.Count>0)controls[0].Dispose();}
    string Current{get{return menu.SelectedItem as string??"Início";}}
    PlatformInfo Find(string n){return platforms.FirstOrDefault(p=>p.Name==n);}
    string Configured(PlatformInfo p){var c=library.Emulators.FirstOrDefault(x=>x.Platform==p.Name);return c==null?"":c.Executable;}
    bool Matches(string value){return string.IsNullOrWhiteSpace(search.Text)||value.IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0;}
    void Tile(string title,string subtitle,string status,EventHandler open){var card=new Panel{Width=225,Height=160,Margin=new Padding(7),BackColor=PanelColor};var h=new Label{Text=title,ForeColor=Color.White,Font=new Font("Segoe UI",14,FontStyle.Bold),Location=new Point(14,12),Size=new Size(197,48)};var d=new Label{Text=subtitle,ForeColor=Muted,Location=new Point(14,65),Size=new Size(197,32)};var s=new Label{Text=status,ForeColor=Color.FromArgb(92,197,255),Location=new Point(14,99),Size=new Size(197,23)};var b=MakeButton("Abrir",open);b.Location=new Point(14,121);b.Height=32;b.MinimumSize=new Size(88,30);b.AutoSize=false;card.Controls.AddRange(new Control[]{h,d,s,b});grid.Controls.Add(card);}
    void Render(){
        if(menu.SelectedIndex<0)return;Clear(grid.Controls);Clear(actions.Controls);Action("Verificar atualizações",delegate{CheckUpdates(true);});heading.Text=Current;var p=Find(Current);
        if(Current=="Catálogo de jogos"){
            info.Text="Explore jogos de PC por título ou gênero. Abra a página oficial para instalar.";
            string[][] catalog={
                new[]{"eFootball","Futebol","Steam"},new[]{"Warframe","Ação e RPG","Steam"},new[]{"Path of Exile","RPG de ação","Steam"},new[]{"War Thunder","Combate e veículos","Steam"},new[]{"Destiny 2","Tiro e ação","Steam"},new[]{"Delta Force","Tiro tático","Steam"},new[]{"Brawlhalla","Luta","Steam"},new[]{"World of Tanks Blitz","Combate e veículos","Steam"},new[]{"Dota 2","Estratégia competitiva","Steam"},new[]{"Once Human","Sobrevivência","Steam"},new[]{"The First Descendant","Ação e tiro","Steam"},new[]{"SuperTuxKart","Corrida","https://supertuxkart.net/Download"},new[]{"Xonotic","Tiro em primeira pessoa","https://xonotic.org/download/"},new[]{"Warzone 2100","Estratégia 3D","https://github.com/Warzone2100/warzone2100/releases"},new[]{"OpenRA","Estratégia","https://github.com/OpenRA/OpenRA/releases"}
            };
            foreach(var row in catalog){var item=row;if(!Matches(item[0]+" "+item[1]))continue;string url=item[2]=="Steam"?"https://store.steampowered.com/search/?term="+Uri.EscapeDataString(item[0]):item[2];Tile(item[0],item[1],item[2]=="Steam"?"Steam • gratuito para jogar":"Projeto gratuito",delegate{OpenUrl(url);});}
            Action("Minha biblioteca",delegate{menu.SelectedItem="Minha biblioteca";});Action("Adicionar jogo instalado",delegate{AddGame(Find("PC"));});return;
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
            Action("Adicionar jogo do PC",delegate{AddGame(Find("PC"));});Action("Minha biblioteca",delegate{menu.SelectedItem="Minha biblioteca";});return;
        }
        if(Current=="Início"){
            info.Text="Todos os universos. Uma só plataforma. Escolha um console.";
            if(string.IsNullOrWhiteSpace(search.Text)){var banner=new PictureBox{Width=710,Height=160,SizeMode=PictureBoxSizeMode.Zoom,Margin=new Padding(7)};TryPicture(banner,"hero.png");grid.Controls.Add(banner);grid.SetFlowBreak(banner,true);}
            foreach(var platform in platforms.Where(x=>Matches(x.Name)||Matches(x.Emulator))){var item=platform;Tile(item.Name,item.Emulator,item.Status,delegate{menu.SelectedItem=item.Name;});}
            Action("Catálogo de jogos",delegate{menu.SelectedItem="Catálogo de jogos";});Action("Onde baixar jogos",delegate{menu.SelectedItem="Onde baixar jogos";});Action("Minha biblioteca",delegate{menu.SelectedItem="Minha biblioteca";});return;
        }
        if(p!=null){info.Text=p.Emulator+" • "+p.Status+(File.Exists(Configured(p))?" • Configurado":"");Action("Site oficial",delegate{OpenUrl(p.Url);});if(p.Local&&p.Name!="PC"){if(p.Emulator!="Configuração manual")Action("Instalar emulador",delegate{InstallEmulator(p);});if(executableNames.ContainsKey(p.Emulator))Action("Localizar emulador",delegate{DetectEmulator(p);});Action("Configurar emulador",delegate{Configure(p);});Action("Abrir emulador",delegate{Launch(p,null);});}if(p.Local){Action("Adicionar jogo próprio",delegate{AddGame(p);});if(p.Name!="PC")Action("Importar pasta de jogos",delegate{ImportFolder(p);});}Action("Onde baixar jogos",delegate{menu.SelectedItem="Onde baixar jogos";});}
        else{info.Text="Jogos que você adicionou no seu computador.";}
        var games=library.Games.Where(g=>(p==null||g.Platform==p.Name)&&Matches(g.Name)).ToList();
        foreach(var game in games){var g=game;Tile(g.Name,g.Platform,File.Exists(g.Path)?"Pronto para abrir":"Arquivo não localizado",delegate{Launch(Find(g.Platform),g);});grid.Controls[grid.Controls.Count-1].ContextMenuStrip=new ContextMenuStrip();grid.Controls[grid.Controls.Count-1].ContextMenuStrip.Items.Add("Gerenciar jogo",null,delegate{GameDetails(g);});}
        if(games.Count==0)grid.Controls.Add(new Label{Text="Nenhum jogo adicionado. A MultiVerse X não distribui jogos comerciais nem firmware.",ForeColor=Muted,AutoSize=true,MaximumSize=new Size(680,0),Margin=new Padding(14)});
    }
    void OpenUrl(string url){try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(Exception e){MessageBox.Show(e.Message,"Não foi possível abrir o site");}}
    void ImportFolder(PlatformInfo p){
        using(var picker=new FolderBrowserDialog{Description="Escolha a pasta de jogos obtidos legalmente",ShowNewFolderButton=false}){
            if(picker.ShowDialog()!=DialogResult.OK)return;
            try{var allowed=new HashSet<string>(new[]{".iso",".chd",".cue",".pbp",".elf",".gcm",".wbfs",".rvz",".wud",".wux",".rpx",".n64",".z64",".v64",".xex",".xci",".nsp"},StringComparer.OrdinalIgnoreCase);var existing=new HashSet<string>(library.Games.Where(x=>x.Platform==p.Name).Select(x=>x.Path),StringComparer.OrdinalIgnoreCase);var candidates=Directory.GetFiles(picker.SelectedPath).Where(f=>allowed.Contains(Path.GetExtension(f))&&!existing.Contains(f)).ToList();if(candidates.Count==0){MessageBox.Show("Não encontrei novos arquivos compatíveis nessa pasta.",p.Name);return;}
                if(MessageBox.Show("Adicionar "+candidates.Count+" arquivo(s) à biblioteca de "+p.Name+"? Os arquivos originais não serão movidos.",p.Name,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                foreach(string f in candidates)library.Games.Add(new Game{Name=Path.GetFileNameWithoutExtension(f),Platform=p.Name,Path=f});SaveData();Render();
            }catch(Exception e){MessageBox.Show("Não foi possível importar a pasta: "+e.Message,p.Name);}
        }
    }
    void InstallEmulator(PlatformInfo p){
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
    void Configure(PlatformInfo p){using(var picker=new OpenFileDialog{Filter="Aplicativo Windows (*.exe)|*.exe",Title="Selecione o executável oficial de "+p.Emulator,CheckFileExists=true}){if(picker.ShowDialog()!=DialogResult.OK)return;StoreConfig(p,picker.FileName);Render();MessageBox.Show("Emulador configurado. A instalação e os requisitos do emulador são independentes da MultiVerse X.",p.Name);}}
    void AddGame(PlatformInfo p){using(var picker=new OpenFileDialog{Filter=p.Name=="PC"?"Jogo instalado (*.exe)|*.exe":"Arquivos de jogos|*.iso;*.chd;*.cue;*.bin;*.pbp;*.elf;*.gcm;*.wbfs;*.rvz;*.wud;*.wux;*.rpx;*.n64;*.z64;*.v64;*.xex;*.xci;*.nsp|Todos os arquivos|*.*",Title="Selecione um jogo obtido legalmente",CheckFileExists=true}){if(picker.ShowDialog()!=DialogResult.OK)return;if(library.Games.Any(x=>x.Path==picker.FileName&&x.Platform==p.Name)){MessageBox.Show("Esse arquivo já está na biblioteca.");return;}library.Games.Add(new Game{Name=Path.GetFileNameWithoutExtension(picker.FileName),Platform=p.Name,Path=picker.FileName});SaveData();Render();}}
    void GameDetails(Game g){var result=MessageBox.Show("Abrir "+g.Name+"?\n\nSim: iniciar jogo/emulador.\nNão: remover da biblioteca (o arquivo original não será apagado).\nCancelar: voltar.",g.Name,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);if(result==DialogResult.Yes)Launch(Find(g.Platform),g);if(result==DialogResult.No&&MessageBox.Show("Remover somente o atalho da biblioteca?",g.Name,MessageBoxButtons.YesNo)==DialogResult.Yes){library.Games.Remove(g);SaveData();Render();}}
    static string Quote(string value){return "\""+value+"\"";}
    void Launch(PlatformInfo p,Game g){if(p==null)return;if(g!=null&&!File.Exists(g.Path)){MessageBox.Show("Arquivo não encontrado. Verifique o caminho do jogo.");return;}try{string exe=p.Name=="PC"&&g!=null?g.Path:Configured(p);if(string.IsNullOrEmpty(exe)||!File.Exists(exe)){MessageBox.Show("Primeiro instale o emulador pelo site oficial e selecione Configurar emulador.",p.Name);return;}if(!string.Equals(Path.GetExtension(exe),".exe",StringComparison.OrdinalIgnoreCase)){MessageBox.Show("Selecione um aplicativo .exe válido.");return;}string args="";if(g!=null&&p.Name!="PC"&&!string.IsNullOrEmpty(p.Args))args=p.Args.Replace("{file}",Quote(g.Path));if(g!=null&&p.Name!="PC"&&string.IsNullOrEmpty(p.Args))MessageBox.Show("O emulador será aberto. Selecione o jogo manualmente nele.",p.Name);Process.Start(new ProcessStartInfo(exe,args){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false});}catch(Exception e){MessageBox.Show("Não foi possível iniciar: "+e.Message,p.Name);}}
}
