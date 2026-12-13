using Godot;
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using static RideStyle;

public partial class RideScreen
{
    private readonly Label summaryLine=new(){Name="ReviewTitle"},coverage=new();
    private readonly GridContainer comparison=new(){Columns=7,Name="Comparison"};
    private int reviewVersion;
    private readonly HBoxContainer pages=new();
    private readonly Label pageRange=new();
    private readonly Button previousPage=new(){Text="←"},nextPage=new(){Text="→"};
    private const int PageSize=12;
    private int pageStart;
    private StepReview[] steps=[];
    private TimedResult[] efforts=[];
    private void BuildReview(Container parent)
    {
        var card=Card(parent,"");
        var heading=Strip(card);
        Format(summaryLine,23,Lime,Digits);
        summaryLine.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        summaryLine.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        heading.AddChild(summaryLine);
        heading.AddChild(pages);
        pages.AddChild(previousPage);
        pages.AddChild(pageRange);
        pages.AddChild(nextPage);
        previousPage.Pressed+=()=>RenderReview(pageStart-PageSize);
        nextPage.Pressed+=()=>RenderReview(pageStart+PageSize);
        var send=new Button{Text="Choisir les destinations"};
        send.Pressed+=()=>{
            if(completed.Selected>=0) syncChoice.Select(completed.Selected);
            verified.ButtonPressed=false;
            Navigate(5);
        };
        heading.AddChild(send);
        Format(coverage,17,Paper);
        card.AddChild(coverage);
        comparison.AddThemeConstantOverride("h_separation",15);
        comparison.AddThemeConstantOverride("v_separation",6);
        card.AddChild(comparison);
    }

    private async void LoadReview()
    {
        int request=++reviewVersion;
        foreach(var old in comparison.GetChildren()) { comparison.RemoveChild(old);old.QueueFree(); }
        pages.Visible=false;
        steps=[];
        efforts=[];
        summaryLine.Text="Bilan de séance";
        coverage.Text="";
        if(shownRows?.ElementAtOrDefault(completed.Selected) is not {} item) return;
        var cancel=stop.Token;
        try
        {
            var review=await Task.Run(()=>RideStore.Review(TrainingPanel.Folder,item.Id,cancel),cancel);
            if(request!=reviewVersion || cancel.IsCancellationRequested) return;
            summaryLine.Text=(review.Planned ? "TREDICT    /    " : "")+review.Name;
            coverage.Text=$"{Time(review.Active)} actives   ·   {Measure(review.Watts,"W")}   ·   {Measure(review.Cadence,"tr/min")}   ·   {Measure(review.Pulse,"bpm")}   ·   {review.Missing} s sans puissance"+
                (review.Legacy ? "   ·   Détail indisponible sur cette ancienne séance" : "");
            steps=review.Steps;
            efforts=review.Results;
            if(steps.Length>0 || efforts.Length>0) RenderReview(0);
        }
        catch(Exception) { if(!cancel.IsCancellationRequested && request==reviewVersion) coverage.Text="Bilan indisponible. Sortie conservée."; }
    }

    private static string Measure(double? n,string unit)=>n is double x ? $"{x:0} {unit}" : "—";
    private static string Time(double seconds)=>$"{(int)seconds/60}:{(int)seconds%60:00}";

    private void RenderReview(int start)
    {
        int count=steps.Length+efforts.Length;
        if(start<0 || start>=count) return;
        pageStart=start;
        pages.Visible=count>PageSize;
        previousPage.Disabled=start==0;
        nextPage.Disabled=start+PageSize>=count;
        pageRange.Text=$"{start+1}–{Math.Min(start+PageSize,count)} / {count}";
        foreach(var old in comparison.GetChildren()) { comparison.RemoveChild(old);old.QueueFree(); }
        void Cell(string value,Color color,int width=110)
        {
            var cell=Text(value,18,color,Digits);
            cell.SizeFlagsHorizontal=SizeFlags.ExpandFill;
            cell.CustomMinimumSize=new(width,0);
            cell.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            cell.TooltipText=value;
            comparison.AddChild(cell);
        }
        if(efforts.Length>0)
        {
            Cell("Segment",Muted,215);
            foreach(string header in new[]{"Distance","Chrono","Puissance moy.","Ancien record","Écart","Résultat"}) Cell(header,Muted);
            foreach(var e in efforts.Skip(start).Take(PageSize))
            {
                var s=TimedSection.For(e.Link)!;
                bool improved=e.Seconds<e.Previous;
                Cell(s.Name,Paper,215);
                Cell(s.Length>=1000 ? $"{s.Length/1000:0.00} km" : $"{s.Length:0} m",Paper);
                Cell(SectionDisplay.Duration(e.Seconds),Paper);
                Cell(Measure(e.Watts,"W"),Paper);
                Cell(e.Previous is double t ? SectionDisplay.Duration(t) : "—",Muted);
                Cell(e.Previous is double best ? SectionDisplay.Difference(e.Seconds-best) : "—",improved ? Lime : Paper);
                Cell(improved ? "Record" : e.Previous==null ? "Référence" : "Terminé",improved ? Lime : Paper);
            }
            return;
        }
        Cell("Étape",Muted,215);
        foreach(string label in new[]{"Réalisé / prévu","Plan → ajusté","Puissance moy.","Cadence / cible","Temps à ±10 %","Résultat"}) Cell(label,Muted);
        foreach(var step in steps.Skip(start).Take(PageSize))
        {
            var p=step.Plan;
            Cell(p.Name,Paper,215);
            Cell(p.Distance ? $"{step.Metres:0} / {p.Length:0} m" : $"{Time(step.Seconds)} / {Time(p.Length)}",Paper);
            Cell(p.Watts.HasValue ? $"{p.Watts} → {Measure(step.Adjusted,"W")}" : "Libre",Muted);
            Cell(Measure(step.Actual,"W"),Paper);
            Cell($"{step.Cadence?.ToString("0")??"—"} / {p.Cadence?.ToString()??"—"}",Paper);
            Cell(step.Seconds>0 && step.Adjusted!=null ? $"{step.Hits*100.0/step.Seconds:0} %" : "—",Paper);
            Cell(step.Passed switch {true=>"Réussi",false=>"Hors cible",_=>step.Completed ? "Terminé" :
                step.Seconds>0 ? "Incomplet" : "Non démarré"},step.Passed switch {true=>Lime,false=>Coral,_=>Muted});
        }
    }
}
