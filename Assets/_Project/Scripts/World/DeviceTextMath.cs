using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// textos24: qué texto muestra un cartel según con qué se juega. Cada cartel trae su texto de PC y, si hace falta, el de mandos y el
    /// de manos; lo que falta cae al anterior (manos → mandos → PC). Lo usa <see cref="DeviceText"/>.
    /// </summary>
    public static class DeviceTextMath
    {
        public static string For(HintDevice device, string pc, string controllers, string hands)
        {
            if (device == HintDevice.Hands && !string.IsNullOrEmpty(hands)) return hands;
            if (device != HintDevice.Pc && !string.IsNullOrEmpty(controllers)) return controllers;
            return pc ?? "";
        }
    }
}
