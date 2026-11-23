namespace Godbless.Core.Shell;

// Serit her zaman en ustte durmali. Dogrudan seritte acilista TOPMOST'un aralikli olarak kayboldugu goruldu
// (2026-11-24, kaynagi belirsiz); bu yuzden saniyelik yoklamada kontrol edilip gerekirse yeniden verilir.
public static class ZOrderPolicy
{
    public static bool NeedsTopmost(ShellLayout layout, bool visible, bool isTopmost) =>
        layout == ShellLayout.Strip && visible && !isTopmost;
}
