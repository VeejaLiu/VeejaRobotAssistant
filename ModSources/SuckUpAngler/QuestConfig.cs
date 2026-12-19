using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace SuckUpAngler;

public sealed class QuestConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [DefaultValue(true)]
    public bool RepeatQuests { get; set; } = true;
}
