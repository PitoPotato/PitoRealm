using System.Text;
using System.Text.Json;
using PitoRealm.Core;
using PitoRealm.Host;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = new UTF8Encoding(false);

if (args.Length == 0 || args[0] is "--help" or "-h")
{
    Console.WriteLine("PitoRealm.Host <serve|snapshot|catalog> [--db path] [--seed value]");
    return 0;
}

try
{
    string mode = args[0];
    if (mode is not ("serve" or "snapshot" or "catalog"))
        throw new ArgumentException($"Unknown mode: {mode}");
    EngineOptions options = EngineOptions.ForLocalUser() with { CountHungerTime = false };
    for (int index = 1; index < args.Length; index += 2)
    {
        if (index + 1 >= args.Length)
            throw new ArgumentException($"Missing value for {args[index]}.");
        options = args[index] switch
        {
            "--db" => options with { DatabasePath = args[index + 1] },
            "--seed" => options with { Seed = args[index + 1] },
            _ => throw new ArgumentException($"Unknown option: {args[index]}.")
        };
    }

    if (mode == "catalog")
    {
        Console.WriteLine(JsonSerializer.Serialize(JsonBridge.GetRules(), JsonBridge.Json));
        return 0;
    }

    using var engine = new PitoRealmEngine(options);
    if (mode == "snapshot")
    {
        Console.WriteLine(JsonSerializer.Serialize(engine.GetSnapshot(), JsonBridge.Json));
        return 0;
    }

    using var lifetime = new CancellationTokenSource();
    Task background = engine.RunBackgroundAsync(lifetime.Token);
    ConsoleCancelEventHandler cancel = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        lifetime.Cancel();
    };
    Console.CancelKeyPress += cancel;
    try
    {
        while (!lifetime.IsCancellationRequested)
        {
            Task<string?> readline = Console.In.ReadLineAsync(lifetime.Token).AsTask();
            if (await Task.WhenAny(readline, background) == background)
            {
                await background;
                break;
            }
            string? line = await readline;
            if (line is null)
                break;
            if (string.IsNullOrWhiteSpace(JsonBridge.Normalize(line)))
                continue;
            Console.WriteLine(JsonBridge.Handle(engine, line));
        }
    }
    catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
    {
    }
    finally
    {
        Console.CancelKeyPress -= cancel;
        lifetime.Cancel();
        await background;
    }
    return 0;
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
