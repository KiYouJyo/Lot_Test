namespace LotTest.Core;
// Concept upper-bound screening derived from GB 55038-2025, Tables 3.1.1-1 and -2.
// This does not determine legal applicability, lower FAR limits, actual green area or population.
public sealed record BlockProfile(int FloorCategory,double FarMin,double FarMax,double CoverageMax,double GreenMin,double HeightMax);
public static class BlockProfiles {
    static readonly BlockProfile[][] Normal=[
      [new(3,1,1,.35,.30,18),new(6,1.1,1.4,.28,.30,27),new(9,1.5,1.7,.25,.30,36),new(17,1.8,2.4,.20,.35,54),new(26,2.4,2.8,.20,.35,80)],
      [new(3,1,1.1,.40,.28,18),new(6,1.2,1.5,.30,.30,27),new(9,1.6,1.9,.28,.30,36),new(17,2,2.6,.20,.35,54),new(26,2.6,2.9,.20,.35,80)],
      [new(3,1,1.2,.43,.25,18),new(6,1.3,1.6,.32,.30,27),new(9,1.7,2.1,.30,.30,36),new(17,2.2,2.8,.22,.35,54),new(26,2.8,3.1,.22,.35,80)]
    ];
    static readonly BlockProfile[][] Dense=[
      [new(3,1,1.1,.42,.25,11),new(6,1.4,1.5,.32,.28,20)],
      [new(3,1.1,1.2,.47,.23,11),new(6,1.5,1.7,.38,.28,20)],
      [new(3,1.2,1.3,.50,.20,11),new(6,1.6,1.8,.42,.25,20)]
    ];
    public static BlockProfile[] Get(string zone,bool dense=false){
      int g=zone switch{"I" or "VII"=>0,"II" or "VI"=>1,"III" or "IV" or "V"=>2,_=>-1};
      return g<0?[]:(dense?Dense:Normal)[g].ToArray();
    }
    public static BlockProfile? Match(string zone,double average,bool dense=false)=>Get(zone,dense).FirstOrDefault(p=>average<=p.FloorCategory+Geometry.Eps);
}
