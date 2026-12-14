// red31: la sala sigue viva con la pestaña oculta.
// Con la pestaña tapada o en otra ventana el navegador deja de llamar a requestAnimationFrame y frena setTimeout: el juego se congela, no
// manda nada y Relay corta a los ~10 s (si era el anfitrión, se cae la sala para todos). Mientras hay sala (SpellSim_KeepAlive(1)) y la
// página está oculta, los cuadros los despierta un Worker, que no se frena. Fuera de una sala todo queda como siempre.
(function () {
  if (typeof window === 'undefined' || typeof Worker === 'undefined' || typeof document === 'undefined') return;
  var HIDDEN_FRAME_MS = 66; // ~15 cuadros por segundo con la página oculta
  var keep = false, worker = null, nextId = 1;
  var jobs = new Map();    // trabajos que despierta el Worker
  var frames = new Map();  // cuadros pedidos al navegador que todavía no llegaron
  var raf = window.requestAnimationFrame.bind(window), caf = window.cancelAnimationFrame.bind(window);
  var later = window.setTimeout.bind(window), cancelLater = window.clearTimeout.bind(window);

  function ensureWorker() {
    if (worker) return true;
    try {
      var source = 'onmessage=function(e){setTimeout(function(){postMessage(e.data.id)},e.data.ms)}';
      worker = new Worker(URL.createObjectURL(new Blob([source], { type: 'text/javascript' })));
      worker.onmessage = function (e) {
        var job = jobs.get(e.data);
        if (!job) return;
        jobs.delete(e.data);
        job();
      };
      return true;
    } catch (error) {
      console.warn('[SpellSimulator] sin Worker para el segundo plano: ' + error);
      return false;
    }
  }
  function viaWorker(job, ms) {
    var id = 'k' + (nextId++);
    jobs.set(id, job);
    worker.postMessage({ id: id, ms: ms });
    return id;
  }
  function active() { return keep && document.hidden && ensureWorker(); }

  window.requestAnimationFrame = function (callback) {
    if (active()) return viaWorker(function () { callback(performance.now()); }, HIDDEN_FRAME_MS);
    var id = raf(function (time) { frames.delete(id); callback(time); });
    frames.set(id, callback);
    return id;
  };
  window.cancelAnimationFrame = function (id) {
    if (typeof id === 'string') { jobs.delete(id); return; }
    frames.delete(id);
    caf(id);
  };
  window.setTimeout = function (callback, ms) {
    if (typeof callback !== 'function' || !active()) return later.apply(null, arguments);
    var args = Array.prototype.slice.call(arguments, 2);
    return viaWorker(function () { callback.apply(null, args); }, Math.max(0, ms || 0));
  };
  window.clearTimeout = function (id) {
    if (typeof id === 'string') jobs.delete(id); else cancelLater(id);
  };
  // El cuadro que ya estaba pedido al ocultarse no llegaría nunca: se pasa al Worker.
  function rescue() {
    if (!active()) return;
    var pending = Array.from(frames.entries());
    frames.clear();
    pending.forEach(function (entry) {
      caf(entry[0]);
      viaWorker(function () { entry[1](performance.now()); }, HIDDEN_FRAME_MS);
    });
  }
  document.addEventListener('visibilitychange', rescue);
  Module.spellKeepAlive = function (on) { keep = !!on; rescue(); };
})();
