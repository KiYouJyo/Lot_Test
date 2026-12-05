using Microsoft.UI.Xaml;
namespace LotTest.App;
public partial class App:Application {
    Window? window;
    public App(){InitializeComponent();}
    protected override void OnLaunched(LaunchActivatedEventArgs args){var w=new MainWindow();window=w;w.Activate();
        string? report=Environment.GetEnvironmentVariable("LOTTEST_UI_SMOKE_REPORT");
        string? fixture=Environment.GetEnvironmentVariable("LOTTEST_UI_SMOKE_DXF");
        if(!string.IsNullOrWhiteSpace(report)&&!string.IsNullOrWhiteSpace(fixture)){
            w.DispatcherQueue.TryEnqueue(async()=>{
                try{await Task.Delay(1000);File.WriteAllText(report,await w.RunUiSmoke(fixture));}
                catch(Exception ex){File.WriteAllText(report,"FAIL "+ex);}
                finally{w.Close();}
            });
        }}
}

