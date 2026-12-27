using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Markup;
using Microsoft.Win32;
using Shape=System.Windows.Shapes.Path;

namespace Rift {
    internal sealed class Showcase : FrameworkElement {
        internal Art Theme;
        internal HomeStyle Design;
        internal WinterScene Winter;
        internal double Elapsed, IntroTime=-1, Motion=1, LookX, LookY;
        protected override void OnRender(DrawingContext d) {
            base.OnRender(d);
            double w=ActualWidth,h=ActualHeight;
            if(Theme==null||w<=1||h<=1)return;
            Rect box=new Rect(0,0,w,h);
            d.PushClip(new RectangleGeometry(box,14,14));
            d.DrawRectangle(Paint.B(WinterScene.Paper),null,box);
            if(IntroTime>=0&&IntroTime<Cinema.Duration)Cinema.Intro(d,Theme,box,IntroTime,true);
            else if(Theme.Host==Host.Frost)Winter.Draw(d,Design,box,Elapsed,Motion,LookX,LookY);
            else Cinema.World(d,Theme,box,Elapsed,Math.Min(h*.76,w*.5),w*.50,h*.495,Motion,LookX,LookY,false);
            d.Pop();
        }
    }
    // A draft and the applied design share immutable bitmaps only. Dragging, importing,
    // resetting and changing effects always leave the installed scene intact until Apply.
    internal sealed class HomeEditor {
        internal readonly Grid View;
        internal readonly Showcase Scene=new Showcase();
        readonly WinterScene winter;
        readonly ToggleButton[] effects=new ToggleButton[8];
        readonly Border[] photos=new Border[5];
        readonly Button[] tiles=new Button[5];
        readonly Slider zoom,speed,strength,opacity;
        HomeStyle saved;
        internal HomeStyle Draft {get{return Scene.Design;}}
        internal bool Dirty {get{return !saved.Same(Draft);}}
        internal bool Editing {get{return Scene.Theme!=null&&Scene.Theme.Host==Host.Frost;}}
        internal bool MovingHero {get;private set;}
        internal Action<HomeStyle> Commit;
        internal Action Edited;
        internal Func<string> GetStatus;
        Point last;
        bool busy,syncing;
        internal T Part<T>(string name) where T:FrameworkElement {
            T found=View.FindName(name) as T;
            if(found==null)throw new InvalidOperationException("界面缺少控件 "+name);
            return found;
        }
        internal void Click(string name,Action callback) {
            Part<ButtonBase>(name).Click+=delegate{callback();};
        }
        void Check(string name,bool value){Part<ToggleButton>(name).IsChecked=value;}
        void Text(string name,string value){Part<TextBlock>(name).Text=value;}
        internal void Status(string text) {Text("Status",text);}
        static string Percent(double x){return Math.Round(x*100)+"%";}
        internal HomeEditor(WinterScene renderer,HomeStyle current) {
            // Load the embedded, trusted control template. Presets contain data only.
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Rift.Studio.xaml"))
                View=(Grid)XamlReader.Load(stream);
            winter=renderer;Scene.Winter=renderer;
            saved=current.Copy();Scene.Design=saved.Copy();
            MovingHero=Draft.Hero!=Figure.None;
            Part<Grid>("Stage").Children.Add(Scene);
            Scene.Focusable=true;Scene.AllowDrop=true;
            AutomationProperties.SetName(Scene,"主页预览。方向键移动当前图层，加减号缩放。");
            Scene.MouseLeftButtonDown+=StartMove;
            Scene.MouseLeftButtonUp+=delegate{if(Scene.IsMouseCaptured)Scene.ReleaseMouseCapture();};
            Scene.MouseMove+=Move;
            Scene.MouseWheel+=Wheel;
            Scene.KeyDown+=Nudge;
            Scene.DragOver+=delegate(object sender,DragEventArgs e) {
                e.Effects=Editing&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
                e.Handled=true;
            };
            Scene.Drop+=delegate(object sender,DragEventArgs e) {
                if(!Editing||busy)return;
                string[] files=e.Data.GetData(DataFormats.FileDrop) as string[];
                if(files==null||files.Length!=1){Status("每次拖入一张图片或一个 .rift 方案。");return;}
                Load(files[0],MovingHero);
                e.Handled=true;
            };
            BuildTiles();BuildEffects();
            zoom=Slider("Zoom",delegate(double v){if(MovingHero)Draft.Size=v;else Draft.Zoom=v;});
            speed=Slider("Speed",delegate(double v){Draft.Speed=v;});
            strength=Slider("Strength",delegate(double v){Draft.Strength=v;});
            opacity=Slider("Opacity",delegate(double v){Draft.Opacity=v;});
            Click("MovePerson",delegate{MovingHero=true;Sync();});
            Click("MoveSky",delegate{MovingHero=false;Sync();});
            Click("Center",delegate{Draft.Center(MovingHero);Refresh();});
            Click("Dragon",delegate{SelectHero(Figure.Dragon);});
            Click("Portrait",delegate{SelectHero(Figure.Custom);});
            Click("HideHero",delegate{SelectHero(Figure.None);});
            Click("Fit",delegate{Draft.Fit=!Draft.Fit;Draft.Center(false);MovingHero=false;Refresh();});
            Click("PickSky",delegate{Pick(false);});
            Click("PickHero",delegate{Pick(true);});
            Click("Off",delegate{Draft.Effects=Fx.None;Refresh();});
            Click("On",delegate{Draft.Effects=Fx.All;if(Draft.Strength==0)Draft.Strength=1;if(Draft.Speed==0)Draft.Speed=1;Refresh();});
            Click("Soft",delegate{Draft.Effects=Fx.Snow|Fx.Float|Fx.Follow;Refresh();});
            Click("Undo",delegate{Replace(saved);});
            Click("Reset",delegate{Replace(new HomeStyle());});
            Click("Import",ChoosePreset);
            Click("Export",Export);
            Click("Apply",delegate{Apply();});
            Sync();
        }
        Slider Slider(string name,Action<double> update) {
            var slider=Part<Slider>(name);
            slider.ValueChanged+=delegate {
                if(syncing)return;
                update(slider.Value/100);
                Changed();
            };
            return slider;
        }
        void BuildTiles(){
            string[] names={"晴雪之境","月夜冰宫","极光冰湖","纯色","自定义"};
            for(int i=0;i<5;i++) {
                int index=i;
                var kind=(Scenery)i;
                var tile=tiles[i]=Part<Button>(kind.ToString());
                var stack=new StackPanel();
                var photo=photos[i]=new Border{CornerRadius=new CornerRadius(6),Height=44,Background=Paint.Brush("edf6ff")};
                if(i<3)photo.Background=new ImageBrush(winter.Back(kind,null)){Stretch=Stretch.UniformToFill};
                if(i==3)photo.Background=Paint.Linear(WinterScene.Paper,Paint.Hex("ddecff"));
                if(i==4)photo.Child=new TextBlock{Text="＋",Foreground=Paint.Brush("2787E7"),FontSize=21,HorizontalAlignment=HorizontalAlignment.Center};
                stack.Children.Add(photo);
                stack.Children.Add(new TextBlock{Text=names[i],FontSize=12,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,4,0,0)});
                tile.Content=stack;
                tile.Click+=delegate{
                    if(index==4&&Draft.Background==null){Pick(false);return;}
                    if(Draft.Sky!=kind){Draft.Center(false);Draft.Fit=false;}
                    Draft.Sky=kind;
                    MovingHero=kind==Scenery.Clear&&Draft.Hero!=Figure.None;
                    Refresh();
                };
            }
        }
        void BuildEffects() {
            var panel=Part<UniformGrid>("Effects");
            var names=new[]{"飘雪","冰晶","星环","流星","极光","涟漪","浮动","跟随"};
            var descriptions=new[]{"前后两层雪花随风飘落","立体冰晶围绕角色旋转","双层星环和掌心闪光","流星划过天际",
                "极光随时间流动","角色下方漾起光圈","角色轻轻起伏，龙娘会眨眼和摆尾","角色与景物响应鼠标位置"};
            string[] icons={
                "M9,1 V17 M2,5 L16,13 M2,13 L16,5 M6.8,3 L9,5 11.2,3 M6.8,15 L9,13 11.2,15 M2.6,8 L5.3,7 5,4 M13,14 L12.7,11 15.5,10 M5,14 L5.3,11 2.5,10 M13,4 L12.7,7 15.5,8",
                "M9,1 L15,7 9,17 3,7 Z M3,7 L9,10 15,7 M9,1 V17",
                "M14.5 8.7 A5.6 5.6 0 1 1 3.3 8.7 A5.6 5.6 0 1 1 14.5 8.7 M4 8 Q-4 16 9 11 Q22 5 14 6",
                "M6,9 L7.5,12 11,13 7.5,14 6,17 4.5,14 1,13 4.5,12 Z M8 9 L15 2 M11 10 L17 4 M4 8 L9 3",
                "M1 7 C7 0 10 14 17 5 M1 11 C7 4 10 18 17 9 M4 14 C9 11 12 19 16 13",
                "M9 1 Q3 9 9 9 Q15 9 9 1 Z M5 8 C-1 9 3 12 9 12 C15 12 19 9 13 8 M2 12 C-2 16 20 17 16 12",
                "M4,6 L9,1 14,6 M4,12 L9,17 14,12 M3 9 H15",
                "M2 2 L16 8 10 10 8 16 Z M10 10 L15 15"
            };
            for(int i=0;i<8;i++) {
                var bit=(Fx)(1<<i);
                var tile=effects[i]=new ToggleButton{Margin=new Thickness(4,4,4,4),Height=37,Padding=new Thickness(2),ToolTip=descriptions[i]};
                var line=new StackPanel{Orientation=Orientation.Horizontal};
                var icon=new Shape{Data=Paint.Shape(icons[i]),StrokeThickness=1.44,StrokeLineJoin=PenLineJoin.Round,
                    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center,Width=18,Height=18};
                icon.SetBinding(Shape.StrokeProperty,new System.Windows.Data.Binding("Foreground"){Source=tile});
                line.Children.Add(icon);line.Children.Add(new TextBlock{Text=names[i]});tile.Content=line;
                AutomationProperties.SetName(tile,names[i]);
                tile.Click+=delegate{Draft.Effects^=bit;Refresh();};
                panel.Children.Add(tile);
            }
        }
        internal void Switch(Art theme) {
            Scene.Theme=theme;
            foreach(string name in new[]{"ArrangeBar","Editing","Actions","Share"})
                Part<FrameworkElement>(name).Visibility=Editing?Visibility.Visible:Visibility.Collapsed;
            Check("FrostTab",theme.Host==Host.Frost);
            Check("TideTab",theme.Host==Host.Tide);
            Check("OrbitTab",theme.Host==Host.Orbit);
            Sync();
        }
        void SelectHero(Figure choice){
            if(choice==Figure.Custom&&Draft.Portrait==null){Sync();Pick(true);return;}
            if(choice!=Draft.Hero&&choice!=Figure.None)Draft.Center(true);
            Draft.Hero=choice;MovingHero=choice!=Figure.None;Refresh();
        }
        internal void Replace(HomeStyle design) {
            design.Validate();
            Scene.Design=design.Copy();MovingHero=Draft.Hero!=Figure.None;Refresh();
        }
        void Refresh() {Sync();Changed();}
        void Changed(){
            if(Edited!=null)Edited();
            Scene.IntroTime=-1;
            Scene.InvalidateVisual();
            Numbers();Describe();
        }
        void Numbers() {
            Text("ZoomNumber",Percent(MovingHero?Draft.Size:Draft.Zoom));
            Text("StrengthNumber",Percent(Draft.Strength));Text("OpacityNumber",Percent(Draft.Opacity));
            Text("SpeedNumber",Draft.Speed==0?"静止":Draft.Speed.ToString("0.##")+"×");
        }
        internal void Describe(){
            Part<Button>("Undo").IsEnabled=Dirty;
            if(Editing&&Dirty)Status("预览中，应用后生效。");
            else if(GetStatus!=null)Status(GetStatus());
        }
        internal void Sync(){
            syncing=true;
            try {
                bool person=Draft.Hero!=Figure.None,sky=Draft.Sky!=Scenery.Clear;
                if(!person)MovingHero=false;else if(!sky)MovingHero=true;
                Check("MovePerson",MovingHero&&person);Check("MoveSky",!MovingHero&&sky);
                Part<ToggleButton>("MovePerson").IsEnabled=person;Part<ToggleButton>("MoveSky").IsEnabled=sky;
                Part<ToggleButton>("Fit").IsEnabled=sky;opacity.IsEnabled=sky;
                Part<Button>("Center").IsEnabled=zoom.IsEnabled=person||sky;
                Check("Dragon",Draft.Hero==Figure.Dragon);Check("Portrait",Draft.Hero==Figure.Custom);
                Check("HideHero",!person); Check("Fit",Draft.Fit&&sky);
                zoom.Minimum=MovingHero?24:100;zoom.Maximum=MovingHero?160:300;
                zoom.Value=Math.Round((MovingHero?Draft.Size:Draft.Zoom)*100);
                strength.Value=Math.Round(Draft.Strength*100);speed.Value=Math.Round(Draft.Speed*100);
                opacity.Value=Math.Round(Draft.Opacity*100);
                for(int i=0;i<effects.Length;i++)effects[i].IsChecked=Draft.On((Fx)(1<<i));
                for(int i=0;i<tiles.Length;i++){
                    bool selected=i==(int)Draft.Sky;
                    tiles[i].BorderBrush=Paint.Brush(selected?"2691FA":"D9E6F4");
                    tiles[i].Foreground=Paint.Brush(selected?"096AC7":"425D7B");
                    tiles[i].Background=Paint.Brush(selected?"EBF7FF":"FFFFFF");
                    tiles[i].BorderThickness=new Thickness(selected?2:1);
                    tiles[i].Padding=new Thickness(selected?2:3);
                    tiles[i].FontWeight=selected?FontWeights.SemiBold:FontWeights.Normal;
                }
                if(Draft.Background==null)photos[4].Background=Paint.Brush("EDF6FF");
                else photos[4].Background=new ImageBrush(Draft.Background.Bitmap){Stretch=Stretch.UniformToFill};
                photos[4].Child.Visibility=Draft.Background==null?Visibility.Visible:Visibility.Collapsed;
                Part<Button>("PickSky").Content=Draft.Background==null?"＋  导入背景":"更换背景";
                Part<Button>("PickHero").Content=Draft.Portrait==null?"＋  导入角色":"更换角色";
                Scene.Cursor=Editing&&(person||sky)?Cursors.SizeAll:Cursors.Arrow;
                Text("Guide",!person&&!sky?"可单独使用特效":MovingHero?"拖动角色，滚轮缩放  ·  可拖入角色图":"放大后可拖动取景  ·  可拖入背景图");
                Numbers();Describe();
            } finally {syncing=false;}
        }
        void StartMove(object source,MouseButtonEventArgs e) {
            if(!Editing||!zoom.IsEnabled)return;
            last=e.GetPosition(Scene);Scene.Focus();Scene.CaptureMouse();e.Handled=true;
        }
        void Move(object source,MouseEventArgs e) {
            if(!Scene.IsMouseCaptured)return;
            Point next=e.GetPosition(Scene);Vector delta=next-last;last=next;
            Drag(delta.X,delta.Y);
        }
        internal void Drag(double dx,double dy) {
            double w=Scene.ActualWidth,h=Scene.ActualHeight;
            if(!Editing||w<1||h<1)return;
            Rect r=winter.Placement(Draft,w,h,MovingHero);
            WinterScene.Nudge(Draft,r,w,h,MovingHero,dx,dy);
            Changed();
        }
        void Wheel(object source,MouseWheelEventArgs e){
            if(!Editing||!zoom.IsEnabled)return;
            zoom.Value+=e.Delta/120.0*5;e.Handled=true;
        }
        void Nudge(object source,KeyEventArgs e) {
            if(!Editing||!zoom.IsEnabled)return;
            double step=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?12:2;
            switch(e.Key) {
                case Key.Left:Drag(-step,0);break;case Key.Right:Drag(step,0);break;
                case Key.Up:Drag(0,-step);break;case Key.Down:Drag(0,step);break;
                case Key.Add:case Key.OemPlus:zoom.Value+=5;break;
                case Key.Subtract:case Key.OemMinus:zoom.Value-=5;break;
                case Key.Home:Draft.Center(MovingHero);Refresh();break;
                default:return;
            }
            e.Handled=true;
        }
        Window Owner {get{return Window.GetWindow(View);}}
        void Pick(bool hero) {
            var dialog=new OpenFileDialog{Title=hero?"导入角色 · 推荐透明 PNG":"导入背景 · 推荐宽屏图片",
                Filter="图片|*.png;*.jpg;*.jpeg;*.bmp;*.webp;*.gif;*.tif;*.tiff|所有文件|*.*",CheckFileExists=true};
            if(dialog.ShowDialog(Owner)==true)Load(dialog.FileName,hero);
        }
        void ChoosePreset(){
            var dialog=new OpenFileDialog{Title="导入主页方案",Filter="Rift 主页方案|*.rift",CheckFileExists=true};
            if(dialog.ShowDialog(Owner)==true)Load(dialog.FileName,false);
        }
        async void Load(string path,bool hero){
            if(busy)return;
            bool preset=string.Equals(Path.GetExtension(path),".rift",StringComparison.OrdinalIgnoreCase);
            busy=true;View.IsEnabled=false;
            Status(preset?"正在打开方案…":"正在读取图片…");
            try {
                if(preset)Replace(await Task.Run(()=>HomeStyle.Load(path)));
                else {
                    var picture=await Task.Run(()=>Picture.Open(path,hero));
                    Draft.Use(picture,hero);MovingHero=hero;Refresh();
                }
            }catch(Exception ex) {
                if(ex is InvalidDataException)Status(ex.Message);
                else Status(preset?"方案无法打开，请检查文件。":"图片无法打开，请试试 PNG 或 JPG。");
            }finally {busy=false;View.IsEnabled=true;}
        }
        void Export() {
            var dialog=new SaveFileDialog{Title="导出方案（包含当前使用的图片）",Filter="Rift 主页方案|*.rift",
                FileName="霜隙",DefaultExt=".rift",AddExtension=true,OverwritePrompt=true};
            if(dialog.ShowDialog(Owner)!=true)return;
            try{Draft.Save(dialog.FileName,true);Status("已导出方案，包含当前使用的图片。");}
            catch(Exception){Status("导出失败，请换一个可写入的文件夹。");}
        }
        internal bool Apply(){
            if(busy)return false;
            try{
                if(Commit!=null)Commit(Draft.Copy());
                saved=Draft.Copy();
                Describe();return true;
            }catch(Exception){Status("保存失败，修改仍在预览中，请检查磁盘权限。");return false;}
        }
    }
}
