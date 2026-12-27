using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Threading;
using System.Diagnostics;

namespace Rift {
    internal sealed class Showcase : FrameworkElement {
        public Art Theme;
        public double Elapsed, IntroTime=-1, Motion=1,LookX,LookY;
        protected override void OnRender(DrawingContext d){
            base.OnRender(d);
            double w=ActualWidth,h=ActualHeight;
            if(Theme==null||w<=1||h<=1)return;
            Rect box=new Rect(0,0,w,h);
            d.PushClip(new RectangleGeometry(box,14,14));
            if(IntroTime>=0&&IntroTime<Cinema.Duration)Cinema.Intro(d,Theme,box,IntroTime,true);
            else Cinema.World(d,Theme,box,Elapsed,Math.Min(h*.76,w*.5),w*.50,h*.495,Motion,LookX,LookY,false);
            d.Pop();
        }
    }
    internal sealed class ControlRoom : Window {
        readonly Companion companion;
        readonly Border[] choices=new Border[3];
        readonly CheckBox motion,home,play,start;
        readonly TextBlock status;
        readonly Showcase scene=new Showcase();
        readonly Stopwatch time=Stopwatch.StartNew();
        readonly DispatcherTimer update=new DispatcherTimer();
        readonly Border replay;
        readonly Grid root=new Grid();
        bool syncing;
        double began=-99;
        static TextBlock Text(string value,double size,Brush color,bool bold=false) {
            return new TextBlock{Text=value,FontSize=size,VerticalAlignment=VerticalAlignment.Center,
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Foreground=color};
        }
        static Border Button(string title,Action action,bool main=false) {
            var b=new Border{CornerRadius=new CornerRadius(9),Focusable=true,Cursor=Cursors.Hand,
                Padding=new Thickness(15,8,15,8),Margin=new Thickness(0,0,8,0),
                Background=Paint.Brush(main?"b1ecff":"1a263a"),Child=Text(title,13,Paint.Brush(main?"061c33":"c4d6e9"),true)};
            b.MouseEnter+=delegate{b.Opacity=.80;};b.MouseLeave+=delegate{b.Opacity=1;};
            b.GotKeyboardFocus+=delegate{b.BorderBrush=Brushes.White;b.BorderThickness=new Thickness(1);};
            b.LostKeyboardFocus+=delegate{b.BorderThickness=new Thickness(0);};
            b.MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){action();e.Handled=true;};
            b.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter||e.Key==Key.Space){action();e.Handled=true;}};
            AutomationProperties.SetName(b,title);
            return b;
        }
        void Row(UIElement e,int index) {Grid.SetRow(e,index);root.Children.Add(e);}
        CheckBox Toggle(string name,Action<bool> action) {
            var c=new CheckBox{Content=name,FontSize=13,Foreground=Paint.Brush("dceafe"),VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,6,23,6),Cursor=Cursors.Hand};
            c.Click+=delegate{if(!syncing)action(c.IsChecked==true);};return c;
        }
        public ControlRoom(Companion owner) {
            companion=owner;
            Title="Rift Themes";Width=920;Height=651;MinWidth=678;MinHeight=493;
            MaxHeight=Math.Max(500,SystemParameters.WorkArea.Height-20);
            MaxWidth=Math.Max(685,SystemParameters.WorkArea.Width-20);
            FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI");
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Background=Paint.Brush("090f1b");
            root.Margin=new Thickness(23,18,23,17);
            for(int i=0;i<5;i++)root.RowDefinitions.Add(new RowDefinition{Height=i==2?new GridLength(1,GridUnitType.Star):GridLength.Auto});
            var h=new DockPanel{Margin=new Thickness(0,0,0,16)};
            replay=Button("▷   重播开场",delegate{began=time.Elapsed.TotalSeconds;Tick();},true);
            replay.Margin=new Thickness(0);DockPanel.SetDock(replay,Dock.Right);h.Children.Add(replay);
            var wordmark=new StackPanel{Orientation=Orientation.Horizontal};
            wordmark.Children.Add(Text("R I F T",22,Paint.Brush("eef8ff"),true));
            wordmark.Children.Add(Text("    /    动态主题",14,Paint.Brush("8aa6c5")));
            h.Children.Add(wordmark); Row(h,0);
            var choose=new WrapPanel{Margin=new Thickness(0,0,0,14)};
            for(int i=0;i<3;i++) {
                int k=i;var labels=new[]{"霜隙 · Codex","潮汐 · DSH","星轨 · Antigravity"};
                choices[i]=Button(labels[i],delegate{companion.Preview((Host)k,true);});
                choose.Children.Add(choices[i]);
            }
            Row(choose,1); Row(scene,2);
            status=Text("",13,Paint.Brush("b7cee5"));
            status.TextWrapping=TextWrapping.Wrap;status.Margin=new Thickness(1,14,0,10);
            Row(status,3);
            var prefs=new WrapPanel();
            play=Toggle("播放开场",delegate(bool on){owner.Opening=on;owner.Save();});
            home=Toggle("Codex 主页插画",delegate(bool on){owner.Home=on;owner.Save();});
            motion=Toggle("Windows 动效",delegate(bool on){owner.Motion=on;owner.Save();});
            start=Toggle("登录时启动",delegate(bool on){try{Setup.SetAuto(on);owner.Save();}catch(Exception e){MessageBox.Show(e.Message,Title);Sync();}});
            foreach(var b in new[]{play,home,motion,start})prefs.Children.Add(b);
            Row(prefs,4);Content=root;
            KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape)Close();};
            update.Interval=TimeSpan.FromMilliseconds(22);
            update.Tick+=delegate{Tick();};
            Loaded+=delegate{update.Start();Tick();};
            Closed+=delegate{update.Stop();};
            StateChanged+=delegate{if(WindowState==WindowState.Minimized)update.Stop();else update.Start();};
            Sync();
        }
        public void Sync(){
            syncing=true;
            play.IsChecked=companion.Opening;home.IsChecked=companion.Home;motion.IsChecked=companion.Motion;
            start.IsChecked=Setup.AutoStarts();
            syncing=false;
            if(scene.Theme!=null)Describe();
            replay.IsEnabled=!companion.Reduce; replay.Opacity=companion.Reduce?.38:1;
        }
        void Describe(){
            Art a=scene.Theme;
            string[] desc={"主页上方显示冰晶龙娘。进入对话后自动收起，点击可穿透。","鲸鱼跟随主页的标题位置。进入对话后保留深海配色。","在 Antigravity 的外观设置中选择深色预设「Rift · 星轨」。"};
            status.Text=companion.Reduce?"静态模式已生效。Windows 辅助功能中的动画设置也会影响播放。":desc[(int)a.Host];
            string last=companion.Stats.Last(a.Host);
            if(!companion.Active[(int)a.Host])status.Text="仅供预览。此客户端尚未安装主题。";
            else if(!companion.Reduce&&last.Length>0)status.Text+="   "+last+"。";
        }
        public void Switch(Art a,bool replayNow) {
            scene.Theme=a;
            began=replayNow?time.Elapsed.TotalSeconds:-99;
            for(int i=0;i<3;i++){
                bool selected=i==(int)a.Host;
                choices[i].Background=selected?Paint.B(a.Glow,.26):Paint.Brush("161f30");
                ((TextBlock)choices[i].Child).Foreground=selected?Paint.B(a.Accent):Paint.Brush("a6bdd7");
            }
            replay.Background=Paint.B(a.Accent);Sync();Tick();
        }
        void Tick(){
            if(scene.Theme==null)return;
            double now=time.Elapsed.TotalSeconds;
            scene.Elapsed=companion.Reduce?0:began>=0?now-began:now;
            scene.Motion=companion.Reduce?0:1;
            scene.IntroTime=companion.Reduce?-1:now-began;
            update.Interval=TimeSpan.FromMilliseconds(companion.Reduce?350:scene.IntroTime<Cinema.Duration?16:38);
            double x=0,y=0;
            if(scene.IsMouseOver&&scene.ActualWidth>0&&scene.ActualHeight>0){
                Point p=Mouse.GetPosition(scene);x=p.X*2/scene.ActualWidth-1;y=p.Y*2/scene.ActualHeight-1;
            }
            scene.LookX+=(x-scene.LookX)*.15;scene.LookY+=(y-scene.LookY)*.15;
            scene.InvalidateVisual();
        }
    }
}
