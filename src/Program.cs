using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AjazzControl {
 static class Program {
  [STAThread] static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Studio());}
 }
 class Frame { public string Name,Effect; public int Ms,Level; public List<int> Keys=new List<int>(); }
 class Studio:Form {
  Timer timer=new Timer(); List<Frame> seq=new List<Frame>(); HashSet<int> chosen=new HashSet<int>();
  Preview view; ComboBox effect; TrackBar level,speed,duration; ListBox list; Label status; int tick=0,index=0; bool run=true;
  public Studio(){
   Text="AJAZZ CONTROL STUDIO"; Width=1180;Height=760;MinimumSize=new Size(1000,650);StartPosition=FormStartPosition.CenterScreen;
   BackColor=Color.FromArgb(13,16,21);ForeColor=Color.White;Font=new Font("Segoe UI",9);
   Panel header=new Panel{Dock=DockStyle.Top,Height=74,BackColor=Color.FromArgb(20,24,31)};Controls.Add(header);
   header.Controls.Add(new Label{Text="AJAZZ  /  CONTROL STUDIO",Font=new Font("Segoe UI",19,FontStyle.Bold),ForeColor=Color.White,AutoSize=true,Location=new Point(24,10)});
   header.Controls.Add(new Label{Text="AK820  •  WHITE LED WORKSHOP  •  WINDOWS 7 x64",ForeColor=Color.FromArgb(145,157,174),AutoSize=true,Location=new Point(27,45)});
   Button info=Btn("ВСЁ О КЛАВИАТУРЕ",690,18,220,38);info.Click+=delegate{using(HardwareInfoForm form=new HardwareInfoForm())form.ShowDialog(this);};header.Controls.Add(info);
   Button probe=Btn("USB-ДИАГНОСТИКА",930,18,220,38);probe.Click+=delegate{ExportHidReport();};header.Controls.Add(probe);
   status=new Label{Dock=DockStyle.Bottom,Height=28,BackColor=Color.FromArgb(20,24,31),ForeColor=Color.FromArgb(155,170,188),Text="  Предпросмотр работает локально. Запись в USB-контроллер пока не подтверждена."};Controls.Add(status);
   Panel main=new Panel{Dock=DockStyle.Fill,Padding=new Padding(20),BackColor=Color.FromArgb(13,16,21)};Controls.Add(main);main.BringToFront();header.BringToFront();status.BringToFront();
   main.Controls.Add(new Label{Text="Мастерская анимаций",Font=new Font("Segoe UI",18,FontStyle.Bold),AutoSize=true,Location=new Point(18,8)});
   main.Controls.Add(new Label{Text="Создавай собственные световые сцены и проверяй их на виртуальной раскладке.",ForeColor=Color.FromArgb(143,155,172),AutoSize=true,Location=new Point(20,42)});
   Panel preview=Card(18,76,670,405);main.Controls.Add(preview);
   preview.Controls.Add(Cap("LIVE PREVIEW",16,12));
   view=new Preview(()=>chosen,()=>effect==null?"Дыхание":effect.Text,()=>level==null?80:level.Value,()=>speed==null?50:speed.Value,()=>tick);
   view.Location=new Point(12,42);view.Size=new Size(646,285);preview.Controls.Add(view);
   Button pause=Btn("Ⅱ Пауза",14,340,100,36);pause.Click+=delegate{run=!run;pause.Text=run?"Ⅱ Пауза":"▶ Играть";};preview.Controls.Add(pause);
   Button all=Btn("Все клавиши",126,340,110,36);all.Click+=delegate{for(int i=0;i<82;i++)chosen.Add(i);view.Invalidate();};preview.Controls.Add(all);
   Button clear=Btn("Снять выбор",248,340,110,36);clear.Click+=delegate{chosen.Clear();view.Invalidate();};preview.Controls.Add(clear);
   preview.Controls.Add(new Label{Text="Нажми клавишу, чтобы выбрать её",ForeColor=Color.FromArgb(130,145,164),Location=new Point(370,350),AutoSize=true});
   Panel settings=Card(706,76,420,405);main.Controls.Add(settings);
   settings.Controls.Add(Cap("ПАРАМЕТРЫ ЭФФЕКТА",16,12));
   settings.Controls.Add(Cap("Анимация",16,48));
   effect=new ComboBox{Location=new Point(16,72),Width=386,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(33,39,48),ForeColor=Color.White};
   effect.Items.AddRange(new object[]{"Дыхание","Волна слева направо","Волна справа налево","Пульс выбранных клавиш","Мерцание","Постоянное свечение"});effect.SelectedIndex=0;settings.Controls.Add(effect);effect.SelectedIndexChanged+=delegate{view.Invalidate();};
   settings.Controls.Add(Cap("Яркость",16,116));level=Slider(16,138,386,80);settings.Controls.Add(level);Label lv=Val("80%",365,116);settings.Controls.Add(lv);level.Scroll+=delegate{lv.Text=level.Value+"%";view.Invalidate();};
   settings.Controls.Add(Cap("Скорость",16,190));speed=Slider(16,212,386,50);settings.Controls.Add(speed);Label sv=Val("50%",365,190);settings.Controls.Add(sv);speed.Scroll+=delegate{sv.Text=speed.Value+"%";view.Invalidate();};
   settings.Controls.Add(Cap("Длительность кадра",16,264));duration=new TrackBar{Location=new Point(16,286),Width=386,Minimum=100,Maximum=2000,Value=500,SmallChange=50,LargeChange=100,TickStyle=TickStyle.None,BackColor=Color.FromArgb(21,26,33)};settings.Controls.Add(duration);
   settings.Controls.Add(new Label{Text="100 мс",ForeColor=Color.Gray,Location=new Point(16,318),AutoSize=true});settings.Controls.Add(new Label{Text="2000 мс",ForeColor=Color.Gray,Location=new Point(354,318),AutoSize=true});
   settings.Controls.Add(new Label{Text="Одноцветный LED: яркость, не смена цвета.",ForeColor=Color.FromArgb(120,176,154),Location=new Point(16,365),AutoSize=true});
   Panel timeline=Card(18,498,1108,160);main.Controls.Add(timeline);timeline.Controls.Add(Cap("TIMELINE  /  КАДРЫ",16,10));
   list=new ListBox{Location=new Point(16,36),Size=new Size(670,110),BackColor=Color.FromArgb(24,29,36),ForeColor=Color.White,BorderStyle=BorderStyle.None};timeline.Controls.Add(list);
   list.SelectedIndexChanged+=delegate{if(list.SelectedIndex>=0){index=list.SelectedIndex;LoadFrame(seq[index]);}};
   Button add=Btn("+ Кадр",706,38,100,34);add.Click+=delegate{AddFrame();};timeline.Controls.Add(add);
   Button del=Btn("Удалить",814,38,100,34);del.Click+=delegate{DeleteFrame();};timeline.Controls.Add(del);
   Button save=Btn("Сохранить .anim",706,84,145,38);save.Click+=delegate{Save();};timeline.Controls.Add(save);
   Button open=Btn("Открыть",860,84,100,38);open.Click+=delegate{Open();};timeline.Controls.Add(open);
   Button export=Btn("Экспорт",968,84,100,38);export.Click+=delegate{Save();};timeline.Controls.Add(export);
   Seed();timer.Interval=35;timer.Tick+=delegate{tick++;if(run&&seq.Count>0&&tick%Math.Max(2,seq[index].Ms/35)==0){index=(index+1)%seq.Count;list.SelectedIndex=index;}view.Invalidate();};timer.Start();
  }
  Panel Card(int x,int y,int w,int h){return new Panel{Location=new Point(x,y),Size=new Size(w,h),BackColor=Color.FromArgb(21,26,33)};}
  Label Cap(string s,int x,int y){return new Label{Text=s,Location=new Point(x,y),AutoSize=true,ForeColor=Color.FromArgb(139,154,174),Font=new Font("Segoe UI",9,FontStyle.Bold)};}
  Label Val(string s,int x,int y){return new Label{Text=s,Location=new Point(x,y),AutoSize=true,ForeColor=Color.White};}
  TrackBar Slider(int x,int y,int w,int v){return new TrackBar{Location=new Point(x,y),Width=w,Minimum=1,Maximum=100,Value=v,TickStyle=TickStyle.None,BackColor=Color.FromArgb(21,26,33)};}
  Button Btn(string s,int x,int y,int w,int h){Button b=new Button{Text=s,Location=new Point(x,y),Size=new Size(w,h),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(35,42,52),ForeColor=Color.White};b.FlatAppearance.BorderColor=Color.FromArgb(56,67,82);return b;}

  void ExportHidReport(){
   StringBuilder report=new StringBuilder();
   report.AppendLine("AJAZZ CONTROL STUDIO - READ ONLY HID DIAGNOSTIC");
   report.AppendLine("Generated: "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
   report.AppendLine("OS: "+Environment.OSVersion.ToString()+"; 64-bit OS: "+Environment.Is64BitOperatingSystem);
   report.AppendLine("Registry-only report. No USB commands are sent.");
   report.AppendLine();
   try{
    using(RegistryKey root=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\HID")){
     if(root==null)throw new Exception("HID registry branch not found.");
     foreach(string vendor in root.GetSubKeyNames()){
      using(RegistryKey vk=root.OpenSubKey(vendor)){
       if(vk==null)continue;
       foreach(string instance in vk.GetSubKeyNames()){
        using(RegistryKey ik=vk.OpenSubKey(instance)){
         if(ik==null)continue;
         report.AppendLine("DEVICE: "+vendor+"\\"+instance);
         report.AppendLine("  Name: "+RegText(ik.GetValue("FriendlyName")));
         report.AppendLine("  Description: "+RegText(ik.GetValue("DeviceDesc")));
         report.AppendLine("  Manufacturer: "+RegText(ik.GetValue("Mfg")));
         report.AppendLine("  Service: "+RegText(ik.GetValue("Service")));
         report.AppendLine("  Hardware IDs: "+RegText(ik.GetValue("HardwareID")));
         report.AppendLine("  Compatible IDs: "+RegText(ik.GetValue("CompatibleIDs")));
         report.AppendLine();
        }
       }
      }
     }
    }
   }catch(Exception ex){report.AppendLine("ERROR: "+ex.Message);}
   SaveFileDialog d=new SaveFileDialog{Filter="Text report (*.txt)|*.txt",FileName="AJAZZ_HID_Diagnostic.txt"};
   if(d.ShowDialog()!=DialogResult.OK)return;
   File.WriteAllText(d.FileName,report.ToString(),Encoding.UTF8);
   status.Text="  Диагностика сохранена: "+Path.GetFileName(d.FileName);
   MessageBox.Show("Отчёт сохранён. Пришли AJAZZ_HID_Diagnostic.txt сюда. USB-команды не отправлялись.","AJAZZ USB диагностика",MessageBoxButtons.OK,MessageBoxIcon.Information);
  }
  string RegText(object value){
   if(value==null)return "(not reported)";
   string[] a=value as string[];
   if(a!=null)return String.Join(" ; ",a);
   return Convert.ToString(value);
  }
  void Seed(){Frame a=new Frame{Name="01 • Мягкий старт",Effect="Дыхание",Ms=500,Level=35};Frame b=new Frame{Name="02 • Яркий пик",Effect="Пульс выбранных клавиш",Ms=350,Level=100};Frame c=new Frame{Name="03 • Затухание",Effect="Дыхание",Ms=700,Level=15};for(int i=0;i<82;i++){a.Keys.Add(i);b.Keys.Add(i);c.Keys.Add(i);}seq.Add(a);seq.Add(b);seq.Add(c);RefreshList();list.SelectedIndex=0;}
  void RefreshList(){list.Items.Clear();foreach(Frame f in seq)list.Items.Add(f.Name+"   "+f.Ms+" ms   "+f.Effect);}
  void AddFrame(){Frame f=new Frame{Name=(seq.Count+1).ToString("00")+" • Новый кадр",Effect=effect.Text,Ms=duration.Value,Level=level.Value};foreach(int k in chosen)f.Keys.Add(k);if(f.Keys.Count==0)for(int i=0;i<82;i++)f.Keys.Add(i);seq.Add(f);RefreshList();list.SelectedIndex=seq.Count-1;status.Text="  Кадр добавлен.";}
  void DeleteFrame(){if(seq.Count<=1||list.SelectedIndex<0)return;int n=list.SelectedIndex;seq.RemoveAt(n);RefreshList();list.SelectedIndex=Math.Max(0,n-1);}
  void LoadFrame(Frame f){effect.SelectedItem=f.Effect;if(effect.SelectedIndex<0)effect.SelectedIndex=0;level.Value=Math.Max(1,Math.Min(100,f.Level));duration.Value=Math.Max(100,Math.Min(2000,f.Ms));chosen.Clear();foreach(int k in f.Keys)chosen.Add(k);view.Invalidate();}
  string Enc(string s){return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));}
  string Dec(string s){return Encoding.UTF8.GetString(Convert.FromBase64String(s));}
  void Save(){SaveFileDialog d=new SaveFileDialog{Filter="AJAZZ Animation (*.anim)|*.anim",FileName="MyAnimation.anim"};if(d.ShowDialog()!=DialogResult.OK)return;StringBuilder b=new StringBuilder("AJAZZANIM|1\n");foreach(Frame f in seq)b.AppendLine(Enc(f.Name)+"|"+f.Ms+"|"+f.Level+"|"+Enc(f.Effect)+"|"+String.Join(",",f.Keys.ToArray()));File.WriteAllText(d.FileName,b.ToString(),Encoding.UTF8);status.Text="  Сохранено: "+Path.GetFileName(d.FileName);}
  void Open(){OpenFileDialog d=new OpenFileDialog{Filter="AJAZZ Animation (*.anim)|*.anim"};if(d.ShowDialog()!=DialogResult.OK)return;try{string[] lines=File.ReadAllLines(d.FileName,Encoding.UTF8);if(lines.Length==0||lines[0]!="AJAZZANIM|1")throw new Exception("Неизвестный формат");List<Frame> tmp=new List<Frame>();for(int i=1;i<lines.Length;i++){string[] p=lines[i].Split('|');if(p.Length<5)continue;Frame f=new Frame{Name=Dec(p[0]),Ms=int.Parse(p[1]),Level=int.Parse(p[2]),Effect=Dec(p[3])};foreach(string q in p[4].Split(',')){int n;if(int.TryParse(q,out n)&&n>=0&&n<82)f.Keys.Add(n);}tmp.Add(f);}if(tmp.Count==0)throw new Exception("В файле нет кадров");seq=tmp;RefreshList();list.SelectedIndex=0;status.Text="  Проект открыт.";}catch(Exception ex){MessageBox.Show(ex.Message,"AJAZZ CONTROL");}}
 }
 class Preview:Control{
  Func<HashSet<int>> chosen;Func<string> mode;Func<int> bright,speed,tick;List<Rectangle> keys=new List<Rectangle>();
  public Preview(Func<HashSet<int>>a,Func<string>b,Func<int>c,Func<int>d,Func<int>e){chosen=a;mode=b;bright=c;speed=d;tick=e;DoubleBuffered=true;BackColor=Color.FromArgb(21,26,33);Build();Resize+=delegate{Build();Invalidate();};}
  void Build(){keys.Clear();int w=34,h=28,g=4,y=8;int[] count={15,15,14,13,9,16};for(int r=0;r<count.Length;r++){int x=8+(r==1?8:r==2?14:r==3?22:r==4?34:0);for(int c=0;c<count[r];c++){int ww=w;if(r==4&&c==4)ww=70;if(r==5&&c==0)ww=48;keys.Add(new Rectangle(x,y+r*(h+g),ww,h));x+=ww+g;}}while(keys.Count<82)keys.Add(new Rectangle(0,0,1,1));float scale=Math.Min((Width-16f)/690f,(Height-30f)/190f);if(scale<=0)scale=1;for(int i=0;i<keys.Count;i++){Rectangle q=keys[i];keys[i]=new Rectangle((int)(q.X*scale),(int)(q.Y*scale),(int)(q.Width*scale),(int)(q.Height*scale));}}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;for(int i=0;i<keys.Count;i++){Rectangle r=keys[i];if(r.Width<2)continue;double v=Intensity(i);int a=(int)(18+v*220);if(chosen().Contains(i))a=Math.Min(255,a+25);using(Brush b=new SolidBrush(Color.FromArgb(a,238,244,250)))g.FillRound(r,5,b);using(Pen p=new Pen(chosen().Contains(i)?Color.FromArgb(140,207,255):Color.FromArgb(65,77,91)))g.DrawRound(r,5,p);using(Brush t=new SolidBrush(Color.FromArgb(35,45,56)))g.DrawString(Label(i),Font,t,r);}}
  double Intensity(int i){double t=tick()*speed()/500.0,v=bright()/100.0;string m=mode();if(m=="Постоянное свечение")return v;if(m=="Дыхание")return v*(.12+.88*(.5+.5*Math.Sin(t)));if(m=="Волна слева направо")return v*(.08+.92*(.5+.5*Math.Sin(t-i*.23)));if(m=="Волна справа налево")return v*(.08+.92*(.5+.5*Math.Sin(t+i*.23)));if(m=="Пульс выбранных клавиш")return chosen().Contains(i)?v*(.15+.85*(.5+.5*Math.Sin(t*1.5))):.02;if(m=="Мерцание")return v*(.15+.85*Math.Abs(Math.Sin(t*1.7+i*12.98)));return v*.5;}
  string Label(int i){if(i<26)return ((char)('A'+i)).ToString();if(i<36)return "F"+(i-25);if(i<46)return "K"+(i-35);return "•";}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);for(int i=0;i<keys.Count;i++)if(keys[i].Contains(e.Location)){if(chosen().Contains(i))chosen().Remove(i);else chosen().Add(i);Invalidate();break;}}
 }
 static class PaintExt{
  public static void FillRound(this Graphics g,Rectangle r,int d,Brush b){using(GraphicsPath p=Path(r,d))g.FillPath(b,p);}
  public static void DrawRound(this Graphics g,Rectangle r,int d,Pen p){using(GraphicsPath q=Path(r,d))g.DrawPath(p,q);}
  static GraphicsPath Path(Rectangle r,int d){GraphicsPath p=new GraphicsPath();int z=d*2;p.AddArc(r.X,r.Y,z,z,180,90);p.AddArc(r.Right-z,r.Y,z,z,270,90);p.AddArc(r.Right-z,r.Bottom-z,z,z,0,90);p.AddArc(r.X,r.Bottom-z,z,z,90,90);p.CloseFigure();return p;}
 }
}