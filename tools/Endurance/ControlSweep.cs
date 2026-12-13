using CyclingSimulator.Infrastructure;
using System.Buffers.Binary;

// In-memory transport only. virtual time advances when LiveErg requests its next interval.
internal static class ControlSweep
{
    private sealed class Clock : TimeProvider
    {
        public long Milliseconds;
        public override long TimestampFrequency=>1000;
        public override long GetTimestamp()=>Milliseconds;
    }

    public static async Task<int> Run()
    {
        var random=new Random(40961);
        int writes=0,stops=0,cycles=0;
        const int trials=5000;
        for(int i=0;i<trials;i++)
        {
            var clock=new Clock();
            var sensor=new BluetoothFeed(clock);
            int step=random.Next(1,6),min=random.Next(26);
            var range=new ErgLimits(min,min+(350-min)/step*step,step){SupportsGrade=true};
            bool grade=i%2==0;
            int fault=i/2%10;
            int remaining=random.Next(80,480);
            int? previous=null;
            long last=-1000;
            bool stopped=false,armed=false,started=false;
            var ended=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Exception? error=null;
            Task FakeWrite(byte[] data,CancellationToken token)
            {
                if(stopped) throw new InvalidDataException("Post-stop write");
                if(data[0]==8)
                {
                    if(!armed || !started) throw new InvalidDataException("Spurious stop");
                    stops++;
                    stopped=true;
                    if(fault==9) throw new IOException("Synthetic unconfirmed stop");
                    return Task.CompletedTask;
                }
                return sensor.BeginWrite(token,()=>{
                    if(data[0]==0 && !armed) armed=true;
                    else if(data[0]==7 && previous!=null && !started) started=true;
                    else
                    {
                        if(!armed || data[0]!=(grade ? 17 : 5)) throw new InvalidDataException("Incorrect mode");
                        int n=BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(grade ? 3 : 1));
                        bool invalid=grade ? Math.Abs(n)>200 : n<min || n>range.Maximum || (n-min)%step!=0;
                        if(invalid || (previous is null ? n!=(grade ? 0 : min) :
                            Math.Abs(n-previous.Value)>(grade ? 10 : 5) || clock.Milliseconds-last<1000))
                            throw new InvalidDataException("Incorrect step or timing");
                        if(!grade && sensor.Erg.Relieving && previous.HasValue && n>previous)
                            throw new InvalidDataException("Load increase while relieving");
                        if(remaining==0 && fault==8) throw new IOException("Synthetic refusal");
                        if(remaining==0) throw new InvalidDataException("Unexpected load after fault");
                        previous=n;
                        last=clock.Milliseconds;
                        writes++;
                    }
                    return Task.CompletedTask;
                });
            }
            Task Tick(CancellationToken token)
            {
                clock.Milliseconds+=1000;
                cycles++;
                sensor.Recording(true);
                if(--remaining>0)
                {
                    sensor.Bike(new(27,random.Next(50,121),random.Next(600)));
                    if(grade) sensor.SetGrade(6*Math.Sin(cycles*.036));
                    else sensor.SetPower(cycles%140<70 ? 470 : 5);
                }
                else switch(fault)
                {
                    case 0: sensor.Recording(false); break;
                    case 1: clock.Milliseconds+=2100; sensor.Watchdog(); break;
                    case 2: sensor.Disconnected(false); break;
                    case 3: sensor.Bike(new(null,49,null)); break;
                    case 4: sensor.Bike(new(null,null,-1)); break;
                    case 5: sensor.Bike(new(null,double.NaN,null)); break;
                    case 6: clock.Milliseconds+=1100; sensor.Bike(new(null,85,null)); break;
                    case 7: sensor.Bike(new(null,null,32767)); break;
                    case 8:
                        sensor.Bike(new(24,90,110));
                        if(grade) sensor.SetGrade(previous>0 ? -2 : 2);
                        else sensor.SetPower(previous>160 ? min : range.Maximum);
                        break;
                    default: sensor.CancelErg(); break;
                }
                if(remaining<=0 && fault!=8 && !token.IsCancellationRequested)
                    throw new InvalidDataException("Control survived fault");
                return Task.CompletedTask;
            }
            sensor.Bike(new(20,88,137));
            sensor.Recording(true);
            sensor.OfferErg(range,async (feed,limits,token)=>{
                try { await LiveErg.Run(limits,()=>feed.Requested,feed.Applied,FakeWrite,Tick,token,grade); }
                catch(Exception e) when (e is OperationCanceledException && token.IsCancellationRequested ||
                    e is IOException && fault==8 && remaining==0 || e is StopUnconfirmedException && fault==9) {throw;}
                catch(Exception e) {error=e;throw;}
                finally {ended.TrySetResult();}
            });
            if(!sensor.EnableErg(200,grade)) throw new InvalidDataException("Start declined");
            await ended.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await sensor.StandDown();
            if(error!=null) throw new InvalidDataException($"Fault case {i}",error);
            sensor.Bike(new(25,82,150));
            if(!stopped || remaining!=0 || sensor.Erg.Busy || sensor.Erg.Goal!=null ||
                (fault==9 && sensor.Erg.Limits!=null)) throw new InvalidDataException($"Unsafe termination {i}");
        }
        Console.WriteLine($"CONTROL trials={trials} cycles={cycles} targetWrites={writes} stopAttempts={stops} transport=memory");
        return 0;
    }
}
