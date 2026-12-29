using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Rift {
    internal sealed class ControlRoom : Window {
        readonly Companion companion;
        readonly HomeEditor editor;
        readonly Stopwatch time=Stopwatch.StartNew();
        readonly DispatcherTimer update=new DispatcherTimer();
        readonly ScaleTransform fit=new ScaleTransform(1,1);
        double began=-99;
        bool syncing,wasStill;
        internal ControlRoom(Companion owner) {
            companion=owner;
            Title="Rift Themes  ·  主页装扮";
            Width=Math.Min(1158,SystemParameters.WorkArea.Width-24);
            Height=Math.Min(826,SystemParameters.WorkArea.Height-24);
            MinWidth=Math.Min(Width,720);MinHeight=Math.Min(Height,482);
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Background=Paint.Brush("F3F8FE");
            editor=new HomeEditor(owner.Winter,owner.Design);
            editor.Commit=owner.Apply;
            editor.GetStatus=Describe;
            editor.Edited=delegate{began=-99;wasStill=false;};
            editor.View.LayoutTransform=fit;
            var frame=new Grid();frame.Children.Add(editor.View);Content=frame;
            frame.SizeChanged+=delegate{
                double ratio=Math.Min(1,Math.Min(frame.ActualWidth/981.0,frame.ActualHeight/654.0));
                if(ratio>.01)fit.ScaleX=fit.ScaleY=ratio;
            };
            editor.Click("Replay",delegate{began=time.Elapsed.TotalSeconds;Tick();});
            editor.Click("FrostTab",delegate{owner.Preview(Host.Frost,false);});
            editor.Click("TideTab",delegate{owner.Preview(Host.Tide,false);});
            editor.Click("OrbitTab",delegate{owner.Preview(Host.Orbit,false);});
            Toggle("Intro",delegate(bool on){owner.Opening=on;});
            Toggle("Enabled",delegate(bool on){owner.Home=on;if(!on)owner.Pinned=false;});
            Toggle("Pin",delegate(bool on){owner.Pinned=on;if(on)owner.Home=true;});
            Toggle("Motion",delegate(bool on){owner.Motion=on;});
            Toggle("AutoStart",Setup.SetAuto);
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.Key==Key.Escape){
                    if(editor.Part<System.Windows.Controls.Primitives.Popup>("Settings").IsOpen)
                        editor.Part<System.Windows.Controls.Primitives.ToggleButton>("Options").IsChecked=false;
                    else Close();
                    e.Handled=true;
                }else if(editor.Editing&&Keyboard.Modifiers==ModifierKeys.Control){
                    if(e.Key==Key.S){editor.Apply();e.Handled=true;}
                    if(e.Key==Key.Z){editor.Part<Button>("Undo").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));e.Handled=true;}
                }
            };
            update.Interval=TimeSpan.FromMilliseconds(35);update.Tick+=delegate{Tick();};
            Loaded+=delegate{update.Start();Tick();};
            Closing+=Confirm;
            Closed+=delegate{update.Stop();};
            StateChanged+=delegate{if(WindowState==WindowState.Minimized)update.Stop();else update.Start();};
            Sync();
        }
        void Confirm(object sender,CancelEventArgs e){
            if(!editor.Dirty||Dispatcher.HasShutdownStarted||companion.Closing)return;
            MessageBoxResult answer=MessageBox.Show(this,"要把预览中的修改应用到 Codex 主页吗？","Rift Themes",
                MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Cancel);
            e.Cancel=answer==MessageBoxResult.Cancel||(answer==MessageBoxResult.Yes&&!editor.Apply());
        }
        void Toggle(string name,Action<bool> action) {
            var box=editor.Part<CheckBox>(name);
            box.Click+=delegate{
                if(syncing)return;
                try{action(box.IsChecked==true);companion.Save();}
                catch(Exception ex){Sync();MessageBox.Show(this,ex.Message,Title);}
            };
        }
        public void Sync(){
            syncing=true;
            editor.Part<CheckBox>("Intro").IsChecked=companion.Opening;
            editor.Part<CheckBox>("Enabled").IsChecked=companion.Home;
            editor.Part<CheckBox>("Pin").IsChecked=companion.Pinned;
            editor.Part<CheckBox>("Motion").IsChecked=companion.Motion;
            editor.Part<CheckBox>("AutoStart").IsChecked=Setup.AutoStarts();
            editor.Part<Button>("Replay").IsEnabled=!companion.Reduce;
            editor.Describe();syncing=false;wasStill=false;
        }
        string Describe() {
            Art a=editor.Scene.Theme;
            if(a==null)return "";
            if(!companion.Active[(int)a.Host])return "仅供预览。此客户端尚未安装主题。";
            if(a.Host==Host.Frost){
                if(companion.Recovery)return "旧方案读取失败，应用后将替换旧方案。";
                if(!companion.Home)return "主页插画已关闭，应用后将开启。";
                if(companion.Pinned)return "当前固定在右上角，应用后返回主页。";
                if(companion.Reduce)return "已启用静态模式，系统动画设置也会影响播放。";
                return "已应用到 Codex 新对话页  ·  仅保存在本机";
            }
            string info=a.Host==Host.Tide?"大肥鱼会出现在新会话的标题上方。进入对话后保留深海配色。":
                "在 Antigravity 的外观设置中选择深色预设「Rift · 星轨」。";
            string last=companion.Stats.Last(a.Host);
            if(!companion.Reduce&&last.Length>0)info+="   "+last+"。";
            return info;
        }
        public void Switch(Art a,bool replayNow) {
            editor.Switch(a);
            began=replayNow?time.Elapsed.TotalSeconds:-99;
            Sync();Tick();
        }
        void Tick(){
            var scene=editor.Scene;
            if(scene.Theme==null)return;
            double now=time.Elapsed.TotalSeconds;
            bool reduce=companion.Reduce;
            scene.Motion=reduce?0:1;
            scene.IntroTime=reduce?-1:now-began;
            bool intro=scene.IntroTime>=0&&scene.IntroTime<Cinema.Duration;
            bool still=reduce||(!intro&&editor.Editing&&scene.Design.Still);
            update.Interval=TimeSpan.FromMilliseconds(still?300:intro?16:IsActive?33:82);
            if(still&&wasStill)return;
            wasStill=still;
            scene.Elapsed=still?0:began>=0?now-began:now;
            double x=0,y=0;
            if(!still&&!scene.IsMouseCaptured&&scene.IsMouseOver&&scene.ActualWidth>0&&scene.ActualHeight>0){
                Point p=Mouse.GetPosition(scene);x=p.X*2/scene.ActualWidth-1;y=p.Y*2/scene.ActualHeight-1;
            }
            scene.LookX+=(x-scene.LookX)*.15;scene.LookY+=(y-scene.LookY)*.15;
            scene.InvalidateVisual();
        }
    }
}
