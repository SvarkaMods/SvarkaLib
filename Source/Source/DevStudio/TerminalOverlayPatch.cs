using SvarkaLib.Core;
using SvarkaLib.Settings;
using SvarkaLib.UI;
using UnityEngine;
using Verse;

namespace SvarkaLib.DevStudio
{
    public class SvarkaTerminalButtonOverlay : Window
    {
        public override Vector2 InitialSize => new Vector2(165f, 36f);
        protected override float Margin => 0f;

        public SvarkaTerminalButtonOverlay()
        {
            layer = WindowLayer.Super;
            doWindowBackground = false;
            drawShadow = false;
            preventCameraMotion = false;
            absorbInputAroundWindow = false;
            closeOnClickedOutside = false;
            closeOnCancel = false;
            closeOnAccept = false;
            focusWhenOpened = false;
        }

        protected override void SetInitialSizeAndPosition()
        {
            windowRect = new Rect(12f, 12f, 165f, 36f);
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (SvarkaLibMod.Settings == null || !SvarkaLibMod.Settings.enableModCreatorMode)
            {
                Close(false);
                return;
            }

            if (Find.WindowStack != null && Find.WindowStack.IsOpen<SvarkaTerminalWindow>())
                return;

            GUI.color = new Color(0.98f, 0.45f, 0.09f);
            if (Widgets.ButtonText(inRect, "[>_] Svarka Terminal"))
            {
                Find.WindowStack.Add(new SvarkaTerminalWindow());
            }
            GUI.color = Color.white;
        }
    }

    public static class TerminalOverlayPatch
    {
        public static void Apply()
        {
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                SafeLogger.RunSafe("TerminalOverlayPatch", () =>
                {
                    if (SvarkaLibMod.Settings != null && SvarkaLibMod.Settings.enableModCreatorMode)
                    {
                        EnsureOverlayOpen();
                    }
                });
            });
        }

        public static void EnsureOverlayOpen()
        {
            if (Find.WindowStack != null && !Find.WindowStack.IsOpen<SvarkaTerminalButtonOverlay>())
            {
                Find.WindowStack.Add(new SvarkaTerminalButtonOverlay());
            }
        }
    }
}
