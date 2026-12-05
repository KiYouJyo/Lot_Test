using System.Globalization;
using System.Text;
namespace LotTest.Core;
public static class Dxf {
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static double Num(string s)=>double.Parse(s,NumberStyles.Float,Inv);
    public static Site Read(string path,double? metersPerUnit=null,int index=0){
        var lines=File.ReadAllLines(path);if(lines.Length%2!=0)throw new FormatException("DXF 组码不完整");
        var pairs=new List<(int Code,string V)>();for(int i=0;i<lines.Length;i+=2)pairs.Add((int.Parse(lines[i].Trim(),Inv),lines[i+1].Trim()));
        double? unit=metersPerUnit;
        for(int i=0;i+1<pairs.Count;i++)if(pairs[i]==(9,"$INSUNITS")&&pairs[i+1].Code==70&&unit==null)unit=pairs[i+1].V switch{"1"=>.0254,"2"=>.3048,"4"=>.001,"5"=>.01,"6"=>1,_=>null};
        if(unit==null||!double.IsFinite(unit.Value)||unit<=0)throw new FormatException("DXF 单位缺失或不支持；请明确选择单位");
        var polygons=new List<List<P>>();bool entities=false;
        for(int i=0;i<pairs.Count;i++){
            if(pairs[i]==(0,"SECTION")&&i+1<pairs.Count)entities=pairs[i+1]==(2,"ENTITIES");
            if(pairs[i]==(0,"ENDSEC"))entities=false;
            if(!entities||pairs[i]!=(0,"LWPOLYLINE"))continue;
            int j=i+1,flags=0;double? x=null;var p=new List<P>();bool unsupported=false;
            for(;j<pairs.Count&&pairs[j].Code!=0;j++){var (code,v)=pairs[j];
                if(code==70)flags=int.Parse(v,Inv);
                if(code==42&&Math.Abs(Num(v))>1e-9)unsupported=true;
                if((code==38||code==210||code==220)&&Math.Abs(Num(v))>1e-9)unsupported=true;
                if(code==230&&Math.Abs(Num(v)-1)>1e-9)unsupported=true;
                if(code==10)x=Num(v);
                if(code==20&&x.HasValue){p.Add(new(x.Value*unit.Value,Num(v)*unit.Value));x=null;}
            }
            if((flags&1)!=0&&!unsupported&&p.Count>=3)polygons.Add(p);
            i=j-1;
        }
        if(polygons.Count!=1)throw new FormatException("请在 CAD 中仅保留一条受支持的闭合 LWPOLYLINE（无弧、平面）");
        if(index!=0)throw new ArgumentOutOfRangeException(nameof(index));
        var origin=polygons[0][0];var boundary=Geometry.ValidateConvex(polygons[0].Select(p=>p-origin));
        return new(boundary,origin,unit.Value,boundary.Select(_=>new EdgeCondition()).ToArray());
    }
    public static void Write(string path,Site site,Scheme scheme,bool original=true){
        var sb=new StringBuilder();void A(int c,object v){sb.AppendLine(c.ToString(Inv));sb.AppendLine(Convert.ToString(v,Inv));}
        double factor=original?1/site.SourceMetersPerUnit:1;
        int units=original?site.SourceMetersPerUnit switch{.001=>4,.01=>5,.0254=>1,.3048=>2,_=>6}:6;
        A(0,"SECTION");A(2,"HEADER");A(9,"$ACADVER");A(1,"AC1015");A(9,"$INSUNITS");A(70,units);A(0,"ENDSEC");
        A(0,"SECTION");A(2,"TABLES");A(0,"TABLE");A(2,"LAYER");A(70,3);
        foreach(string layer in new[]{"SITE","SETBACK","BUILDING"}){A(0,"LAYER");A(2,layer);A(70,0);A(62,layer=="SITE"?1:layer=="SETBACK"?3:5);A(6,"CONTINUOUS");}A(0,"ENDTAB");A(0,"ENDSEC");
        A(0,"SECTION");A(2,"ENTITIES");
        void Poly(P[] p,string layer){if(p.Length<3)return;A(0,"LWPOLYLINE");A(100,"AcDbEntity");A(8,layer);A(100,"AcDbPolyline");A(90,p.Length);A(70,1);
            foreach(var q in p){var r=(q+(original?site.Origin:new P()))*factor;A(10,r.X);A(20,r.Y);}}
        Poly(site.Boundary,"SITE");Poly(Geometry.Inset(site),"SETBACK");foreach(var b in scheme.Buildings)Poly(b.Footprint,"BUILDING");A(0,"ENDSEC");A(0,"EOF");File.WriteAllText(path,sb.ToString(),new UTF8Encoding(false));
    }
}
