namespace LotTest.Core;
public static class Geometry {
    public const double Eps=1e-7;
    public static double SignedArea(IReadOnlyList<P> p) { double sum=0;for(int i=0;i<p.Count;i++)sum+=P.Cross(p[i],p[(i+1)%p.Count]);return sum/2; }
    public static double Area(IReadOnlyList<P> p)=>Math.Abs(SignedArea(p));
    public static P[] ValidateConvex(IEnumerable<P> points) {
        var p=points.ToList();
        if(p.Count>1&&(p[0]-p[^1]).Length<Eps)p.RemoveAt(p.Count-1);
        if(p.Count<3||p.Count>256||p.Any(v=>!double.IsFinite(v.X)||!double.IsFinite(v.Y)))throw new ArgumentException("需要 3–256 个有效顶点");
        for(int i=0;i<p.Count;i++)for(int j=i+1;j<p.Count;j++)if((p[i]-p[j]).Length<Eps)throw new ArgumentException("重复顶点");
        if(Area(p)<Eps)throw new ArgumentException("地块面积为零");
        if(SignedArea(p)<0)p.Reverse();
        // Every vertex must lie in the inward half-plane of every directed edge.
        for(int i=0;i<p.Count;i++){
            var a=p[i];var e=p[(i+1)%p.Count]-a;
            if(e.Length<Eps)throw new ArgumentException("零长度边");
            if(p.Any(v=>P.Cross(e,v-a)<-Eps*e.Length))throw new ArgumentException("首版仅支持简单凸多边形");
        }
        return p.ToArray();
    }
    public static P[] Inset(Site s) {
        var p=s.Boundary.ToList();
        for(int i=0;i<s.Boundary.Length;i++) {
            var a=s.Boundary[i];var edge=s.Boundary[(i+1)%s.Boundary.Length]-a;double len=edge.Length;
            double d=Rules.EffectiveSetback(s.Edges[i]);
            if(!double.IsFinite(d)||d<0)throw new ArgumentException("退线值无效");
            double F(P v)=>P.Cross(edge,v-a)/len-d;
            var next=new List<P>();
            for(int j=0;j<p.Count;j++){
                var x=p[j];var y=p[(j+1)%p.Count];double fx=F(x),fy=F(y);
                if(fx>=-Eps)next.Add(x);
                if((fx>=0)!=(fy>=0)){double t=fx/(fx-fy);var q=x+(y-x)*t;if(next.Count==0||(next[^1]-q).Length>Eps)next.Add(q);}
            }
            p=next; if(p.Count<3)return [];
        }
        return Area(p)>Eps?p.ToArray():[];
    }
    public static bool Contains(P[] poly,P v){
        if(poly.Length<3)return false;
        for(int i=0;i<poly.Length;i++){var e=poly[(i+1)%poly.Length]-poly[i];if(P.Cross(e,v-poly[i])<-Eps*e.Length)return false;}return true;
    }
    public static P Rotate(P p,double angle){double r=angle*Math.PI/180,c=Math.Cos(r),s=Math.Sin(r);return new(c*p.X-s*p.Y,s*p.X+c*p.Y);}
    public static P[] Rectangle(P center,double w,double d,double angle)=>new[]{new P(-w/2,-d/2),new P(w/2,-d/2),new P(w/2,d/2),new P(-w/2,d/2)}.Select(p=>center+Rotate(p,angle)).ToArray();
    static double PointSegment(P p,P a,P b){var e=b-a;double dd=P.Dot(e,e);if(dd<Eps)return(p-a).Length;return(p-(a+e*Math.Clamp(P.Dot(p-a,e)/dd,0,1))).Length;}
    static bool Separated(P[] a,P[] b) {
        foreach(var poly in new[]{a,b})for(int i=0;i<poly.Length;i++){
            var e=poly[(i+1)%poly.Length]-poly[i];var n=new P(-e.Y,e.X);
            double minA=a.Min(p=>P.Dot(n,p)),maxA=a.Max(p=>P.Dot(n,p)),minB=b.Min(p=>P.Dot(n,p)),maxB=b.Max(p=>P.Dot(n,p));
            if(maxA<minB-Eps||maxB<minA-Eps)return true;
        }return false;
    }
    public static double Distance(P[] a,P[] b){
        if(!Separated(a,b))return 0;
        double d=double.PositiveInfinity;
        foreach(var p in a)for(int i=0;i<b.Length;i++)d=Math.Min(d,PointSegment(p,b[i],b[(i+1)%b.Length]));
        foreach(var p in b)for(int i=0;i<a.Length;i++)d=Math.Min(d,PointSegment(p,a[i],a[(i+1)%a.Length]));
        return d;
    }
    public static void Validate(Site s){
        var p=ValidateConvex(s.Boundary);
        if(p.Length!=s.Boundary.Length||SignedArea(s.Boundary)<=0||s.Edges.Length!=p.Length)throw new ArgumentException("边界或边属性无效");
        if(!double.IsFinite(s.Origin.X)||!double.IsFinite(s.Origin.Y)||!double.IsFinite(s.NorthDegrees)||!double.IsFinite(s.SourceMetersPerUnit)||s.SourceMetersPerUnit<=0)throw new ArgumentException("单位无效");
        if(s.Edges.Any(e=>!double.IsFinite(e.Setback)||e.Setback<0||!double.IsFinite(e.RoadOffset)))throw new ArgumentException("退线或红线偏移无效");
    }
}

