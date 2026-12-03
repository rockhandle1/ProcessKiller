using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading;

namespace ProcessKiller
{
    internal class Program
    {
        static void Main(string[] args)
        {
            if (args.Length < 1)
            {
                PrintUsage();
                return;
            }

            string targetName = NormalizeName(args[0]);
            string? conditionName = null;
            string? conditionMode = null;
            bool terminate = false;
            bool untilTerminate = false;
            bool terminated = false;
            int waitSeconds = 0;

            for (int i = 1; i < args.Length; i++)
            {
                if (args[i].Equals("--terminate", StringComparison.OrdinalIgnoreCase))
                {
                    terminate = true;
                }
                else if (args[i].Equals("--until-terminate", StringComparison.OrdinalIgnoreCase))
                {
                    terminate = true;
                    untilTerminate = true;
                }
                else if (args[i] is "--when-running" or "--when-not-running")
                {
                    conditionMode = args[i];
                }
                else if (args[i].Equals("--wait-seconds", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length ||
                        !int.TryParse(args[++i], out waitSeconds) ||
                        waitSeconds < 0)
                    {
                        Console.WriteLine("--wait-seconds must be followed by a non-negative number.");
                        return;
                    }
                }
                else if (conditionName is null)
                {
                    conditionName = NormalizeName(args[i]);
                }
                else
                {
                    Console.WriteLine($"Unexpected argument: {args[i]}");
                    PrintUsage();
                    return;
                }
            }

            if ((conditionName is null) != (conditionMode is null))
            {
                Console.WriteLine("Provide both a condition name and a mode, or neither.");
                return;
            }

            if (waitSeconds > 0 && conditionMode != "--when-not-running")
            {
                Console.WriteLine("--wait-seconds can only be used with --when-not-running.");
                return;
            }

            Console.WriteLine($"Monitoring target \"{targetName}\".");
            if (conditionName is not null)
                Console.WriteLine($"Condition: \"{conditionName}\" {conditionMode}.");

            if (waitSeconds > 0)
                Console.WriteLine($"Will wait {waitSeconds} second(s), then recheck the condition.");

            if (untilTerminate)
                Console.WriteLine("Running until application is terminated.");
            if (!terminate)
                Console.WriteLine("Dry run: no processes will be terminated.");

            Console.WriteLine("Press Ctrl+C to stop.");

            while (true)
            {
                try
                {
                    bool shouldAct = ConditionIsMet(conditionName, conditionMode);

                    if (shouldAct)
                    {
                        Process[] targets = Process.GetProcessesByName(targetName);
                        if (untilTerminate && targets.Length == 0 && terminated) 
                        {
                            //See if the process is closed after 10 seconds
                            Console.WriteLine("Checking if application has been terminated again after 10 seconds...");
                            Thread.Sleep(TimeSpan.FromSeconds(10));
                            targets = Process.GetProcessesByName(targetName);
                            if (targets.Length == 0) 
                            {
                                Console.WriteLine("Application terminated. Exiting ProcessKiller.");
                                return;
                            }
                            terminated = false;
                        }
                        foreach (Process target in targets)
                        {
                            using (target)
                            {
                                try
                                {
                                    Console.WriteLine(
                                        $"Target found: {target.ProcessName}, PID {target.Id}.");

                                    if (waitSeconds > 0)
                                    {
                                        Console.WriteLine($"Waiting {waitSeconds} second(s) before rechecking...");
                                        Thread.Sleep(TimeSpan.FromSeconds(waitSeconds));

                                        if (!ConditionIsMet(conditionName, conditionMode))
                                        {
                                            Console.WriteLine("Condition changed; target was not acted on.");
                                            continue;
                                        }

                                        // Confirm this same target process is still running.
                                        try
                                        {
                                            if (target.HasExited)
                                            {
                                                Console.WriteLine("Target exited during the wait.");
                                                continue;
                                            }
                                        }
                                        catch (InvalidOperationException)
                                        {
                                            continue;
                                        }
                                    }

                                    if (terminate)
                                    {
                                        target.Kill();
                                        Console.WriteLine(
                                            $"Termination requested for PID {target.Id}.");
                                        terminated = true;
                                    }
                                    else
                                    {
                                        Console.WriteLine("Dry run: no action taken.");
                                    }
                                }
                                catch (InvalidOperationException)
                                {
                                    // The process exited before it could be handled.
                                }
                                catch (Win32Exception ex)
                                {
                                    Console.WriteLine($"Could not access or terminate the process: {ex.Message}");
                                }
                            }
                        }
                    }
                }
                catch (Win32Exception ex)
                {
                    Console.WriteLine($"Could not check processes: {ex.Message}");
                }

                Thread.Sleep(1000);
            }
        }

        private static bool ConditionIsMet(string? conditionName, string? conditionMode)
        {
            if (conditionName is null || conditionMode is null)
                return true;

            bool conditionIsRunning =
                Process.GetProcessesByName(conditionName).Length > 0;

            return conditionMode == "--when-running"
                ? conditionIsRunning
                : !conditionIsRunning;
        }

        private static string NormalizeName(string name)
        {
            return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? name[..^4]
                : name;
        }

        private static void PrintUsage()
        {
            Console.WriteLine(
                "Usage: ProcessKiller <target-name> " +
                "[<condition-name> --when-running|--when-not-running] " +
                "[--wait-seconds N] [--terminate|--until-terminate]");
        }
    }
}
