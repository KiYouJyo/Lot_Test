using System.Runtime.InteropServices;
using LotTest.Core;
namespace LotTest.Export;
// Optional official SketchUp C API runtime. Never ship vendor DLLs without a license.
public static class SketchUpExport {
    const string Dll="SketchUpAPI.dll";
    [StructLayout(LayoutKind.Sequential)] struct Ref {public IntPtr Ptr;}
    [StructLayout(LayoutKind.Sequential)] struct Point {public double X,Y,Z;public Point(double x,double y,double z){X=x;Y=y;Z=z;}}
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void SUInitialize();
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void SUTerminate();
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUModelCreate(ref Ref model);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUModelRelease(ref Ref model);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUModelCreateFromFileWithStatus(ref Ref model,[MarshalAs(UnmanagedType.LPUTF8Str)]string path,out int status);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUEntitiesGetNumGroups(Ref entities,out nuint count);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUEntitiesGetGroups(Ref entities,nuint len,[Out]Ref[] groups,out nuint count);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUEntitiesGetNumFaces(Ref entities,out nuint count);
    [StructLayout(LayoutKind.Sequential)] struct Bounds {public Point Min,Max;}
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUEntitiesGetBoundingBox(Ref entities,out Bounds bbox);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUModelGetEntities(Ref model,ref Ref entities);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUModelSaveToFile(Ref model,[MarshalAs(UnmanagedType.LPUTF8Str)]string path);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUGroupCreate(ref Ref group);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUEntitiesAddGroup(Ref entities,Ref group);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUGroupGetEntities(Ref group,ref Ref entities);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUGroupSetName(Ref group,[MarshalAs(UnmanagedType.LPUTF8Str)]string name);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUGeometryInputCreate(ref Ref input);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUGeometryInputRelease(ref Ref input);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUGeometryInputSetVertices(Ref input,nuint count,[In]Point[] points);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUGeometryInputAddEdge(Ref input,nuint a,nuint b,out nuint index);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SULoopInputCreate(ref Ref loop);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SULoopInputRelease(ref Ref loop);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SULoopInputAddVertexIndex(Ref loop,nuint vertex);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUGeometryInputAddFace(Ref input,ref Ref loop,out nuint index);
    [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SUEntitiesFill(Ref entities,Ref input,[MarshalAs(UnmanagedType.I1)]bool weld);
    static readonly object Gate=new();
    static void Ok(int result){if(result!=0)throw new IOException("SketchUp C API error "+result);}
    public static bool Available(){if(!OperatingSystem.IsWindows())return false;if(!NativeLibrary.TryLoad(Dll,typeof(SketchUpExport).Assembly,null,out var h))return false;NativeLibrary.Free(h);return true;}
    public sealed record Readback(int Groups,double[] BuildingHeightsM,int[] BuildingFaceCounts);
    public static Readback Inspect(string path){
        if(!Available())throw new NotSupportedException("SketchUp C SDK unavailable");
        lock(Gate){SUInitialize();Ref model=default;
            try{
                Ok(SUModelCreateFromFileWithStatus(ref model,path,out _));Ref root=default;Ok(SUModelGetEntities(model,ref root));
                Ok(SUEntitiesGetNumGroups(root,out var count));var groups=new Ref[checked((int)count)];
                Ok(SUEntitiesGetGroups(root,count,groups,out var actual));var heights=new List<double>();var faces=new List<int>();
                for(int i=0;i<(int)actual;i++){Ref ents=default;Ok(SUGroupGetEntities(groups[i],ref ents));Ok(SUEntitiesGetNumFaces(ents,out var faceCount));
                    if(faceCount==0)continue;Ok(SUEntitiesGetBoundingBox(ents,out var bounds));heights.Add((bounds.Max.Z-bounds.Min.Z)*.0254);faces.Add((int)faceCount);}
                return new((int)actual,heights.Order().ToArray(),faces.ToArray());
            }finally{if(model.Ptr!=IntPtr.Zero)SUModelRelease(ref model);SUTerminate();}
        }
    }
    public static void Write(string path,Site site,Scheme scheme,bool original=true){
        if(!Available())throw new NotSupportedException("需要合法安装的 x64 SketchUp C SDK 运行库（SketchUpAPI.dll 及依赖）");
        lock(Gate){
            SUInitialize();Ref model=default;
            try{
                Ok(SUModelCreate(ref model));Ref root=default;Ok(SUModelGetEntities(model,ref root));
                Point Pt(P p,double z){var q=p+(original?site.Origin:new P());return new(q.X/.0254,q.Y/.0254,z/.0254);}
                void Group(string name,P[] poly,double? height){
                    if(poly.Length<3)return;
                    Ref group=default;Ok(SUGroupCreate(ref group));Ok(SUEntitiesAddGroup(root,group));Ok(SUGroupSetName(group,name));
                    Ref ents=default;Ok(SUGroupGetEntities(group,ref ents));Ref input=default;Ok(SUGeometryInputCreate(ref input));
                    try{
                        var verts=poly.Select(p=>Pt(p,0)).Concat(height.HasValue?poly.Select(p=>Pt(p,height.Value)):Enumerable.Empty<Point>()).ToArray();
                        Ok(SUGeometryInputSetVertices(input,(nuint)verts.Length,verts));
                        if(height.HasValue){
                            int n=poly.Length;
                            void Face(IEnumerable<int> ids){Ref loop=default;Ok(SULoopInputCreate(ref loop));try{foreach(int i in ids)Ok(SULoopInputAddVertexIndex(loop,(nuint)i));Ok(SUGeometryInputAddFace(input,ref loop,out _));loop=default;}finally{if(loop.Ptr!=IntPtr.Zero)SULoopInputRelease(ref loop);}}
                            Face(Enumerable.Range(0,n).Reverse());Face(Enumerable.Range(n,n));
                            for(int i=0;i<n;i++){int j=(i+1)%n;Face(new[]{i,j,j+n,i+n});}
                        }else for(int i=0;i<poly.Length;i++)Ok(SUGeometryInputAddEdge(input,(nuint)i,(nuint)((i+1)%poly.Length),out _));
                        Ok(SUEntitiesFill(ents,input,true));
                    }finally{SUGeometryInputRelease(ref input);}
                }
                Group("SITE",site.Boundary,null);Group("SETBACK",LotTest.Core.Geometry.Inset(site),null);
                foreach(var b in scheme.Buildings)Group(b.Id,b.Footprint,b.Height);
                Ok(SUModelSaveToFile(model,path));
            }finally{if(model.Ptr!=IntPtr.Zero)SUModelRelease(ref model);SUTerminate();}
        }
    }
}

