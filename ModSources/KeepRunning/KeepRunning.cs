using System;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;

namespace KeepRunning;

public sealed class KeepRunning : Mod
{
    public override void Load() => IL_Main.DoUpdate += ContinueWorldUpdate;

    public override void Unload() => IL_Main.DoUpdate -= ContinueWorldUpdate;

    private void ContinueWorldUpdate(ILContext il)
    {
        var cursor = new ILCursor(il);

        // Only this path resets item use and mouse buttons before pausing an
        // inactive single-player game. Keep the real focus state and those resets.
        if (!cursor.TryGotoNext(
                i => i.MatchStsfld<Main>(nameof(Main.mouseXButton2Release)),
                i => i.MatchLdsfld<Main>(nameof(Main.gameMenu)),
                i => i.MatchBrfalse(out _),
                i => i.MatchCall<Main>("UpdateMenu"),
                i => i.MatchLdcI4(1),
                i => i.MatchStsfld<Main>(nameof(Main.gamePaused)),
                i => i.MatchRet()))
        {
            Logger.Warn("Unrecognized focus pause branch in Main.DoUpdate. Leaving game behavior unchanged.");
            return;
        }

        var afterInputReset = cursor.Index + 1;
        // Rejoin after the foreground-only cursor change, before CanPauseGame.
        if (!cursor.TryGotoNext(MoveType.After,
                i => i.MatchLdarg(0),
                i => i.MatchLdcI4(0),
                i => i.MatchCall<Game>("set_IsMouseVisible")))
        {
            Logger.Warn("Missing focus resume point in Main.DoUpdate. Leaving game behavior unchanged.");
            return;
        }

        var resume = cursor.MarkLabel();
        cursor.Index = afterInputReset;
        cursor.EmitDelegate<Func<bool>>(static () =>
            !Main.gameMenu && ModContent.GetInstance<BackgroundConfig>().RunInBackground);
        cursor.Emit(OpCodes.Brtrue, resume);
        Logger.Info("Installed single-player focus pause hook.");
    }
}
