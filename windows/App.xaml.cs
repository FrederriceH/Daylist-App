using System;
using System.Threading;
using System.Windows;
namespace Daylist {
 public partial class App : Application {
  Mutex instance; EventWaitHandle showEvent; RegisteredWaitHandle registration;
  protected override void OnStartup(StartupEventArgs e) {
   base.OnStartup(e);
   if (e.Args.Length == 1 && e.Args[0] == "--self-test") { try { Store.SelfTest(); Shutdown(0); } catch { Shutdown(1); } return; }
   bool first;
   instance = new Mutex(true, @"Local\DaylistDesktop", out first);
   showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\DaylistShow");
   if (!first) { showEvent.Set(); Shutdown(); return; }
   try {
    var widget = new Widget(new Store()); MainWindow = widget;
    registration = ThreadPool.RegisterWaitForSingleObject(showEvent, (s,t) => Dispatcher.BeginInvoke(new Action(widget.ShowWidget)), null, -1, false);
    widget.Show();
   } catch(Exception ex) { MessageBox.Show(ex.Message, "Daylist", MessageBoxButton.OK, MessageBoxImage.Error); Shutdown(1); }
  }
  protected override void OnExit(ExitEventArgs e) { registration?.Unregister(null); showEvent?.Dispose(); instance?.Dispose(); base.OnExit(e); }
 }
}
