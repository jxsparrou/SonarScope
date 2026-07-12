using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System;
using System.Threading.Tasks;

namespace PowerToys.SonarExtension;

public class MuteMicCommand : InvokableCommand
{
    public override ICommandResult Invoke()
    {
        try
        {
            Task.Run(async () => {
                await SonarClient.InitAsync();
                
                string volJson = await SonarClient.MakeRequestAsync("GET", "/volumeSettings/classic");
                bool currentlyMuted = ParseMute(volJson, "chatCapture");
                bool targetMute = !currentlyMuted;

                await SonarClient.MakeRequestAsync("PUT", $"/volumeSettings/classic/chatCapture/Mute/{targetMute.ToString().ToLower()}");
            }).GetAwaiter().GetResult();

            return CommandResult.KeepOpen();
        }
        catch
        {
            return CommandResult.KeepOpen();
        }
    }

    private bool ParseMute(string json, string channel)
    {
        int idx = json.IndexOf("\"" + channel + "\"");
        if (idx == -1) return false;
        
        int muteIdx = json.IndexOf("\"muted\":", idx);
        if (muteIdx == -1) return false;
        int start = muteIdx + 8;
        int end = json.IndexOfAny(new char[] { ',', '}' }, start);
        if (end == -1) return false;
        string muteStr = json.Substring(start, end - start).Trim().ToLower();
        return muteStr == "true";
    }
}
