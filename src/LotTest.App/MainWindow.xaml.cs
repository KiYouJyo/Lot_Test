using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.UI.Xaml.Input;
using Windows.Storage.Pickers;
using WinRT.Interop;
using LotTest.Core;
using Geometry=LotTest.Core.Geometry;
using LotTest.Export;
using WPoint=Windows.Foundation.Point;
using WColor=Windows.UI.Color;

namespace LotTest.App;
public sealed class MainWindow:Window{
    readonly Grid Root=new();
    Site? site;Constraints constraints=new();Scheme[] schemes=[];Scheme? selected;CancellationTokenSource? cts;int generation;
    readonly Stack<Constraints> undo=new(),redo=new();
    readonly Grid shell=new(),workspace=new(),middle=new();
    readonly StackPanel left=new(){Spacing=10},right=new(){Spacing=12},candidates=new(){Orientation=Orientation.Horizontal,Spacing=10};
    readonly Canvas viewport=new();readonly Grid viewHost=new();WebView2? gpuView;bool gpuReady=false,gpuFailed=false;int gpuTriangles=0,gpuBuildingCount=-1;readonly ScrollViewer comparison=new(){Visibility=Visibility.Collapsed};
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap,FontSize=13};
    readonly NumberBox target=Num("目标容积率",2.5,.1,10,.1),far=Num("容积率上限",2.5,.1,10,.1),coverage=Num("建筑密度上限（%）",30,1,100,1),height=Num("建筑限高（m）",54,3,200,3),spacing=Num("最小净距（m）",12,.1,100,1),north=Num("北向角（°）",90,0,360,15);
    readonly ComboBox zone=new(){Header="建筑气候区",ItemsSource=new[]{"未选择","I","II","III","IV","V","VI","VII"},SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch};
    readonly CheckBox confirmed=new(){Content="已确认项目规划条件"};
    readonly CheckBox block=new(){Content="按居住街坊指标预筛",IsChecked=true};
    readonly CheckBox dense=new(){Content="低层 / 多层高密度"};
    readonly NumberBox latitude=Num("估算纬度（留空用分区代表值）",double.NaN,0,60,.5);
    readonly ComboBox population=new(){Header="城区/镇区人口",ItemsSource=new[]{"未知（按较严估算）","50 万及以上","不足 50 万"},SelectedIndex=0};
    readonly CheckBox sunScreen=new(){Content="仅保留日照估算达标候选"};
    readonly DispatcherTimer liveTimer=new(){Interval=TimeSpan.FromMilliseconds(400)};
    readonly Expander advancedSettings=new(){Header="其他项目条件",HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch};
    readonly Slider targetSlider=new(){Minimum=.1,Maximum=5,StepFrequency=.1,Value=2.5};
    readonly Button generate=new(){Content="生成方案",HorizontalAlignment=HorizontalAlignment.Stretch};
    readonly Button cancel=new(){Content="取消",IsEnabled=false};
    bool is3d=true,showEdges=false,syncing=false;int edge=-1;double viewAngle=-35,zoom=1;
    public MainWindow(){App.Trace("MainWindow fields initialized");Content=Root;App.Trace("window content initialized");Title="Lot_Test · 住宅强排";Build();App.Trace("workspace constructed");try{AppWindow.Resize(new Windows.Graphics.SizeInt32(1440,900));}catch(Exception ex){App.Trace("window resize: "+ex.Message);}Closed+=(_,__)=>{cts?.Cancel();try{gpuView?.Close();}catch{}};}
    static NumberBox Num(string title,double value,double min,double max,double step)=>new(){Header=title,Value=value,Minimum=min,Maximum=max,SmallChange=step,SpinButtonPlacementMode=NumberBoxSpinButtonPlacementMode.Compact,HorizontalAlignment=HorizontalAlignment.Stretch};
    static TextBlock T(string text,double size=14)=>new(){Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap};
    static SolidColorBrush Brush(byte r,byte g,byte b)=>new(WColor.FromArgb(255,r,g,b));
    static Button Btn(string text,Action action){var b=new Button{Content=text};b.Click+=(_,__)=>action();return b;}
    static Border Panel(UIElement child)=>new(){Child=child,Padding=new Thickness(16),CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1),BorderBrush=Brush(224,224,224)};
    static void At(Grid g,FrameworkElement v,int r,int c){Grid.SetRow(v,r);Grid.SetColumn(v,c);g.Children.Add(v);}
    void Build(){
        Root.Children.Add(shell);shell.RowDefinitions.Add(new(){Height=GridLength.Auto});shell.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});shell.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var bar=new StackPanel{Orientation=Orientation.Horizontal,Spacing=10,Padding=new Thickness(12)};
        bar.Children.Add(T("住宅强排",19));bar.Children.Add(Btn("导入 DXF",()=>_ = Import()));bar.Children.Add(Btn("打开工程",()=>_ = Open()));bar.Children.Add(Btn("保存",()=>_ = Save()));bar.Children.Add(Btn("撤销条件",Undo));bar.Children.Add(Btn("重做条件",Redo));bar.Children.Add(Btn("工作台",()=>ToggleCompare(false)));bar.Children.Add(Btn("方案比较",()=>ToggleCompare(true)));bar.Children.Add(Btn("导出",()=>_ = Export()));
        At(shell,bar,0,0);At(shell,workspace,1,0);At(shell,comparison,1,0);
        At(shell,new Border{Padding=new Thickness(12,6,12,6),Child=status},2,0);
        workspace.Margin=new Thickness(12,0,12,0);workspace.ColumnSpacing=12;
        workspace.ColumnDefinitions.Add(new(){Width=new GridLength(290)});workspace.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});workspace.ColumnDefinitions.Add(new(){Width=new GridLength(270)});
        At(workspace,Panel(new ScrollViewer{Content=left}),0,0);At(workspace,middle,0,1);At(workspace,Panel(new ScrollViewer{Content=right}),0,2);
        middle.RowSpacing=12;middle.RowDefinitions.Add(new(){Height=GridLength.Auto});middle.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});middle.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var viewbar=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8};viewbar.Children.Add(Btn("二维",()=>{is3d=false;Draw();}));viewbar.Children.Add(Btn("三维",()=>{is3d=true;showEdges=false;Draw();}));viewbar.Children.Add(Btn("旋转",()=>{viewAngle+=30;if(gpuReady)gpuView!.CoreWebView2.PostWebMessageAsJson("{\"type\":\"rotate\"}");Draw();}));viewbar.Children.Add(Btn("适应窗口",()=>{zoom=1;if(gpuReady)gpuView.CoreWebView2.PostWebMessageAsJson("{\"type\":\"reset\"}");Draw();}));At(middle,viewbar,0,0);
        viewport.Background=Brush(247,249,250);viewport.SizeChanged+=(_,__)=>Draw();viewport.PointerWheelChanged+=(_,e)=>{zoom=Math.Clamp(zoom*Math.Pow(1.1,e.GetCurrentPoint(viewport).Properties.MouseWheelDelta/120.0),.4,4);Draw();e.Handled=true;};viewHost.Children.Add(viewport);At(middle,viewHost,1,0);Root.Loaded+=async(_,__)=>await InitGpu();
        At(middle,new ScrollViewer{HorizontalScrollMode=ScrollMode.Enabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollMode=ScrollMode.Disabled,Content=candidates},2,0);
        generate.Click+=async(_,__)=>{liveTimer.Stop();await Run();};cancel.Click+=(_,__)=>cts?.Cancel();
        liveTimer.Tick+=(_,__)=>{liveTimer.Stop();if(site!=null&&selected!=null&&!showEdges)_=Run();};
        targetSlider.ValueChanged+=(_,e)=>{if(!syncing){target.Value=e.NewValue;if(selected!=null&&!showEdges){liveTimer.Stop();liveTimer.Start();}}};target.ValueChanged+=(_,e)=>{if(double.IsFinite(e.NewValue)&&!syncing){syncing=true;targetSlider.Value=Math.Clamp(e.NewValue,.1,5);syncing=false;}};
        BuildLeft();UpdateRight();status.Text="导入一条闭合 DXF 地块边界开始；当前为概念找形工具。";
    }
    void BuildLeft(){
        left.Children.Clear();left.Children.Add(T("项目条件",20));left.Children.Add(T(site==null?"尚未导入地块":$"用地面积  {site.Area:N0} m²",17));
        left.Children.Add(zone);left.Children.Add(target);left.Children.Add(targetSlider);left.Children.Add(height);
        if(advancedSettings.Content==null){var advanced=new StackPanel{Spacing=10};advanced.Children.Add(block);advanced.Children.Add(dense);advanced.Children.Add(north);advanced.Children.Add(far);advanced.Children.Add(coverage);advanced.Children.Add(spacing);advanced.Children.Add(confirmed);advanced.Children.Add(latitude);advanced.Children.Add(population);advanced.Children.Add(sunScreen);advancedSettings.Content=advanced;}
        left.Children.Add(advancedSettings);
        left.Children.Add(Btn("编辑边界与退线",()=>{if(site==null)return;showEdges=true;is3d=false;edge=0;UpdateRight();Draw();}));
        left.Children.Add(generate);left.Children.Add(cancel);
    }
    Constraints ReadConstraints()=>new(target.Value,far.Value,coverage.Value/100,height.Value,spacing.Value,zone.SelectedItem?.ToString()??"未选择",confirmed.IsChecked==true,block.IsChecked==true,dense.IsChecked==true,double.IsFinite(latitude.Value)?latitude.Value:null,population.SelectedIndex==0?null:population.SelectedIndex==1,sunScreen.IsChecked==true);
    void WriteConstraints(Constraints c){syncing=true;target.Value=c.TargetFar;targetSlider.Value=Math.Clamp(c.TargetFar,.1,5);far.Value=c.FarLimit;height.Value=c.HeightLimit;coverage.Value=c.CoverageLimit*100;spacing.Value=c.Spacing;zone.SelectedItem=c.Zone;confirmed.IsChecked=c.Confirmed;block.IsChecked=c.ResidentialBlock;dense.IsChecked=c.HighDensity;latitude.Value=c.Latitude??double.NaN;population.SelectedIndex=c.PopulationAtLeast500k==null?0:c.PopulationAtLeast500k==true?1:2;sunScreen.IsChecked=c.SunlightScreen;syncing=false;}
    void Undo(){if(undo.Count==0||cts!=null)return;redo.Push(constraints);var desired=undo.Pop();WriteConstraints(desired);_ = Run(false);}
    void Redo(){if(redo.Count==0||cts!=null)return;undo.Push(constraints);var desired=redo.Pop();WriteConstraints(desired);_ = Run(false);}
    async Task Run(bool record=true){
        if(site==null){status.Text="请先导入地块。";return;}
        try{
            var next=ReadConstraints();Rules.Validate(next);var previous=constraints;
            if(!double.IsFinite(north.Value))throw new ArgumentException("北向无效");
            var snapshot=site with{NorthDegrees=north.Value};var c=next;
            cts?.Cancel();var local=new CancellationTokenSource();cts=local;int id=++generation;cancel.IsEnabled=true;status.Text="正在生成候选方案…";
            try{var result=await Task.Run(()=>Solver.Generate(snapshot,c,42,local.Token),local.Token);
                if(id!=generation)return;if(local.IsCancellationRequested){WriteConstraints(constraints);north.Value=site.NorthDegrees;status.Text="生成已取消，保留旧方案";return;}if(record&&next!=previous){undo.Push(previous);redo.Clear();}site=snapshot;constraints=next;schemes=result.Schemes;selected=schemes.FirstOrDefault();showEdges=false;status.Text=result.Message+"；"+schemes.Length+" 个候选";Refresh();}
            catch(OperationCanceledException){if(id==generation){WriteConstraints(constraints);north.Value=site.NorthDegrees;status.Text="生成已取消，保留旧方案";};}
            finally{if(ReferenceEquals(cts,local)){cancel.IsEnabled=false;cts=null;}local.Dispose();}
        }catch(Exception ex){status.Text=ex.Message;}
    }
    async Task<Windows.Storage.StorageFile?> PickOpen(string ext){var p=new FileOpenPicker();InitializeWithWindow.Initialize(p,WindowNative.GetWindowHandle(this));p.FileTypeFilter.Add(ext);return await p.PickSingleFileAsync();}
    async Task<Windows.Storage.StorageFile?> PickSave(string label,string ext){var p=new FileSavePicker();InitializeWithWindow.Initialize(p,WindowNative.GetWindowHandle(this));p.SuggestedFileName="Lot_Test";p.FileTypeChoices.Add(label,new List<string>{ext});return await p.PickSaveFileAsync();}
    async Task Import(){try{
        var f=await PickOpen(".dxf");if(f==null)return;Site loaded;
        try{loaded=Dxf.Read(f.Path);}catch(FormatException ex) when(ex.Message.Contains("单位")){
            var unit=new ComboBox{ItemsSource=new[]{"米","毫米","厘米","英尺","英寸"},SelectedIndex=0};
            var d=new ContentDialog{Title="确认 DXF 单位",Content=unit,PrimaryButtonText="导入",CloseButtonText="取消",XamlRoot=Root.XamlRoot};
            if(await d.ShowAsync()!=ContentDialogResult.Primary)return;loaded=Dxf.Read(f.Path,new[]{1d,.001,.01,.3048,.0254}[unit.SelectedIndex]);}
        cts?.Cancel();cts=null;generation++;cancel.IsEnabled=false;site=loaded;constraints=new Constraints(ResidentialBlock:true);WriteConstraints(constraints);north.Value=loaded.NorthDegrees;undo.Clear();redo.Clear();schemes=[];selected=null;edge=0;showEdges=true;is3d=false;ToggleCompare(false);BuildLeft();Refresh();status.Text="地块已导入。点击边线设置退线；未确认条件仅用于假设测算。";
    }catch(Exception ex){status.Text="导入失败："+ex.Message;}}
    async Task Open(){try{var f=await PickOpen(".lottest");if(f==null)return;var p=ProjectStore.Load(f.Path);cts?.Cancel();generation++;cancel.IsEnabled=false;site=p.Site;undo.Clear();redo.Clear();constraints=p.Constraints;schemes=p.Schemes;selected=schemes.FirstOrDefault(s=>s.Id==p.SelectedId)??schemes.FirstOrDefault();north.Value=site.NorthDegrees;WriteConstraints(constraints);showEdges=false;BuildLeft();Refresh();status.Text="工程已打开";}catch(Exception ex){status.Text=ex.Message;}}
    async Task Save(){if(site==null)return;try{var f=await PickSave("Lot_Test 工程",".lottest");if(f!=null){ProjectStore.Save(f.Path,new(1,site,constraints,schemes,selected?.Id));status.Text="工程已保存";}}catch(Exception ex){status.Text=ex.Message;}}
    async Task Export(){if(site==null||selected==null){status.Text="请先生成并选择方案";return;}try{
        var siteSnapshot=site;var schemeSnapshot=selected;var format=new ComboBox{ItemsSource=new[]{"DXF · AutoCAD","3DM · Rhino","DAE · SketchUp 交换","SKP · SketchUp（需 SDK）"},SelectedIndex=0};
        var original=new CheckBox{Content="保留原始坐标",IsChecked=true};var panel=new StackPanel{Spacing=10};panel.Children.Add(format);panel.Children.Add(original);
        var dialog=new ContentDialog{Title="导出所选方案",Content=panel,PrimaryButtonText="继续",CloseButtonText="取消",XamlRoot=Root.XamlRoot};
        if(await dialog.ShowAsync()!=ContentDialogResult.Primary)return;int kind=format.SelectedIndex;
        if(kind==3&&!SketchUpExport.Available()){status.Text="SKP 需要合法安装的 SketchUp C SDK；请先使用 DXF 或 3DM";return;}
        string ext=new[]{".dxf",".3dm",".dae",".skp"}[kind];var f=await PickSave(ext,ext);if(f==null)return;bool preserve=original.IsChecked==true;
        await Task.Run(()=>{if(kind==0)Dxf.Write(f.Path,siteSnapshot,schemeSnapshot,preserve);else if(kind==1)RhinoExport.Write(f.Path,siteSnapshot,schemeSnapshot,preserve);else if(kind==2)ColladaExport.Write(f.Path,siteSnapshot,schemeSnapshot,preserve);else SketchUpExport.Write(f.Path,siteSnapshot,schemeSnapshot,preserve);});
        status.Text="已导出 "+f.Name;
    }catch(Exception ex){status.Text="导出失败："+ex.Message;}}
    void Refresh(){Draw();UpdateRight();candidates.Children.Clear();foreach(var s in schemes){var p=new StackPanel{Spacing=4};var thumb=new Canvas{Width=132,Height=76,Background=Brush(247,249,250)};Render(thumb,site,s,false,-35,1,false);p.Children.Add(thumb);p.Children.Add(T(s.Id+" · "+s.Family,13));p.Children.Add(T($"容积率 {s.Metrics.Far:F2}",13));var b=new Button{Content=p};b.Click+=(_,__)=>{selected=s;showEdges=false;Refresh();};candidates.Children.Add(b);}if(comparison.Visibility==Visibility.Visible)BuildComparison();}
    void UpdateRight(){right.Children.Clear();
        if(showEdges&&site!=null&&edge>=0&&edge<site.Edges.Length){
            right.Children.Add(T("边界 "+(edge+1),20));var e=site.Edges[edge];
            var adj=new ComboBox{Header="相邻类型",ItemsSource=new[]{"未知","相邻地块","城市道路"},SelectedIndex=(int)e.Adjacent};
            var cls=new ComboBox{Header="道路等级",ItemsSource=new[]{"未知","主干路","次干路","支路"},SelectedIndex=(int)e.RoadClass};
            var basis=new ComboBox{Header="退线基准",ItemsSource=new[]{"用地红线","道路红线"},SelectedIndex=(int)e.Reference};
            var dist=Num("建筑退线（m）",e.Setback,0,200,.5);var offset=Num("道路红线在地块外距离（m）",e.RoadOffset,-100,100,.5);
            var ok=new CheckBox{Content="已确认基准及退线",IsChecked=e.Confirmed};
            foreach(var control in new UIElement[]{adj,cls,basis,dist,offset,ok})right.Children.Add(control);
            right.Children.Add(Btn("应用",()=>{try{if(!double.IsFinite(dist.Value)||!double.IsFinite(offset.Value))throw new ArgumentException("请输入有效距离");var edges=site.Edges.ToArray();edges[edge]=new((Adjacent)adj.SelectedIndex,(RoadClass)cls.SelectedIndex,dist.Value,(ReferenceLine)basis.SelectedIndex,offset.Value,ok.IsChecked==true);cts?.Cancel();cts=null;generation++;cancel.IsEnabled=false;site=site with{Edges=edges};schemes=[];selected=null;Refresh();}catch(Exception ex){status.Text=ex.Message;}}));
            for(int i=0;i<site.Edges.Length;i++){int n=i;right.Children.Add(Btn($"边界 {i+1}   {site.Edges[i].Setback:g} m",()=>{edge=n;UpdateRight();Draw();}));}
            right.Children.Add(Btn("完成",()=>{showEdges=false;UpdateRight();Draw();}));return;
        }
        right.Children.Add(T(selected?.Id??"方案指标",20));if(selected==null)return;var m=selected.Metrics;
        foreach(var (l,v) in new[]{("容积率",m.Far.ToString("F2")),("估算计容面积",$"{m.FloorArea:N0} m²"),("建筑密度",m.Coverage.ToString("P1")),("建筑数量",m.Count+" 栋"),("最高建筑",$"{m.MaxHeight:F1} m")}){right.Children.Add(T(l));right.Children.Add(T(v,25));}
        if(selected.Sunlight is {} solar){right.Children.Add(T("日照估算",16));right.Children.Add(T($"最短 {solar.WorstHours:F1} h / 参考 {solar.Standard.RequiredHours:g} h",20));right.Children.Add(T($"南向立面抽样 {solar.Samples} 点；{solar.FailingSamples} 点不足；纬度 {solar.Latitude:g}°{(solar.LatitudeAssumed?"（代表值）":"")}，不含界外遮挡",13));}
        right.Children.Add(T("形态约束",16));var unresolved=selected.Checks.Count(x=>x.Status==CheckStatus.Unknown||x.Status==CheckStatus.NotImplemented);right.Children.Add(T($"{selected.Checks.Count(x=>x.Status==CheckStatus.Pass)} 项概念检查通过 · {unresolved} 项未核验",14));var ruleDetails=new StackPanel{Spacing=8};foreach(var r in selected.Checks)ruleDetails.Children.Add(T($"{r.Status switch{CheckStatus.Pass=>"通过",CheckStatus.Fail=>"不满足",CheckStatus.NotApplicable=>"不适用",_=>"未核验"}} · {r.Detail}（{r.Source}）",13));right.Children.Add(new Expander{Header="查看检查依据",Content=ruleDetails,HorizontalAlignment=HorizontalAlignment.Stretch});
        right.Children.Add(Btn("比较方案",()=>ToggleCompare(true)));
    }
    void ToggleCompare(bool show){workspace.Visibility=show?Visibility.Collapsed:Visibility.Visible;comparison.Visibility=show?Visibility.Visible:Visibility.Collapsed;if(show)BuildComparison();}
    void BuildComparison(){
        var list=new StackPanel{Spacing=12,Padding=new Thickness(16)};list.Children.Add(T("方案比较",24));
        var sort=new ComboBox{ItemsSource=new[]{"接近目标容积率","建筑密度","最高建筑","建筑数量"},SelectedIndex=0};list.Children.Add(sort);
        var grid=new Grid{ColumnSpacing=12,RowSpacing=12};
        for(int i=0;i<3;i++)grid.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
        void Populate(){
            grid.Children.Clear();grid.RowDefinitions.Clear();int index=0;
            var ordered=sort.SelectedIndex switch{1=>schemes.OrderBy(s=>s.Metrics.Coverage),2=>schemes.OrderBy(s=>s.Metrics.MaxHeight),3=>schemes.OrderBy(s=>s.Metrics.Count),_=>schemes.OrderBy(s=>Math.Abs(s.Metrics.Far-constraints.TargetFar))};
            foreach(var s in ordered){int row=index/3,col=index%3;if(col==0)grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
                var card=new StackPanel{Spacing=12};card.Children.Add(T(s.Id+" · "+s.Family,20));
                var thumb=new Canvas{Height=210,Width=330,Background=Brush(247,249,250)};
                var box=new Viewbox{Stretch=Stretch.Uniform,Child=thumb};Render(thumb,site,s,false,-35,1,false);card.Children.Add(box);
                card.Children.Add(T($"容积率   {s.Metrics.Far:F2}",24));card.Children.Add(T($"建筑密度 {s.Metrics.Coverage:P1}    {s.Metrics.Count} 栋"));
                card.Children.Add(T($"最高建筑 {s.Metrics.MaxHeight:F1} m"));
                card.Children.Add(Btn(selected?.Id==s.Id?"当前方案":"选用方案",()=>{selected=s;ToggleCompare(false);Refresh();}));
                At(grid,Panel(card),row,col);index++;
            }
        }
        sort.SelectionChanged+=(_,__)=>Populate();Populate();list.Children.Add(grid);list.Children.Add(Btn("导出当前方案",()=>_ = Export()));comparison.Content=list;
    }
    internal async Task<string> RunUiSmoke(string fixture){
        var loaded=Dxf.Read(fixture);site=loaded;showEdges=true;is3d=false;edge=0;
        BuildLeft();Refresh();await Task.Delay(150);
        if(viewport.Children.Count<loaded.Boundary.Length)throw new Exception("Boundary view did not draw");
        // Exercise actual boundary and rendering flows with a synthetic project.
        site=loaded with{Edges=Enumerable.Repeat(new EdgeCondition(Setback:5,Confirmed:true,Adjacent:Adjacent.Parcel),loaded.Boundary.Length).ToArray()};
        zone.SelectedItem="III";WriteConstraints(new Constraints(Zone:"III",ResidentialBlock:true));await Run();
        if(selected==null||schemes.Length<2||viewport.Children.Count<3)throw new Exception("Workbench did not render candidate schemes");
        int n=selected.Buildings.Length;ToggleCompare(true);if(comparison.Content==null)throw new Exception("Comparison not populated");ToggleCompare(false);
        is3d=true;showEdges=false;Draw();
        for(int i=0;i<100&&(!gpuReady||gpuBuildingCount!=n)&&!gpuFailed;i++)await Task.Delay(100);
        if(!gpuReady||gpuTriangles<=0||gpuBuildingCount!=n)throw new Exception("WebGL scene not confirmed; fallback only");
        return $"PASS desktop UI startup, boundary editor, 2D viewport, candidates, comparison and WebGL scene ({gpuTriangles} triangles)";
    }
    async Task InitGpu(){
        if(gpuReady||gpuFailed||gpuView!=null)return;
        try{
            App.Trace("WebView2 initializing");gpuView=new WebView2{Visibility=Visibility.Visible};viewHost.Children.Add(gpuView);await gpuView.EnsureCoreWebView2Async();App.Trace("WebView2 initialized");
            gpuView.CoreWebView2.Settings.AreDevToolsEnabled=false;
            gpuView.CoreWebView2.Settings.AreDefaultContextMenusEnabled=false;
            gpuView.CoreWebView2.WebMessageReceived+=(_,e)=>{
                try{using var message=System.Text.Json.JsonDocument.Parse(e.WebMessageAsJson);var root=message.RootElement;
                    switch(root.GetProperty("type").GetString()){
                        case "ready":App.Trace("WebGL ready");gpuReady=true;Draw();break;
                        case "rendered":gpuTriangles=root.GetProperty("triangles").GetInt32();gpuBuildingCount=root.GetProperty("buildings").GetInt32();break;
                        case "error":App.Trace("WebGL error "+root);gpuFailed=true;gpuReady=false;Draw();break;
                    }
                }catch{gpuFailed=true;gpuReady=false;Draw();}
            };
            using var stream=typeof(MainWindow).Assembly.GetManifestResourceStream("LotTest.Viewport3D.html")??throw new IOException("Missing 3D resource");
            using var reader=new StreamReader(stream);gpuView.NavigateToString(await reader.ReadToEndAsync());
        }catch(Exception ex){App.Trace("WebView init failed: "+ex);gpuFailed=true;gpuReady=false;Draw();}
    }
    void Draw(){
        bool gpu=is3d&&!showEdges&&gpuReady&&!gpuFailed&&site!=null;
        if(gpuView!=null)gpuView.Visibility=gpu?Visibility.Visible:Visibility.Collapsed;
        viewport.Visibility=gpu?Visibility.Collapsed:Visibility.Visible;
        if(!gpu){Render(viewport,site,selected,is3d,viewAngle,zoom,showEdges);return;}
        var s=site!;double[] XY(P p)=>[p.X,p.Y];
        var payload=new{type="scene",boundary=s.Boundary.Select(XY),inset=Geometry.Inset(s).Select(XY),buildings=(selected?.Buildings??[]).Select(b=>new{points=b.Footprint.Select(XY),height=b.Height})};
        gpuView.CoreWebView2.PostWebMessageAsJson(System.Text.Json.JsonSerializer.Serialize(payload));
    }
    void MoveBuilding(string id,P delta){
        if(site==null||selected==null||cts!=null)return;
        var arr=selected.Buildings.Select(b=>b.Id==id?b with{Center=b.Center+delta}:b).ToArray();
        var checks=Rules.Evaluate(site,constraints,arr,Geometry.Inset(site));
        if(checks.Any(r=>r.Status==CheckStatus.Fail)){status.Text="调整未应用："+checks.First(r=>r.Status==CheckStatus.Fail).Detail;return;}
        var solar=Sunlight.Estimate(site,constraints,arr);
        if(constraints.SunlightScreen&&solar is not {FailingSamples:0}){status.Text="调整未应用：未满足日照估算筛选条件";return;}
        var changed=selected with{Buildings=arr,Checks=checks,Metrics=Rules.Measure(site,arr),Sunlight=solar};
        schemes=schemes.Select(s=>s.Id==changed.Id?changed:s).ToArray();selected=changed;Refresh();status.Text="楼栋位置已调整（概念校核）";
    }
    void Render(Canvas canvas,Site? s,Scheme? scheme,bool three,double angle,double scale,bool pickEdges){
        canvas.Children.Clear();if(s==null)return;
        double w=canvas.ActualWidth>1?canvas.ActualWidth:canvas.Width,h=canvas.ActualHeight>1?canvas.ActualHeight:canvas.Height;
        if(!double.IsFinite(w)||!double.IsFinite(h)||w<20||h<20)return;
        P Proj(P p,double z){if(!three)return new(p.X,-p.Y);var q=Geometry.Rotate(p,angle);return new(q.X,.52*q.Y-z);}
        var bounds=s.Boundary.Select(p=>Proj(p,0)).Concat(scheme?.Buildings.SelectMany(b=>b.Footprint.Select(p=>Proj(p,b.Height)))??Enumerable.Empty<P>()).ToArray();
        double minX=bounds.Min(p=>p.X),maxX=bounds.Max(p=>p.X),minY=bounds.Min(p=>p.Y),maxY=bounds.Max(p=>p.Y);
        double k=Math.Max(.0001,Math.Min((w-20)/Math.Max(1,maxX-minX),(h-20)/Math.Max(1,maxY-minY)))*scale;
        WPoint Pt(P p,double z=0){var q=Proj(p,z);return new(w/2+(q.X-(maxX+minX)/2)*k,h/2+(q.Y-(maxY+minY)/2)*k);}
        Polygon DrawPolygon(IEnumerable<WPoint> points,SolidColorBrush fill,SolidColorBrush stroke,double thickness=1){var p=new Polygon{Fill=fill,Stroke=stroke,StrokeThickness=thickness};foreach(var pt in points)p.Points.Add(pt);canvas.Children.Add(p);return p;}
        DrawPolygon(s.Boundary.Select(p=>Pt(p)),Brush(223,232,217),Brush(181,72,67),1.5);
        var inset=Geometry.Inset(s);if(inset.Length>=3)DrawPolygon(inset.Select(p=>Pt(p)),Brush(239,244,236),Brush(99,145,115));
        if(scheme!=null&&!pickEdges){
            foreach(var b in scheme.Buildings.OrderBy(b=>Proj(b.Center,0).Y)){
                var f=b.Footprint;if(three){
                    for(int i=0;i<f.Length;i++){int j=(i+1)%f.Length;DrawPolygon(new[]{Pt(f[i]),Pt(f[j]),Pt(f[j],b.Height),Pt(f[i],b.Height)},i%2==0?Brush(125,154,175):Brush(98,130,151),Brush(85,112,129));}
                    DrawPolygon(f.Select(p=>Pt(p,b.Height)),Brush(203,218,229),Brush(101,129,148));
                }else{
                    var shape=DrawPolygon(f.Select(p=>Pt(p)),Brush(131,161,181),Brush(84,120,146));
                    if(ReferenceEquals(canvas,viewport)){
                        WPoint start=default;bool dragging=false;var translation=new TranslateTransform();shape.RenderTransform=translation;
                        shape.PointerPressed+=(_,e)=>{if(cts!=null)return;start=e.GetCurrentPoint(canvas).Position;dragging=shape.CapturePointer(e.Pointer);e.Handled=true;};
                        shape.PointerMoved+=(_,e)=>{if(!dragging)return;var point=e.GetCurrentPoint(canvas).Position;translation.X=point.X-start.X;translation.Y=point.Y-start.Y;};
                        shape.PointerReleased+=(_,e)=>{if(!dragging)return;dragging=false;translation.X=translation.Y=0;var end=e.GetCurrentPoint(canvas).Position;shape.ReleasePointerCapture(e.Pointer);var dx=(end.X-start.X)/k;var dy=-(end.Y-start.Y)/k;if(Math.Abs(dx)+Math.Abs(dy)>.01)MoveBuilding(b.Id,new(dx,dy));e.Handled=true;};
                        shape.PointerCaptureLost+=(_,__)=>{dragging=false;translation.X=translation.Y=0;};
                    }
                }
            }
        }
        if(pickEdges)for(int i=0;i<s.Boundary.Length;i++){int n=i;var a=Pt(s.Boundary[i]);var b=Pt(s.Boundary[(i+1)%s.Boundary.Length]);var l=new Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=edge==i?Brush(0,103,192):Brush(181,72,67),StrokeThickness=edge==i?5:3};l.PointerPressed+=(_,__)=>{edge=n;UpdateRight();Draw();};canvas.Children.Add(l);}
    }
}











