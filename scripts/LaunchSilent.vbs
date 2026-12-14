Set ws = CreateObject("WScript.Shell")
scriptDir = CreateObject("Scripting.FileSystemObject").GetParentFolderName(WScript.ScriptFullName)
exePath = scriptDir & "\GeminiFloatingBall.exe"
ws.Run """" & exePath & """", 0, False
