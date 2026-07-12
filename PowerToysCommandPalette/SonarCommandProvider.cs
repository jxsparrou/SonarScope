using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System.Collections.Generic;

namespace PowerToys.SonarExtension;

public class SonarCommandProvider : CommandProvider
{
    private readonly ICommandItem[] _commands;

    public SonarCommandProvider()
    {
        var volIcon = IconHelpers.FromRelativePath(@"Assets\VolumeIcon.jpg");

        _commands = new ICommandItem[]
        {
            new CommandItem(new LaunchControllerCommand("--quick-edit"))
            {
                Title = "Show Sonar Flyout",
                Subtitle = "Pops up the borderless quick volume mixer flyout at your mouse cursor.",
                Icon = volIcon
            },
            new CommandItem(new LaunchControllerCommand("--open"))
            {
                Title = "Open Sonar Controller",
                Subtitle = "Opens the full mixer console window.",
                Icon = volIcon
            },
            new CommandItem(new MuteMicCommand())
            {
                Title = "Mute Mic (Sonar)",
                Subtitle = "Toggles mute status on your microphone channel.",
                Icon = volIcon
            }
        };
    }

    public override ICommandItem[] TopLevelCommands()
    {
        return _commands;
    }
}
