using Godot;
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using static RideStyle;

public partial class RideScreen
{
    private SectionSummary[] personalBests=[];
    private readonly Label recordsHint=new();
    private readonly GridContainer recordsGrid=new() {Name="PersonalBests",Columns=8};

    private void BuildRecords(VBoxContainer archive)
    {
        var card=Card(archive,"Mes chronos   /   Sorties libres");
        Format(recordsHint,17,Muted);
        card.AddChild(recordsHint);
        recordsGrid.AddThemeConstantOverride("h_separation",24);
        recordsGrid.AddThemeConstantOverride("v_separation",8);
        card.AddChild(recordsGrid);
    }

    private void ShowRecords()
    {
        foreach(var old in recordsGrid.GetChildren()) {recordsGrid.RemoveChild(old); old.QueueFree();}
        var rows=Volatile.Read(ref personalBests);
        recordsHint.Text=rows.Length==0
            ? "Passe les deux portiques dans le sens indiqué sans pause ni demi-tour pour enregistrer ton premier chrono."
            : "Les records du home trainer et de la simulation sont séparés. L’écart compare le dernier passage au record.";
        if(rows.Length==0) return;
        foreach(string title in new[]{"Secteur","Source","Essais","Date du record","Record","Puissance","Dernier","Écart"})
            recordsGrid.AddChild(Text(title,16,Muted));
        foreach(var result in rows)
        {
            string name=RoadBook.Roads[result.Link].Name;
            bool live=result.Source==MeasurementSource.Bluetooth;
            double gap=result.LatestSeconds-result.BestSeconds;
            string[] cells=[name,live ? "Bluetooth" : "Simulation",result.Attempts.ToString(),
                result.BestDate.LocalDateTime.ToString("dd/MM/yyyy"),SectionDisplay.Duration(result.BestSeconds),
                $"{result.BestWatts:0} W",SectionDisplay.Duration(result.LatestSeconds),
                gap==0 ? "Record" : SectionDisplay.Difference(gap)];
            for(int i=0;i<cells.Length;i++)
                recordsGrid.AddChild(Text(cells[i],20,i==4 || i==7 && gap==0 ? Lime : i==1 && !live ? Muted : Paper,Digits));
        }
    }
}
