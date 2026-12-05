namespace LotTest.Core;
public static class Solver {
    public static Generation Generate(Site s,Constraints c,int seed=42,CancellationToken token=default) {
        Geometry.Validate(s);Rules.Validate(c);var inset=Geometry.Inset(s);
        if(inset.Length<3)return new([],"退线后无可建范围");
        var rng=new Random(seed);var best=new List<Scheme>();
        double target=Math.Min(c.TargetFar,c.FarLimit)*s.Area;
        double longest=0,axis=0;
        for(int i=0;i<s.Boundary.Length;i++){var d=s.Boundary[(i+1)%s.Boundary.Length]-s.Boundary[i];if(d.Length>longest){longest=d.Length;axis=Math.Atan2(d.Y,d.X)*180/Math.PI;}}
        var angles=new[]{s.NorthDegrees-90,axis,axis+90,s.NorthDegrees}.Distinct().ToArray();
        int cap=(int)Math.Min(26,Math.Floor(c.HeightLimit/Rules.MinimumFloorHeight));
        foreach(var family in new[]{"板式","错列","点式","点板混合"})
        foreach(var angle in angles)
        foreach(double width in family=="点式"?new[]{20d,24,28}:new[]{32d,44,56})
        foreach(double depth in family=="点式"?new[]{18d,24}:new[]{11d,14})
        foreach(double gap in new[]{c.Spacing,c.Spacing+4})
        foreach(double shift in new[]{0d,.5}) {
            token.ThrowIfCancellationRequested();
            var local=inset.Select(p=>Geometry.Rotate(p,-angle)).ToArray();double x0=local.Min(p=>p.X),x1=local.Max(p=>p.X),y0=local.Min(p=>p.Y),y1=local.Max(p=>p.Y);
            var placed=new List<Building>();double used=0;int row=0;
            for(double y=y0+depth/2+shift*gap;y<=y1-depth/2&&row<60;y+=depth+gap,row++){
                int col=0;
                for(double x=x0+width/2+((family=="错列"&&row%2==1)?.5*(width+gap):shift*gap);x<=x1-width/2&&col<60;x+=width+gap,col++){
                    token.ThrowIfCancellationRequested(); if(placed.Count>=100)break;
                    bool tower=family=="点板混合"&&(row+col)%3==0;double w=tower?Math.Min(width,24):width,d=tower?Math.Max(depth,20):depth;
                    if(used+w*d>c.CoverageLimit*s.Area+Geometry.Eps)continue;
                    var b=new Building("B"+(placed.Count+1),tower||family=="点式"?"点式":"板式",Geometry.Rotate(new(x,y),angle),w,d,angle,1);
                    if(b.Footprint.Any(p=>!Geometry.Contains(inset,p)))continue;
                    if(placed.Any(other=>Geometry.Distance(other.Footprint,b.Footprint)<c.Spacing-Geometry.Eps))continue;
                    placed.Add(b);used+=b.Area;
                }
            }
            if(placed.Count==0)continue;
            // Try different occupancy counts, then allocate integral floors without exceeding the area cap.
            foreach(int n in new[]{placed.Count,Math.Max(1,placed.Count*3/4),Math.Max(1,placed.Count/2),Math.Max(1,placed.Count/3)}.Distinct())
            foreach(int trialCap in new[]{Math.Min(cap,3),Math.Min(cap,6),Math.Min(cap,9),Math.Min(cap,17),cap}.Distinct()){
                var arr=placed.OrderBy(_=>rng.Next()).Take(n).ToArray();
                double total=arr.Sum(b=>b.Area);if(trialCap<1)continue;
                var profile=c.ResidentialBlock?BlockProfiles.Match(c.Zone,trialCap,c.HighDensity):null;
                if(c.ResidentialBlock&&BlockProfiles.Get(c.Zone,c.HighDensity).Length>0&&profile==null)continue;
                if(profile!=null&&total>profile.CoverageMax*s.Area+Geometry.Eps)continue;
                double trialTarget=Math.Min(target,profile==null?target:profile.FarMax*s.Area);
                int effectiveCap=Math.Min(trialCap,profile==null?trialCap:(int)Math.Floor(profile.HeightMax/Rules.MinimumFloorHeight));
                if(total>trialTarget+Geometry.Eps)continue;
                int loops=0;
                while(loops++<effectiveCap*n){
                    int idx=-1;double score=double.PositiveInfinity;
                    for(int i=0;i<n;i++)if(arr[i].Floors<effectiveCap&&total+arr[i].Area<=trialTarget+Geometry.Eps){
                        double v=arr[i].Floors+.01*i;if(v<score){score=v;idx=i;}}
                    if(idx<0)break;total+=arr[idx].Area;arr[idx]=arr[idx] with{Floors=arr[idx].Floors+1};
                }
                var checks=Rules.Evaluate(s,c,arr,inset);if(checks.Any(r=>r.Status==CheckStatus.Fail))continue;
                var metrics=Rules.Measure(s,arr);
                best.Add(new("",family,arr,metrics,checks));
            }
        }
        var ranked=best.OrderBy(x=>Math.Abs(x.Metrics.Far-c.TargetFar)).ThenBy(x=>x.Metrics.Coverage).ToList();
        var distinct=new List<Scheme>();var signatures=new HashSet<string>();int budget=c.SunlightScreen?96:8;
        bool Add(Scheme s2){string k=s2.Family+"/"+s2.Buildings.Length+"/"+Math.Round(s2.Metrics.Coverage,2)+"/"+Math.Round(s2.Metrics.MaxHeight/3)+"/"+Math.Round(s2.Buildings[0].Angle%180);
            if(!signatures.Add(k))return false;distinct.Add(s2 with{Id="方案 "+(char)('A'+distinct.Count)});return true;}
        foreach(var g in ranked.GroupBy(x=>x.Family))Add(g.First());
        foreach(var q in ranked){if(distinct.Count>=budget)break;Add(q);}
        // Solar estimates are computed only for the shortlisted geometry; optional filter is an explicit design preference, not legal approval.
        var evaluated=distinct.Select(scheme=>scheme with{Sunlight=Sunlight.Estimate(s,c,scheme.Buildings,token)});
        if(c.SunlightScreen)evaluated=evaluated.Where(scheme=>scheme.Sunlight is {FailingSamples:0});
        var final=evaluated.Take(8).ToArray();
        return new(final,final.Length==0?"未找到满足指定约束的方案；检查退线、间距、目标及可选日照预筛":"概念方案；法规未全面核验");
    }
}




