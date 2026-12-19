// Live radio shares the workshop speaker graph and Unity AudioContext with the
// television. Each has its own media element, gain and transport lifetime.
mergeInto(LibraryManager.library, {
  $TLMRadio: {
    active: null,

    play: function (s) {
      var pending = s.audio.play();
      if (pending) pending.catch(function (error) {
        if (s !== TLMRadio.active || s.paused || error.name === 'AbortError') return;
        s.failed = true;
      });
    },

    stop: function () {
      var s = TLMRadio.active;
      if (!s) return;
      TLMRadio.active = null;
      s.audio.onended = s.audio.onerror = null;
      s.audio.muted = true;
      s.audio.pause();
      s.audio.removeAttribute('src');
      s.audio.load();
      if (s.nodes) s.nodes.forEach(function (node) { node.disconnect(); });
    }
  },

  TLM_RadioOpen__deps: ['$TLMRadio', '$TLMReceiver'],
  TLM_RadioOpen: function (url) {
    TLMRadio.stop();
    var audio = new Audio();
    var s = TLMRadio.active = {audio: audio, paused: false, failed: false};
    try {
      audio.crossOrigin = 'anonymous';
      audio.onerror = audio.onended = function () { s.failed = true; };
      TLMReceiver.attachSpeaker(s, audio);
      if (!s.nodes) { s.failed = true; return; }
      var ctx = s.volume.context;
      if (ctx.state === 'suspended') ctx.resume().catch(function () {});
      audio.src = UTF8ToString(url);
      TLMRadio.play(s);
    } catch (e) { s.failed = true; }
  },

  TLM_RadioPoll__deps: ['$TLMRadio'],
  TLM_RadioPoll: function (gain, pan) {
    var s = TLMRadio.active;
    if (!s || s.failed) return -1;
    if (s.paused) return 0;
    s.volume.gain.value = gain;
    s.pan.pan.value = pan;
    // A successful HTTP response alone is not evidence of decoded audio.
    return s.volume.context.state === 'running' ? s.audio.currentTime : 0;
  },

  TLM_RadioPause__deps: ['$TLMRadio'],
  TLM_RadioPause: function (paused) {
    var s = TLMRadio.active;
    if (!s || s.failed || s.paused === !!paused) return;
    s.paused = !!paused;
    if (s.paused) {
      s.volume.gain.value = 0;
      s.audio.pause();
    } else TLMRadio.play(s);
  },

  TLM_RadioStop__deps: ['$TLMRadio'],
  TLM_RadioStop: function () { TLMRadio.stop(); }
});
