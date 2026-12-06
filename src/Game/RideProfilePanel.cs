using CyclingSimulator.Core;
using Godot;

public partial class RideProfilePanel : VBoxContainer
{
    public event Action<AthleteProfile>? Save;
    private readonly VBoxContainer fields = new();
    private readonly Label message = new();
    private readonly OptionButton avatar = new();
    private readonly SpinBox height = new(), mass = new(), ftp = new(), rest = new(), maximum = new();
    private readonly Button toggle = new() { Text = "Modifier le profil", Disabled = true };

    public override void _Ready()
    {
        toggle.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        AddChild(toggle);
        AddChild(fields);
        fields.Visible = false;
        toggle.Pressed += () => fields.Visible = !fields.Visible;
        var grid = new GridContainer { Columns = 2 };
        fields.AddChild(grid);
        void Field(string caption, SpinBox input, double step, string unit)
        {
            grid.AddChild(new Label { Text = caption });
            input.MinValue = 0;
            input.MaxValue = 1000;
            input.AllowGreater = true;
            input.Step = step;
            input.Suffix = unit;
            grid.AddChild(input);
        }
        Field("Taille", height, 0.1, "cm");
        Field("Masse", mass, 0.1, "kg");
        Field("FTP déclarée", ftp, 1, "W");
        Field("FC au repos", rest, 1, "bpm");
        Field("FC maximale", maximum, 1, "bpm");
        grid.AddChild(new Label { Text = "Avatar" });
        foreach (var caption in new[] { "Non renseigné", "Femme", "Homme" }) avatar.AddItem(caption);
        grid.AddChild(avatar);
        var save = new Button { Text = "Enregistrer le profil", SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        fields.AddChild(save);
        fields.AddChild(message);
        save.Pressed += () =>
        {
            var profile = new AthleteProfile(height.Value, mass.Value, avatar.Selected switch
            { 1 => "female", 2 => "male", _ => "unspecified" }, (int)ftp.Value, (int)rest.Value, (int)maximum.Value);
            if (profile.IsValid) { message.Text = "Enregistrement…"; Save?.Invoke(profile); }
            else message.Text = "Renseigne des valeurs positives et une FC maximale supérieure à la FC au repos.";
        };
    }

    public void ShowSaved(AthleteProfile? profile)
    {
        toggle.Disabled = false;
        if (profile is null) return;
        height.Value = profile.HeightCm;
        mass.Value = profile.MassKg;
        ftp.Value = profile.FtpWatts;
        rest.Value = profile.RestingBpm;
        maximum.Value = profile.MaximumBpm;
        avatar.Select(profile.Avatar switch { "female" => 1, "male" => 2, _ => 0 });
        message.Text = "Profil enregistré sur ce PC.";
    }
}
