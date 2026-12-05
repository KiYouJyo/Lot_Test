using LotTest.Core;
using Rhino;
using Rhino.FileIO;
using Rhino.Geometry;
using Rhino.DocObjects;
namespace LotTest.Export;
public static class RhinoExport {
    public static void Write(string path,Site site,Scheme scheme,bool original=true){
        using var model=new File3dm();
        model.Settings.ModelUnitSystem=UnitSystem.Meters;
        Point3d Pt(P p,double z=0){var q=p+(original?site.Origin:new P());return new Point3d(q.X,q.Y,z);}
        int Layer(string name){int index=model.AllLayers.AddLayer(name,System.Drawing.Color.SteelBlue);if(index<0)throw new IOException("3DM layer creation failed");return index;}
        int siteLayer=Layer("SITE"),insetLayer=Layer("SETBACK"),buildingLayer=Layer("BUILDING");
        PolylineCurve Curve(P[] p)=>new(p.Concat(new[]{p[0]}).Select(q=>Pt(q)));
        model.Objects.AddCurve(Curve(site.Boundary),new ObjectAttributes{LayerIndex=siteLayer,Name="Site boundary"});
        var inset=LotTest.Core.Geometry.Inset(site);
        if(inset.Length>=3)model.Objects.AddCurve(Curve(inset),new ObjectAttributes{LayerIndex=insetLayer,Name="Setback"});
        foreach(var b in scheme.Buildings){
            using var curve=Curve(b.Footprint);
            using var solid=Extrusion.Create(curve,b.Height,true)??throw new InvalidOperationException("Rhino extrusion failed: "+b.Id);
            var id=model.Objects.AddExtrusion(solid,new ObjectAttributes{LayerIndex=buildingLayer,Name=b.Id});
            if(id==Guid.Empty)throw new IOException("3DM object creation failed");
        }
        if(!model.Write(path,8))throw new IOException("3DM 写入失败");
    }
}

