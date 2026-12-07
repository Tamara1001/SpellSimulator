using SpellSimulator.Compiler;

namespace SpellSimulator.World
{
    /// <summary>
    /// Si un hechizo compilado es el sello que pide un ejercicio de tutorial (Docs/TUTORIALES_PLAN.md): valido, con ese sigilo y, si el
    /// ejercicio pide un signo, con esa manifestacion; si no pide signo, sin ninguna manifestacion de signo. Regla pura (test EditMode).
    /// </summary>
    public static class TutorialSealMatch
    {
        public static bool Matches(in SpellIR ir, string sigil, string signId)
        {
            if (!ir.valid || string.IsNullOrEmpty(sigil) || ir.sigilId != sigil) return false;
            bool any = false, found = false;
            if (ir.manifestations != null)
                foreach (var m in ir.manifestations)
                {
                    if (string.IsNullOrEmpty(m.Id) || m.Id == Manifestations.None || m.Id == Manifestations.Aura) continue;
                    any = true;
                    if (m.Id == signId) found = true;
                }
            return string.IsNullOrEmpty(signId) ? !any : found;
        }
    }
}
