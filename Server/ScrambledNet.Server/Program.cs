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
if (args is not ["--folder", string folder])
{
    Console.Error.WriteLine("Usage: ScrambledNet.Server --folder <folder of the ranking>");
    return 2;
}

try
{
    var job = new RankingJob(new FileStore(folder), TimeProvider.System, Console.Error.WriteLine);
    JobReport report = job.Run();
    Console.WriteLine($"accepted {report.Accepted}, refused {report.Refused}, failed {report.Failed}");
    return 0;
}
catch (Exception exception)
{
    // Only the kind of error: its message could show data that does not belong in a log.
    Console.Error.WriteLine($"The visit failed: {exception.GetType().Name}");
    return 1;
}
