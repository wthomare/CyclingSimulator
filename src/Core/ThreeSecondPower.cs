namespace CyclingSimulator.Core;

// Each observation is a persisted second. Zero is coasting, a missing reading breaks the window.
public sealed class ThreeSecondPower
{
    private long? last;
    private double? previous, current;
    public double? Average { get; private set; }

    public void Reset()
    {
        last=null;
        previous=current=Average=null;
    }

    public void Add(long slot, double? watts)
    {
        if(watts is not double value || !double.IsFinite(value) || value<0) { Reset(); return; }
        if(slot==last) return;
        if(slot!=last+1) Reset();
        Average=(previous+current+value)/3;
        previous=current;
        current=value;
        last=slot;
    }
}
