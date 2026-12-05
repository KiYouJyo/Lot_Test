using Microsoft.UI.Xaml;
namespace LotTest.App;
public partial class App:Application {
    Window? window;
    internal static void Trace(string message){
        try{var file=Environment.GetEnvironmentVariable("LOTTEST_UI_SMOKE_TRACE");if(!string.IsNullOrWhiteSpace(file))File.AppendAllText(file,DateTime.Now.ToString("O")+" "+message+Environment.NewLine);}catch{}
    }
    public App(){
        Trace("App constructor");
        AppDomain.CurrentDomain.UnhandledException+=(_,e)=>Trace("CLR unhandled: "+e.ExceptionObject);
        UnhandledException+=(_,e)=>Trace("XAML unhandled: "+e.Message+" "+e.Exception);
        InitializeComponent();Trace("App initialized");
    }
    protected override void OnLaunched(LaunchActivatedEventArgs args){
        string? report=Environment.GetEnvironmentVariable("LOTTEST_UI_SMOKE_REPORT");
        string? fixture=Environment.GetEnvironmentVariable("LOTTEST_UI_SMOKE_DXF");
        try{
            Trace("OnLaunched: constructing window");var w=new MainWindow();window=w;Trace("window constructed");w.Activate();Trace("window activated");
            if(!string.IsNullOrWhiteSpace(report)&&!string.IsNullOrWhiteSpace(fixture)){
                w.DispatcherQueue.TryEnqueue(async()=>{
                    try{await Task.Delay(1200);Trace("smoke started");File.WriteAllText(report,await w.RunUiSmoke(fixture));}
                    catch(Exception ex){Trace(ex.ToString());File.WriteAllText(report,"FAIL "+ex);}
                    finally{w.Close();}
                });
            }
        }catch(Exception ex){Trace("startup: "+ex);if(!string.IsNullOrWhiteSpace(report)){File.WriteAllText(report,"FAIL startup "+ex);Exit();}else throw;}
    }
}
