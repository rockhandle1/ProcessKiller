# ProcessKiller
Process killer continuously monitors for a program on your Windows computer by process name. If it detects it running, it will request termination.

## Usage
- Open a powershell or cmd window
- Run it with ```./ProcessKiller.exe [TargetExeName] --terminate```
	- Alternatively use ```--until-terminate``` to exit ProcessKiller after the application is terminated for the first time
- You can dry run it without --terminate or --until-terminate

You may optionally add a condition for if another program is running or not
```
ProcessKiller.exe [TargetExeName] --when-running [ConditionalExeName] --terminate
```
```--when-not-running``` supports adding a delay before the first check
```
ProcessKiller.exe [TargetExeName] --when-not-running [ConditionalExeName] --wait-seconds [WaitTime] --terminate
```
