// The element is deliberately off-DOM. Unity provides the WebGL texture and
// AudioContext, so suspending or switching the receiver has a single owner.
mergeInto(LibraryManager.library, {
  $TLMReceiver__deps: ['$WEBAudio', '$GL'],
  $TLMReceiver: {
    active: null,

    play: function (s) {
      if (s.paused || s.seeking || s !== TLMReceiver.active) return;
      var attempt = s.video.play();
      if (attempt) attempt.catch(function (error) {
        if (s !== TLMReceiver.active || s.paused || error.name === 'AbortError') return;
        s.error = error.name === 'NotAllowedError' ? -3 : -2;
      });
    },

    attachSpeaker: function (s, media) {
      var ctx = WEBAudio.audioContext;
      if (!ctx || s.nodes) return;
      var source = ctx.createMediaElementSource(media);
      var high = ctx.createBiquadFilter(), low = ctx.createBiquadFilter();
      high.type = 'highpass';
      high.frequency.value = 230;
      high.Q.value = .707;
      high.channelCountMode = 'explicit';
      high.channelCount = 1;
      low.type = 'lowpass';
      low.frequency.value = 3400;
      low.Q.value = .707;
      var sat = ctx.createWaveShaper();
      s.highPass = high;
      s.lowPass = low;
      s.saturation = sat;
      s.colour = -1;
      TLMReceiver.colour(s,230,3400,.055);
      s.volume = ctx.createGain();
      s.volume.gain.value = 0;
      s.pan = ctx.createStereoPanner();
      source.connect(high).connect(low).connect(sat).connect(s.volume).connect(s.pan).connect(ctx.destination);
      s.nodes = [source, high, low, sat, s.volume, s.pan];
    },

    colour: function (s, high, low, distortion) {
      if (s.colour === distortion) return;
      s.colour = distortion;
      var ctx = WEBAudio.audioContext;
      s.highPass.frequency.setTargetAtTime(high,ctx.currentTime,.025);
      s.lowPass.frequency.setTargetAtTime(low,ctx.currentTime,.025);
      var curve = new Float32Array(257);
      var drive = 1+distortion*6;
      for (var i = 0; i < curve.length; ++i) {
        var x = i / 128 - 1;
        var compressed = Math.tanh(x*drive)/Math.tanh(drive);
        var clean = x*(1.13-.17*x*x);
        curve[i] = clean+(compressed-clean)*Math.min(1,distortion*1.65);
      }
      s.saturation.curve = curve;
    },

    stop: function () {
      var s = TLMReceiver.active;
      if (!s) return;
      TLMReceiver.active = null;
      if (s.enable) document.removeEventListener('pointerdown', s.enable, true);
      if (s.frameId != null) s.video.cancelVideoFrameCallback(s.frameId);
      s.video.onended = s.video.onerror = null;
      s.video.onloadedmetadata = s.video.onseeked = null;
      if (s.hls) s.hls.close();
      s.video.muted = true;
      s.video.pause();
      s.video.removeAttribute('src');
      s.video.load();
      if (s.nodes) s.nodes.forEach(function (node) { node.disconnect(); });
      if (s.canvas) s.canvas.width = s.canvas.height = 0;
    }
  },

  TLM_TVOpen__deps: ['$TLMReceiver', '$TLMHls'],
  TLM_TVOpen: function (url, loop, width, height, preferMediaSource, position) {
    TLMReceiver.stop();
    var video = document.createElement('video');
    var s = TLMReceiver.active = {
      video: video, paused: false, error: 0, uploaded: false, enabled: false,
      stamp: -1, progress: performance.now(), next: 0
    };
    var src = UTF8ToString(url);
    var hls = preferMediaSource || /\.m3u8(?:[?#]|$)/i.test(src);
    var nativeHls = video.canPlayType('application/vnd.apple.mpegurl') || video.canPlayType('application/x-mpegURL');
    var mse = hls && (preferMediaSource || !nativeHls) && window.MediaSource && window.AbortController;
    s.seeking = !hls && position > 0;
    if (hls && !nativeHls && !mse) {
      s.error = -1;
      return 0;
    }
    video.crossOrigin = 'anonymous';
    video.playsInline = true;
    video.disablePictureInPicture = true;
    video.preload = 'auto';
    video.muted = true;
    video.loop = !!loop;
    video.onerror = function () { s.error = -2; };
    video.onended = function () { if (!loop) s.error = -6; };
    if (s.seeking) {
      video.onloadedmetadata = function () {
        if (s !== TLMReceiver.active) return;
        if (position < video.duration - .08) video.currentTime = position;
        else {
          s.seeking = false;
          TLMReceiver.play(s);
        }
      };
      video.onseeked = function () {
        if (s !== TLMReceiver.active || !s.seeking) return;
        s.seeking = false;
        TLMReceiver.play(s);
      };
    }
    // Track newly decoded frames, including a stalled picture with an
    // audio track that is still advancing. Older browsers use currentTime.
    if (video.requestVideoFrameCallback && video.cancelVideoFrameCallback) {
      s.serial = 0;
      var decoded = function () {
        if (s !== TLMReceiver.active) return;
        s.serial++;
        s.frameId = video.requestVideoFrameCallback(decoded);
      };
      s.frameId = video.requestVideoFrameCallback(decoded);
    }
    s.canvas = document.createElement('canvas');
    s.canvas.width = width;
    s.canvas.height = height;
    s.ctx = s.canvas.getContext('2d', {alpha: false});
    s.enable = function () {
      if (s !== TLMReceiver.active || !s.nodes || s.paused) return;
      s.enabled = true;
      var ctx = WEBAudio.audioContext;
      if (ctx.state === 'suspended') ctx.resume().catch(function () {});
      video.muted = false;
      if (!s.paused && video.paused) TLMReceiver.play(s);
    };
    try {
      TLMReceiver.attachSpeaker(s, video);
      document.addEventListener('pointerdown', s.enable, true);
      if (mse) {
        s.hls = TLMHls(video,src,function (reason) {
          if (s !== TLMReceiver.active) return;
          console.warn('[TV] HLS: ' + reason);
          s.error = -7;
        });
      } else video.src = src;
      TLMReceiver.play(s);
    } catch (e) { s.error = -2; }
    return s.hls ? 1 : 0;
  },

  TLM_TVPoll__deps: ['$TLMReceiver'],
  TLM_TVPoll: function (id, gain, pan, allowAudio, high, low, distortion) {
    var s = TLMReceiver.active;
    if (!s || s.error) return s ? s.error : -2;
    if (s.paused || s.seeking) return s.uploaded ? 1 : 0;
    var now = performance.now(), v = s.video;
    if (s.hls) s.hls.step(now);
    if (s.nodes) {
      if (allowAudio && !s.enabled) s.enable();
      TLMReceiver.colour(s,high,low,distortion);
      s.volume.gain.value = s.enabled ? gain : 0;
      s.pan.pan.value = pan;
    }
    if (s.uploaded && now - s.progress > 4200 && !document.hidden) return -5;
    var frame = s.serial == null ? v.currentTime : s.serial;
    if (now < s.next || v.readyState < 2 || !v.videoWidth || !frame || !v.currentTime || frame === s.stamp)
      return s.uploaded ? 1 : 0;
    if (GLctx.isContextLost() || !GL.textures[id]) return 0;
    s.next = now + 1000 / 24;
    var old = GLctx.getParameter(GLctx.TEXTURE_BINDING_2D);
    var flip = GLctx.getParameter(GLctx.UNPACK_FLIP_Y_WEBGL);
    try {
      var w = s.canvas.width, h = s.canvas.height;
      var scale = Math.min(w / v.videoWidth, h / v.videoHeight);
      var dw = Math.round(v.videoWidth * scale), dh = Math.round(v.videoHeight * scale);
      if (dw !== w || dh !== h) s.ctx.fillRect(0,0,w,h);
      s.ctx.drawImage(v, (w-dw)/2, (h-dh)/2, dw, dh);
      GLctx.bindTexture(GLctx.TEXTURE_2D,GL.textures[id]);
      GLctx.pixelStorei(GLctx.UNPACK_FLIP_Y_WEBGL,true);
      GLctx.texSubImage2D(GLctx.TEXTURE_2D,0,0,0,GLctx.RGBA,GLctx.UNSIGNED_BYTE,s.canvas);
      s.uploaded = true;
      s.stamp = frame;
      s.progress = now;
    } catch (e) { s.error = -4; }
    finally {
      GLctx.pixelStorei(GLctx.UNPACK_FLIP_Y_WEBGL,flip);
      GLctx.bindTexture(GLctx.TEXTURE_2D,old);
    }
    return s.error || 1;
  },

  TLM_TVPosition__deps: ['$TLMReceiver'],
  TLM_TVPosition: function () {
    var s = TLMReceiver.active;
    if (!s || !s.uploaded) return -1;
    return s.video.ended ? 0 : s.video.currentTime;
  },

  TLM_TVPause__deps: ['$TLMReceiver'],
  TLM_TVPause: function (suspend) {
    var s = TLMReceiver.active;
    if (!s) return;
    s.paused = !!suspend;
    if (s.paused) {
      if (s.nodes) s.volume.gain.value = 0;
      s.video.pause();
    } else {
      s.progress = performance.now();
      if (!s.error) TLMReceiver.play(s);
    }
  },

  TLM_TVStop__deps: ['$TLMReceiver'],
  TLM_TVStop: function () { TLMReceiver.stop(); }
});
