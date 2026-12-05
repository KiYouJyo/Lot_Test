using System.Xml.Linq;
using System.Globalization;
using LotTest.Core;
namespace LotTest.Export;
// Genuine COLLADA 1.4.1 mesh exchange, importable in SketchUp; not a native SKP file.
public static class ColladaExport {
    static readonly XNamespace N="http://www.collada.org/2005/11/COLLADASchema";
    static XElement E(string name,params object[] children)=>new(N+name,children);
    static XAttribute A(string name,object value)=>new(name,value);
    static string F(double x)=>x.ToString("R",CultureInfo.InvariantCulture);
    public static void Write(string path,Site site,Scheme scheme,bool original=true){
        var geometries=E("library_geometries");var scene=E("visual_scene",A("id","scene"),A("name","Lot_Test"));
        int index=0;
        void Mesh(string name,P[] p,double? height){
            if(p.Length<3)return;string id="mesh"+(++index);int n=p.Length;
            var points=p.Select(q=>q+(original?site.Origin:new P())).ToArray();
            string Coordinates(double z)=>string.Join(" ",points.Select(q=>F(q.X)+" "+F(q.Y)+" "+F(z)));
            string positions=Coordinates(0)+(height.HasValue?" "+Coordinates(height.Value):"");
            int count=height.HasValue?n*2:n;var triangles=new List<int>();
            if(height.HasValue){for(int i=1;i<n-1;i++){triangles.AddRange([0,i+1,i,n,n+i,n+i+1]);}
                for(int i=0;i<n;i++){int j=(i+1)%n;triangles.AddRange([i,j,j+n,i,j+n,i+n]);}}
            var mesh=E("mesh",E("source",A("id",id+"-positions"),E("float_array",A("id",id+"-array"),A("count",count*3),positions),
                E("technique_common",E("accessor",A("source","#"+id+"-array"),A("count",count),A("stride",3),new[]{"X","Y","Z"}.Select(axis=>E("param",A("name",axis),A("type","float")))))),
                E("vertices",A("id",id+"-vertices"),E("input",A("semantic","POSITION"),A("source","#"+id+"-positions"))));
            if(height.HasValue)mesh.Add(E("triangles",A("count",triangles.Count/3),E("input",A("semantic","VERTEX"),A("source","#"+id+"-vertices"),A("offset",0)),E("p",string.Join(" ",triangles))));
            else mesh.Add(E("lines",A("count",n),E("input",A("semantic","VERTEX"),A("source","#"+id+"-vertices"),A("offset",0)),E("p",string.Join(" ",Enumerable.Range(0,n).SelectMany(i=>new[]{i,(i+1)%n})))));
            geometries.Add(E("geometry",A("id",id),A("name",name),mesh));scene.Add(E("node",A("id",id+"-node"),A("name",name),A("type","NODE"),E("instance_geometry",A("url","#"+id))));
        }
        Mesh("SITE",site.Boundary,null);Mesh("SETBACK",Geometry.Inset(site),null);
        foreach(var b in scheme.Buildings)Mesh(b.Id,b.Footprint,b.Height);
        string date=DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ",CultureInfo.InvariantCulture);
        new XDocument(E("COLLADA",A("version","1.4.1"),E("asset",E("contributor",E("authoring_tool","Lot_Test")),E("created",date),E("modified",date),E("unit",A("name","meter"),A("meter","1")),E("up_axis","Z_UP")),geometries,E("library_visual_scenes",scene),E("scene",E("instance_visual_scene",A("url","#scene"))))).Save(path);
    }
}
