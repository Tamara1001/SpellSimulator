// red25b: filtro de errores del navegador para la build WebGL.
// El cargador de Unity convierte en un alert cualquier error o promesa rechazada sin catch de la página. Algunos rechazos son del
// navegador y no del juego: el permiso para capturar el mouse (Chrome 130+ pregunta y rechaza la promesa de requestPointerLock con
// «not granted»), pantalla completa o audio sin gesto. Esos no rompen nada: se anotan en la consola y no se muestra el alert.
// Cualquier otro error sigue el camino normal de Unity.
(function () {
  var benign = [
    'not granted', 'pointer lock', 'pointerlock', 'requestpointerlock', 'exited the lock', 'wrongdocumenterror',
    'notallowederror', 'permission denied', 'user gesture', 'fullscreen', 'the play() request was interrupted',
    'play() failed because the user'
  ];
  function isBenign(message) {
    var m = String(message || '').toLowerCase();
    for (var i = 0; i < benign.length; i++) if (m.indexOf(benign[i]) !== -1) return true;
    return false;
  }
  var previous = Module.errorHandler;
  Module.errorHandler = function (message, filename, lineno) {
    if (isBenign(message)) {
      console.warn('[SpellSimulator] error del navegador ignorado (permiso o gesto): ' + message);
      return true; // true: el cargador no muestra el alert
    }
    return typeof previous === 'function' ? previous(message, filename, lineno) : false;
  };
})();
