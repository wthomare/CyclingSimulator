using CyclingSimulator.Infrastructure;
using System.Text;

// Ephemeral credential, entered locally on a console with echo disabled.
if (Console.IsInputRedirected || args.Length != 0) return 2;
Console.Write("Jeton personnel Tredict en lecture (saisie masquée, Entrée pour lancer) : ");
var input = new StringBuilder();
while (true)
{
    var key = Console.ReadKey(true);
    if (key.Key == ConsoleKey.Escape) return 2;
    if (key.Key == ConsoleKey.Enter) break;
    if (key.Key == ConsoleKey.Backspace && input.Length > 0) input.Length--;
    else if (!char.IsControl(key.KeyChar)) input.Append(key.KeyChar);
}
Console.WriteLine();
if (input.Length == 0) return 2;
using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(30));
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
try
{
    var today = DateTimeOffset.UtcNow;
    string token = input.ToString();
    input.Clear();
    var result = await new TredictReadProbe(client).CheckAsync(token, today.AddDays(-7), today.AddDays(21), stop.Token);
    Console.WriteLine($"Séances cyclistes : {result.CyclingCount}.");
    if (result.Workout is {} workout)
        Console.WriteLine($"CRC et structure FIT vérifiés. {workout.Steps} étapes, dont {workout.Repeats} répétitions par nombre. Sport cycliste indiqué par {(workout.CyclingDeclared ? "le FIT et le calendrier" : "le calendrier")}.");
    else Console.WriteLine("Calendrier accessible. Aucune séance cycliste à télécharger dans cette période.");
    return 0;
}
catch (InvalidDataException e) { Console.Error.WriteLine(e.Message); }
catch (OperationCanceledException) { Console.Error.WriteLine("Délai dépassé ou essai interrompu."); }
catch (HttpRequestException e) { Console.Error.WriteLine($"Tredict HTTP {e.StatusCode?.ToString() ?? "indisponible"}"); }
catch (Exception e) { Console.Error.WriteLine($"Échec du diagnostic : {e.GetType().Name}"); }
return 1;
