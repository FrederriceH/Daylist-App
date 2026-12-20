using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace Daylist {
 public partial class Widget : Window {
  readonly Store store;
  readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(20)};
  readonly Forms.NotifyIcon tray;
  readonly Dictionary<string,string> colours=new Dictionary<string,string>{{"Personal","#91B7E5"},{"KidZone","#E3BC79"},{"Tech","#79CDBB"},{"Production","#C4A5E9"},{"Other","#AEBAC4"}};
  string view="Today",projectId="", displayDate="";
  bool expanded, close;
  Item editing;
  TextBlock cloudStatus;
  public Widget(Store store) {
   this.store=store; InitializeComponent();
   Category.ItemsSource=Store.Categories;Category.SelectedIndex=0; EditCategory.ItemsSource=Store.Categories;EditMode.ItemsSource=new[]{"scheduled","draft","backlog"};
   var wa=SystemParameters.WorkArea; Width=Math.Min(570,Math.Max(315,wa.Width*.367));Height=Math.Min(wa.Height-24,wa.Height*.90); Left=wa.Right-Width-18;Top=wa.Top+(wa.Height-Height)/2;
   Expand.Click+=(s,e)=>{if(expanded)Collapse();else {expanded=true;Render();}};
   TodayBtn.Click+=(s,e)=>ChangeView("Today");ProjectsBtn.Click+=(s,e)=>ChangeView("Projects");DraftsBtn.Click+=(s,e)=>ChangeView("Drafts");LaterBtn.Click+=(s,e)=>ChangeView("Later");PhoneBtn.Click+=(s,e)=>ChangeView("Sync");
   AddBtn.Click+=(s,e)=>Add();ProjectAddBtn.Click+=(s,e)=>Add();BackBtn.Click+=(s,e)=>{projectId="";EndEdit();Render();};
   TaskInput.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){Add();e.Handled=true;}};
   CancelEdit.Click+=(s,e)=>{EndEdit();Render();}; SaveEdit.Click+=(s,e)=>Save(); DeleteEdit.Click+=(s,e)=>{if(editing!=null && MessageBox.Show(this,"Delete this task permanently?","Daylist",MessageBoxButton.YesNo,MessageBoxImage.Warning)==MessageBoxResult.Yes)Run(()=>{store.Delete(editing);EndEdit();});};
   Deactivated+=(s,e)=>{if(editing==null)Collapse();};
   Closing+=(s,e)=>{if(!close){e.Cancel=true;Hide();}};
   tray=new Forms.NotifyIcon{Icon=System.Drawing.SystemIcons.Application,Text="Daylist",Visible=true,ContextMenuStrip=new Forms.ContextMenuStrip()};
   tray.ContextMenuStrip.Items.Add("Show Daylist",null,(s,e)=>ShowWidget());tray.ContextMenuStrip.Items.Add("Hide Daylist",null,(s,e)=>Hide());var pin=new Forms.ToolStripMenuItem("Always on top"){CheckOnClick=true,Checked=Topmost};pin.CheckedChanged+=(s,e)=>{Topmost=pin.Checked;};tray.ContextMenuStrip.Items.Add(pin);tray.ContextMenuStrip.Items.Add("Exit Daylist",null,(s,e)=>{close=true;timer.Stop();tray.Visible=false;tray.Dispose();Application.Current.Shutdown();});tray.DoubleClick+=(s,e)=>ShowWidget();
   timer.Tick+=async(s,e)=>await Refresh();Loaded+=async(s,e)=>{Render();timer.Start();await Refresh();};
  }
  public void ShowWidget(){Show();WindowState=WindowState.Normal;Activate();Render();}
  void ChangeView(string v){view=v;projectId="";EndEdit();TaskInput.Clear();Render();}
  void Collapse(){expanded=false;view="Today";projectId="";EndEdit();Render();}
  void EndEdit(){editing=null;Editor.Visibility=Visibility.Collapsed;}
  async System.Threading.Tasks.Task Refresh(){long revision=store.Data.revision; await store.Sync(); if(revision!=store.Data.revision || displayDate!=Store.Today){if(view!="Sync")Render();} if(cloudStatus!=null)cloudStatus.Text=store.Status;}
  void Run(Action action){try{action();Status.Text="";Render();}catch(Exception e){Status.Text=e.Message;}}
  static Brush B(string s)=>(Brush)new BrushConverter().ConvertFromString(s);
  static TextBlock Text(string t,double size,string colour)=>new TextBlock{Text=t,FontSize=size,Foreground=B(colour),TextWrapping=TextWrapping.Wrap};
  void Section(string s){var t=Text(s,12,"#AABAC6");t.FontWeight=FontWeights.SemiBold;t.Margin=new Thickness(0,13,0,5);Items.Children.Add(t);}
  void Empty(string s){var t=Text(s,15,"#AABAC6");t.Margin=new Thickness(0,10,0,0);Items.Children.Add(t);}
  Button ButtonFor(string text,Action action){var b=new Button{Content=text,Padding=new Thickness(8,5,8,5),Margin=new Thickness(4,0,0,0),VerticalAlignment=VerticalAlignment.Center};b.Click+=(s,e)=>action();return b;}
  Project GetProject(string id)=>store.Data.projects.FirstOrDefault(p=>p.id==id);
  void TaskRow(Item t){
   var border=new Border{CornerRadius=new CornerRadius(9),Background=B("#24323B"),Padding=new Thickness(9),Margin=new Thickness(0,0,0,6)};var dock=new DockPanel();border.Child=dock;
   var check=ButtonFor(t.done?"✓":"○",()=>Run(()=>{var a=store.Clone(t);a.done=!a.done;a.doneDate=a.done?Store.Today:"";store.Put(a);}));
   check.Width=34;check.Height=34;check.Margin=new Thickness(0,0,9,0);check.FontSize=20;check.Background=B(t.done?"#266C5B":"#46545F");check.ToolTip=t.done?"Mark incomplete":"Mark complete";DockPanel.SetDock(check,Dock.Left);dock.Children.Add(check);
   if(expanded){
    var edit=ButtonFor("···",()=>Edit(t)); edit.ToolTip="Edit, schedule, or delete";DockPanel.SetDock(edit,Dock.Right);dock.Children.Add(edit);
    if(!t.done&&(t.mode!="scheduled"||StringComparer.Ordinal.Compare(t.date,Store.Today)>0)){var today=ButtonFor("Today",()=>Run(()=>{var a=store.Clone(t);a.date=Store.Today;a.mode="scheduled";store.Put(a);}));DockPanel.SetDock(today,Dock.Right);dock.Children.Add(today);}
   }
   var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};var title=Text(t.title,16,t.done?"#AABAC6":"#F3F6F8");if(t.done)title.TextDecorations=TextDecorations.Strikethrough;stack.Children.Add(title);
   string meta=t.category;var p=GetProject(t.project);if(p!=null)meta+="  ·  "+p.title;else if(t.project!="")meta+="  ·  Unavailable project";
   if(t.mode=="scheduled"&&StringComparer.Ordinal.Compare(t.date,Store.Today)>0)meta+="  ·  "+t.date;if(t.mode=="scheduled"&&!t.done&&StringComparer.Ordinal.Compare(t.date,Store.Today)<0)meta+="  ·  Carried over";
   var sub=Text(meta,12,colours[t.category]);sub.Margin=new Thickness(0,3,0,0);stack.Children.Add(sub);dock.Children.Add(stack);Items.Children.Add(border);
  }
  void ProjectRow(Project p){var b=ButtonFor(p.title+"   ·   "+store.Data.tasks.Count(t=>t.project==p.id&&!t.done)+" open",()=>{projectId=p.id;Category.SelectedItem=p.category;Render();});b.HorizontalContentAlignment=HorizontalAlignment.Left;b.HorizontalAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(12);b.Margin=new Thickness(0,0,0,6);Items.Children.Add(b);}
  void Edit(Item t){
   editing=store.Clone(t);expanded=true;Render();Editor.Visibility=Visibility.Visible;EditTitle.Text=t.title;EditCategory.SelectedItem=t.category;EditMode.SelectedItem=t.mode;
   EditDate.SelectedDate=DateTime.TryParseExact(t.date,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d)?d:DateTime.Today;
   EditProject.ItemsSource=new[]{new Project{id="",title="No project"}}.Concat(store.Data.projects);EditProject.SelectedValue=t.project;EditTitle.Focus();
  }
  void Save(){if(editing==null)return;Run(()=>{var t=store.Clone(editing);t.title=EditTitle.Text;t.category=(string)EditCategory.SelectedItem;t.mode=(string)EditMode.SelectedItem;t.date=EditDate.SelectedDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)??"";t.project=(string)EditProject.SelectedValue??"";store.Put(t);EndEdit();});}
  void Add(){if(String.IsNullOrWhiteSpace(TaskInput.Text)){TaskInput.Focus();return;}Run(()=>{
   string category=(string)Category.SelectedItem;
   if(view=="Projects"&&projectId=="")store.Put(new Project{title=TaskInput.Text,category=category});
   else {var item=new Item{title=TaskInput.Text,category=category,mode="scheduled",date=Store.Today};
    if(view=="Drafts"){item.mode="draft";item.date="";} else if(view=="Later"){item.date=DateTime.Today.AddDays(1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}else if(view=="Projects"){item.mode="backlog";item.date="";item.project=projectId;}
    store.Put(item);}
   TaskInput.Clear();TaskInput.Focus();
  });}
  void Render(){
   displayDate=Store.Today;Items.Children.Clear();cloudStatus=null;Nav.Visibility=expanded?Visibility.Visible:Visibility.Collapsed;Quick.Visibility=expanded&&view!="Sync"?Visibility.Visible:Visibility.Collapsed;Expand.Content=expanded?"−":"···";Heading.Text=view;
   ProjectAddBtn.Visibility=Visibility.Collapsed;BackBtn.Visibility=Visibility.Collapsed;AddBtn.Visibility=Visibility.Visible;AddBtn.Content="+ Add";
   var all=store.Data.tasks;var pending=all.Where(t=>t.mode=="scheduled"&&!t.done&&StringComparer.Ordinal.Compare(t.date,Store.Today)<=0).ToList();var done=all.Where(t=>t.mode=="scheduled"&&t.done&&t.doneDate==Store.Today).ToList();
   Subheading.Text=DateTime.Today.ToString("dddd, d MMMM")+"  ·  "+pending.Count+" remaining";
   switch(view){
    case "Today": if(pending.Count==0)Empty("All caught up for today.");foreach(var t in pending)TaskRow(t);if(done.Count>0){Section("COMPLETED  ·  "+done.Count);foreach(var t in done)TaskRow(t);}break;
    case "Drafts":AddBtn.Content="+ Draft";var drafts=all.Where(t=>t.mode=="draft"&&!t.done).ToList();if(drafts.Count==0)Empty("Capture something to remember.");foreach(var t in drafts)TaskRow(t);break;
    case "Later":AddBtn.Content="+ Tomorrow";var later=all.Where(t=>t.mode=="scheduled"&&!t.done&&StringComparer.Ordinal.Compare(t.date,Store.Today)>0).GroupBy(t=>t.date).OrderBy(g=>g.Key).ToList();if(later.Count==0)Empty("No upcoming tasks.");foreach(var g in later){Section(g.Key);foreach(var t in g)TaskRow(t);}break;
    case "Projects":
     var p=GetProject(projectId);if(p==null){projectId="";ProjectAddBtn.Visibility=Visibility.Visible;AddBtn.Visibility=Visibility.Collapsed;if(store.Data.projects.Count==0)Empty("Create a project.");foreach(var a in store.Data.projects)ProjectRow(a);}
     else {Heading.Text=p.title;BackBtn.Visibility=Visibility.Visible;AddBtn.Content="+ Subtask";var list=all.Where(t=>t.project==p.id).ToList();if(list.Count==0)Empty("Add subtasks, then schedule them.");foreach(var group in list.GroupBy(t=>t.done?"COMPLETED":t.mode=="backlog"?"UNSCHEDULED":t.mode.ToUpperInvariant()).OrderBy(g=>g.Key=="COMPLETED"?1:0)){Section(group.Key);foreach(var t in group)TaskRow(t);}}break;
    case "Sync":
     Section("GITHUB SYNC");Empty("Sync with your phone using your private GitHub repository.");cloudStatus=Text(store.Status,15,"#79CDBB");cloudStatus.Margin=new Thickness(0,8,0,8);Items.Children.Add(cloudStatus);
     Section("FINE-GRAINED ACCESS TOKEN");var password=new PasswordBox{Padding=new Thickness(8),Margin=new Thickness(0,0,0,8)};Items.Children.Add(password);
     Items.Children.Add(ButtonFor("Connect GitHub",()=>{if(password.Password.Length==0)return;Run(()=>store.Configure(password.Password));password.Clear();_ = Refresh();}));
     Items.Children.Add(ButtonFor("Disconnect",()=>Run(()=>store.Configure(""))));Items.Children.Add(ButtonFor("Open iPhone web app",()=>Run(()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Store.PhoneUrl){UseShellExecute=true}))));
     Empty("Open the web app in Safari, enter a token restricted to Daylist-Sync, then Add to Home Screen.");break;
   }
  }
 }
}
