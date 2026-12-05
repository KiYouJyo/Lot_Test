namespace LotTest.Core;

public readonly record struct P(double X, double Y) {
    public static P operator +(P a,P b)=>new(a.X+b.X,a.Y+b.Y);
    public static P operator -(P a,P b)=>new(a.X-b.X,a.Y-b.Y);
    public static P operator *(P a,double s)=>new(a.X*s,a.Y*s);
    public double Length=>Math.Sqrt(X*X+Y*Y);
    public static double Cross(P a,P b)=>a.X*b.Y-a.Y*b.X;
    public static double Dot(P a,P b)=>a.X*b.X+a.Y*b.Y;
}
public enum Adjacent { Unknown, Parcel, Road }
public enum RoadClass { Unknown, Arterial, Secondary, Local }
public enum ReferenceLine { SiteBoundary, RoadRedline }
public enum CheckStatus { Pass, Fail, Unknown, NotApplicable, NotImplemented }
public sealed record EdgeCondition(Adjacent Adjacent=Adjacent.Unknown,RoadClass RoadClass=RoadClass.Unknown,
    double Setback=0,ReferenceLine Reference=ReferenceLine.SiteBoundary,double RoadOffset=0,bool Confirmed=false);
public sealed record Site(P[] Boundary, P Origin, double SourceMetersPerUnit, EdgeCondition[] Edges, double NorthDegrees=90) {
    public double Area=>Geometry.Area(Boundary);
}
public sealed record Constraints(double TargetFar=2.5,double FarLimit=2.5,double CoverageLimit=.30,
    double HeightLimit=54,double Spacing=12,string Zone="未选择",bool Confirmed=false,bool ResidentialBlock=false,bool HighDensity=false,double? Latitude=null,bool? PopulationAtLeast500k=null,bool SunlightScreen=false);
public sealed record Building(string Id,string Family,P Center,double Width,double Depth,double Angle,int Floors,double FloorHeight=3) {
    public double Height=>Floors*FloorHeight;
    public double Area=>Width*Depth;
    public P[] Footprint=>Geometry.Rectangle(Center,Width,Depth,Angle);
}
public sealed record Metrics(double Far,double Coverage,double FloorArea,int Count,double MaxHeight);
public sealed record RuleResult(string Id,CheckStatus Status,string Detail,string Source="项目条件");
public sealed record Scheme(string Id,string Family,Building[] Buildings,Metrics Metrics,RuleResult[] Checks,SunlightSummary? Sunlight=null);
public sealed record Project(int SchemaVersion,Site Site,Constraints Constraints,Scheme[] Schemes,string? SelectedId,int Seed=42,string RuleVersion="GB55038-2025-preview-1");
public sealed record Generation(Scheme[] Schemes,string Message);


