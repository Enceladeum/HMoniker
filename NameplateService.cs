namespace HMoniker;

using System;
using System.Collections.Generic;
using Dalamud.Game.Gui.NamePlate;
using Dalamud.Plugin.Services;

public sealed class NameplateService : IDisposable
{
    private readonly Plugin plugin;
    private readonly INamePlateGui namePlateGui;

    public NameplateService(Plugin plugin, INamePlateGui namePlateGui)
    {
        this.plugin = plugin;
        this.namePlateGui = namePlateGui;
        this.namePlateGui.OnNamePlateUpdate += OnNamePlateUpdate;
    }

    private void OnNamePlateUpdate(INamePlateUpdateContext context, IReadOnlyList<INamePlateUpdateHandler> handlers)
    {
        foreach (var handler in handlers)
        {
            if (handler.PlayerCharacter is not { } pc) continue;
            if (!plugin.TryGetActiveName(pc, out var name, out var hideFc, out var hideName, out var hideTitle, out var hideStatus)) continue;

            // Hide name wins over any composed override: blank the plate name outright.
            if (hideName)
            {
                handler.Name = string.Empty;
            }
            else if (!string.IsNullOrWhiteSpace(name))
            {
                var real = pc.Name.TextValue;
                if (name != real) handler.Name = name;
            }

            if (hideFc) handler.FreeCompanyTag = string.Empty;

            // Hide title: DisplayTitle is the game's own "show the title?" DrawFlags bit, so clearing it
            // suppresses the title regardless of its text (stock, or a custom one set by Honorific). This is
            // the title analogue of blanking Name / FreeCompanyTag above.
            if (hideTitle) handler.DisplayTitle = false;

            // Hide status: the status prefix is the online-status BitmapFontIcon that rides in front of the
            // name (AFK chair, party P / party-leader PL, RP, busy, mentor, etc.). RemoveStatusPrefix writes a
            // sentinel the game's own prefix setters will not overwrite, so it survives the rest of the plate
            // rebuild - the icon analogue of blanking Name / FreeCompanyTag above. HMS wants this so a synced
            // monster's plate does not carry the host's own party-leader tag.
            if (hideStatus) handler.RemoveStatusPrefix();
        }
    }

    public void Dispose() => namePlateGui.OnNamePlateUpdate -= OnNamePlateUpdate;
}
