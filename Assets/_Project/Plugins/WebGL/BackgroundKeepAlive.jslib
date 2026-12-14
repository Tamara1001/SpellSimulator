// red31: avisa a BackgroundKeepAlive.jspre si hay una sala abierta.
mergeInto(LibraryManager.library, {
  SpellSim_KeepAlive: function (on) {
    if (Module.spellKeepAlive) Module.spellKeepAlive(on);
  }
});
