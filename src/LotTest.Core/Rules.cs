namespace LotTest.Core;
public static class Rules {
    public const string Source="GB 55038-2025";
    public const string SourceUrl="https://ghzrzyw.beijing.gov.cn/biaozhunguanli/bzzl/202506/P020250609570099619169.pdf";
    public const double MinimumFloorHeight=3.0;
    // RoadOffset is positive when the verified road redline lies outside the site.
    // 5m is a conservative concept envelope for the >10m urban-road scenarios of 3.2.6,
    // not a universal planning setback. Only use when an actual road redline is confirmed.
    public static double EffectiveSetback(EdgeCondition e){
        double project=e.Reference==ReferenceLine.RoadRedline?e.Setback-e.RoadOffset:e.Setback;
        double national=e.Adjacent==Adjacent.Road&&e.Confirmed&&e.Reference==ReferenceLine.RoadRedline?5-e.RoadOffset:0;
        return Math.Max(0,Math.Max(project,national));
    }
    public static void Validate(Constraints c){
        if(new[]{c.TargetFar,c.FarLimit,c.CoverageLimit,c.HeightLimit,c.Spacing}.Any(x=>!double.IsFinite(x))||
           c.TargetFar<=0||c.FarLimit<=0||c.CoverageLimit<=0||c.CoverageLimit>1||c.HeightLimit<3||c.Spacing<=0)throw new ArgumentException("开发条件无效；请检查容积率、密度、限高及间距");
    }
    public static bool ValidBuilding(Building b)=>new[]{b.Width,b.Depth,b.Center.X,b.Center.Y,b.Angle,b.FloorHeight}.All(double.IsFinite)&&b.Width>0&&b.Depth>0&&b.Floors>0&&b.Floors<=26&&b.FloorHeight>=MinimumFloorHeight;
    public static Metrics Measure(Site s,Building[] b)=>new(b.Sum(x=>x.Area*x.Floors)/s.Area,b.Sum(x=>x.Area)/s.Area,b.Sum(x=>x.Area*x.Floors),b.Length,b.Length==0?0:b.Max(x=>x.Height));
    public static RuleResult[] Evaluate(Site s,Constraints c,Building[] b,P[] inset){
        var m=Measure(s,b);var checks=new List<RuleResult>();
        void Check(string id,bool ok,string detail,string source="项目条件")=>checks.Add(new(id,ok?CheckStatus.Pass:CheckStatus.Fail,detail,source));
        Check("GEOM",b.Length>0&&b.All(ValidBuilding)&&b.All(x=>x.Footprint.All(p=>Geometry.Contains(inset,p))),"完整基底位于控制线内");
        Check("FAR",m.Far<=c.FarLimit+Geometry.Eps,"计容面积为等截面体量估算");
        Check("COVERAGE",m.Coverage<=c.CoverageLimit+Geometry.Eps,"基底面积 / 用地面积");
        Check("HEIGHT",m.MaxHeight<=c.HeightLimit+Geometry.Eps,"层数 × 层高，概念高度");
        Check("FLOOR_HEIGHT",b.All(x=>x.FloorHeight>=MinimumFloorHeight),"新建住宅层高下限 3m",Source+" 4.1.2(1)");
        bool spacing=true;for(int i=0;i<b.Length;i++)for(int j=i+1;j<b.Length;j++)if(Geometry.Distance(b[i].Footprint,b[j].Footprint)<c.Spacing-Geometry.Eps)spacing=false;
        Check("SPACING",spacing,"项目最小净距；不代替日照或地方分类间距");
        checks.Add(new("ROAD_REFERENCE",s.Edges.All(e=>e.Confirmed&&e.Adjacent!=Adjacent.Unknown&&(e.Adjacent!=Adjacent.Road||e.Reference==ReferenceLine.RoadRedline))?CheckStatus.Pass:CheckStatus.Unknown,"道路红线及项目边界依据须确认；确认的城镇道路按概念保守包络处理",Source+" 3.2.6"));
        checks.Add(new("PROJECT_LIMITS",c.Confirmed?CheckStatus.Pass:CheckStatus.Unknown,"项目指标须经规划条件确认"));
        var profiles=BlockProfiles.Get(c.Zone,c.HighDensity);
        if(!c.ResidentialBlock||profiles.Length==0)checks.Add(new("BLOCK_TABLE",CheckStatus.Unknown,"未确认街坊适用性或建筑气候区",Source+" 3.1.1"));
        else if(b.Length>0){
            double avg=b.Sum(x=>x.Area*x.Floors)/b.Sum(x=>x.Area);
            var p=BlockProfiles.Match(c.Zone,c.HighDensity?b.Max(x=>x.Floors):avg,c.HighDensity);
            bool ok=p!=null&&m.Far<=p.FarMax+Geometry.Eps&&m.Coverage<=p.CoverageMax+Geometry.Eps&&m.MaxHeight<=p.HeightMax+Geometry.Eps;
            Check("BLOCK_UPPER_SCREEN",ok,p==null?"超出预设层数类别":$"街坊概念上限：FAR {p.FarMax:g}，密度 {p.CoverageMax:P0}，高度 {p.HeightMax:g} m",Source+" 3.1.1");
            checks.Add(new("BLOCK_TABLE",CheckStatus.Unknown,"街坊上限为预筛；容积率区间下限、分类边界、真实绿地及高密度人口指标仍需核验",Source+" 3.1.1"));
        }
        string sunlight=c.Zone switch{"V" or "VI"=>"冬至日 1h；9–15 时（真太阳时）","I" or "II" or "III" or "IV" or "VII"=>"大寒日；城区/镇区人口≥50万为2h，<50万为3h；8–16 时（真太阳时）",_=>"未选择气候区"};
        checks.Add(new("SUNLIGHT",CheckStatus.NotImplemented,sunlight+"；底层窗台测点与实际遮挡、纬度未核验",Source+" 3.1.2"));
        checks.Add(new("OTHER",CheckStatus.NotImplemented,"消防、配套、停车、绿地率等不在找形范围"));
        return checks.ToArray();
    }
}



