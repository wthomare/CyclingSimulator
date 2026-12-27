using Godot;

// Palette of the scenery. The outer strips of the road keep the independent training colours.
internal sealed record NightRegion(int Id, Color Tint, Color Halo, float Relief)
{
    private static readonly NightRegion[] Regions=[
        new(0,new("#10cfff"),new("#ff852e"),1),    // Central
        new(1,new("#00ffe3"),new("#57baff"),.12f), // Salines
        new(2,new("#36ee9b"),new("#d4ff76"),.76f), // Vallons
        new(3,new("#ff6927"),new("#ff2341"),1.38f),// Cinq Cols
        new(4,new("#b480ff"),new("#ff409b"),.88f), // Balcons
        new(5,new("#31aeff"),new("#98faff"),1.57f),// Alpe
        new(6,new("#ffd184"),new("#fffbe1"),.56f), // Ventoux
        new(7,new("#93fbff"),new("#819bff"),1.9f), // Tourmalet
        new(8,new("#907cff"),new("#62f6ff"),1.65f), // Galibier
        new(1,new("#23ffc6"),new("#00adff"),.23f),
        new(2,new("#c0ff49"),new("#00efcc"),.94f),
        new(7,new("#68cfff"),new("#f782ff"),2.15f),
        new(4,new("#ff8653"),new("#ff357f"),1.37f)
    ];
    private static readonly NightRegion Rooftop=new(0,new("#42ffce"),new("#ff9a52"),1);
    public static NightRegion For(int link) => link==CyclingSimulator.Core.UrbanRoads.Skyline ? Rooftop : Regions[link switch {
         >=CyclingSimulator.Core.UrbanRoads.Access=>0, <8=>0, <12=>link-3, <24=>1+(link-12)/3, _=>9+link-24
    }];

    public void Apply(ShaderMaterial sky)
    {
        sky.SetShaderParameter("tint",Tint);
        sky.SetShaderParameter("corona",Halo);
        sky.SetShaderParameter("relief",Relief);
        sky.SetShaderParameter("style",Id);
    }
}
