namespace MHS5200A.Studio;
public sealed class SweepTracker
{
    public long Completed{get;private set;}public double? Progress{get;private set;}
    double start,end;bool logarithmic,armed;
    public void Begin(double from,double to,bool log){start=from;end=to;logarithmic=log;Completed=0;Progress=null;armed=false;}
    public bool Observe(double frequency)
    {
        var point=OperationPreview.SweepPoint(start,end,logarithmic,frequency);if(point is null)return false;
        double next=point.Value.X;if(armed&&next<.35&&Progress is double old&&old-next>.35){Completed++;armed=false;}
        if(next>.7)armed=true;Progress=next;return true;
    }
    public void ResetCount(){Completed=0;}
    public void Suspend(){armed=false;}
}
