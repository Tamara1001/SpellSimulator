using System.Diagnostics;

namespace SpellSimulator.DebugTools
{
    /// <summary>
    /// auditoria-quickwins (#22): registro que solo existe en el Editor y en las Development Build. En una build final el compilador
    /// borra la llamada entera, argumentos incluidos (no se arma el texto con <c>.name</c> ni se reserva memoria): el mundo reactivo
    /// escribía una línea por ignición, apagado y rotura, decenas por tick en un incendio.
    /// </summary>
    public static class DevLog
    {
        [Conditional("DEVELOPMENT_BUILD"), Conditional("UNITY_EDITOR")]
        public static void Info(string message) => UnityEngine.Debug.Log(message);
    }
}
