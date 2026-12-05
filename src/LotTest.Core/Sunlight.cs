namespace LotTest.Core;
public sealed record SunStandard(int Month,int Day,int StartHour,int EndHour,double RequiredHours,bool PopulationAssumed);
public sealed record SunlightSummary(double Latitude,bool LatitudeAssumed,SunStandard Standard,double WorstHours,double MeanHours,int Samples,int FailingSamples);
public static class Sunlight {
    // GB 55038-2025 table 3.1.2. IV is 3h regardless of population (merged cell).
    public static SunStandard? Standard(string zone,bool? large)=>zone switch{
        "V" or "VI"=>new(12,22,9,15,1,false),
        "IV"=>new(1,20,8,16,3,false),
        "I" or "II" or "III" or "VII"=>new(1,20,8,16,large==true?2:3,large==null),
        _=>null
    };
    // Illustrative latitudes only. Not a geographic lookup or a legal value.
    public static double? Representative(string zone)=>zone switch{"I"=>45,"II"=>39,"III"=>30,"IV"=>25,"V"=>23,"VI"=>33,"VII"=>42,_=>null};
    public static (P Horizontal,double Vertical) SunVector(double latitude,int day,double hour,double northDegrees){
        double rad=Math.PI/180,phi=latitude*rad,decl=23.44*rad*Math.Sin(2*Math.PI*(284+day)/365.0),h=(hour-12)*15*rad;
        double east=-Math.Cos(decl)*Math.Sin(h);
        double north=Math.Cos(phi)*Math.Sin(decl)-Math.Sin(phi)*Math.Cos(decl)*Math.Cos(h);
        double up=Math.Sin(phi)*Math.Sin(decl)+Math.Cos(phi)*Math.Cos(decl)*Math.Cos(h);
        var n=Geometry.Rotate(new(1,0),northDegrees);var e=Geometry.Rotate(n,-90);
        return (e*east+n*north,up);
    }
    // Slab test in the oriented rectangular building's coordinate system.
    static bool Occludes(Building b,P point,double z,P horizontal,double vertical){
        var p=Geometry.Rotate(point-b.Center,-b.Angle);var d=Geometry.Rotate(horizontal,-b.Angle);
        double lo=1e-6,hi=double.PositiveInfinity;
        bool Slab(double start,double delta,double min,double max){
            if(Math.Abs(delta)<1e-10)return start>=min&&start<=max;
            double a=(min-start)/delta,c=(max-start)/delta;if(a>c)(a,c)=(c,a);
            lo=Math.Max(lo,a);hi=Math.Min(hi,c);return hi>=lo;
        }
        return Slab(p.X,d.X,-b.Width/2,b.Width/2)&&Slab(p.Y,d.Y,-b.Depth/2,b.Depth/2)&&Slab(z,vertical,0,b.Height)&&hi>=lo;
    }
    public static SunlightSummary? Estimate(Site site,Constraints c,Building[] buildings,CancellationToken token=default){
        var std=Standard(c.Zone,c.PopulationAtLeast500k);double? latitude=c.Latitude??Representative(c.Zone);
        if(std==null||latitude==null||buildings.Length==0)return null;
        int day=new DateTime(2025,std.Month,std.Day).DayOfYear;
        var vectors=Enumerable.Range(0,(std.EndHour-std.StartHour)*6).Select(i=>SunVector(latitude.Value,day,std.StartHour+(i+.5)/6,site.NorthDegrees)).ToArray();
        var south=Geometry.Rotate(new(1,0),site.NorthDegrees+180);var hours=new List<double>();
        foreach(var b in buildings){
            var p=b.Footprint;
            int edge=Enumerable.Range(0,p.Length).OrderByDescending(i=>{var d=p[(i+1)%p.Length]-p[i];return P.Dot(new P(d.Y,-d.X)*(1/d.Length),south);}).First();
            var a=p[edge];var next=p[(edge+1)%p.Length];var delta=next-a;var normal=new P(delta.Y,-delta.X)*(1/delta.Length);
            foreach(double fraction in new[]{.15,.5,.85}){
                token.ThrowIfCancellationRequested();var sample=a+delta*fraction+normal*.001;int visible=0;
                foreach(var v in vectors){if(v.Vertical<=0||P.Dot(normal,v.Horizontal)<=0)continue;
                    if(!buildings.Any(other=>other.Id!=b.Id&&Occludes(other,sample,.9,v.Horizontal,v.Vertical)))visible++;}
                hours.Add(visible/6d);
            }
        }
        return new(latitude.Value,c.Latitude==null,std,hours.Min(),hours.Average(),hours.Count,hours.Count(h=>h+1e-6<std.RequiredHours));
    }
}

