// Scrambled Net - Unity port
// Copyright (C) 2026 Bruno Drago
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License version 2
// as published by the Free Software Foundation (see LICENSE).
//
// This program is distributed WITHOUT ANY WARRANTY; see LICENSE.

using ScrambledNet.Server;

// Runs once and leaves: 0 if all went well, 1 if something failed, 2 for a wrong command.
if (args is not (["--folder", _] or ["--firestore"]))
{
    Console.Error.WriteLine("Usage: ScrambledNet.Server --folder <folder of the ranking>");
    Console.Error.WriteLine("       ScrambledNet.Server --firestore");
    Console.Error.WriteLine("The second one reads firebase.json from the folder in CREDENTIALS_DIRECTORY.");
    return 2;
}

try
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
    IRankingStore store = args.Length == 2 ? new FileStore(args[1]) : OpenFirestore(http);
    var job = new RankingJob(store, TimeProvider.System, Console.Error.WriteLine);
    JobReport report = job.Run();
    Console.WriteLine($"accepted {report.Accepted}, refused {report.Refused}, failed {report.Failed}, "
        + $"reported {report.Reported}, hidden {report.Hidden}, removed {report.Removed}, expired {report.Expired}");
    return 0;
}
catch (Exception exception)
{
    // Only the kind of error: its message could show data that does not belong in a log.
    string status = exception is HttpRequestException { StatusCode: { } code } ? $" {(int)code}" : "";
    Console.Error.WriteLine($"The visit failed: {exception.GetType().Name}{status}");
    return 1;
}

static FirestoreStore OpenFirestore(HttpClient http)
{
    // The emulator accepts this word instead of a key, and never reaches the real database.
    if (Environment.GetEnvironmentVariable("FIRESTORE_EMULATOR_HOST") is { Length: > 0 } emulator)
        return new FirestoreStore(http, "demo-scrambled-net", "owner", "http://" + emulator);

    string folder = Environment.GetEnvironmentVariable("CREDENTIALS_DIRECTORY")
        ?? throw new InvalidOperationException("CREDENTIALS_DIRECTORY is missing.");
    ServiceAccount account = ServiceAccount.Read(Path.Combine(folder, "firebase.json"));
    return new FirestoreStore(http, account.ProjectId, account.GetToken(http, DateTimeOffset.UtcNow));
}
