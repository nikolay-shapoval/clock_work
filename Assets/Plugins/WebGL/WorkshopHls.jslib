// An optional Media Source path for clear live HLS (CMAF or AVC/AAC TS).
// Fetch a single SD rendition at the live edge. Native video handles other
// formats. No proxy, licence requests, persistence or background timer.
mergeInto(LibraryManager.library, {
  $TLMHls__deps: ['$TLMTransport'],
  $TLMHls: function (video, address, failed) {
    var media = new MediaSource();
    var objectURL = URL.createObjectURL(media);
    var requests = new AbortController();
    var tracks, busy = false, closed = false, due = 0;

    function link(base, path) {
      var u = new URL(path, base);
      if (u.protocol !== 'https:' && u.origin !== new URL(address).origin)
        throw new Error('Unsecured media URL');
      return u.href;
    }

    // Keep requests in one queue. In particular, do not open six concurrent
    // connections to different edges for a single rendition's audio + video.
    var pending = Promise.resolve();
    function read(url, binary) {
      pending = pending.then(function () { return request(url,binary); });
      return pending;
    }

    async function request(url, binary) {
      var opts = {signal: requests.signal, credentials: 'omit', cache: 'no-store'};
      var response = await fetch(url, opts);
      // A CDN can advertise a fresh segment just before it reaches the edge.
      // One retry per missing fragment. Never retry a playlist, blocked
      // response or unavailable host.
      if (binary && response.status === 404) {
        if (response.body) response.body.cancel();
        response = await fetch(url, opts);
      }
      if (!response.ok) throw new Error('HTTP ' + response.status);
      if (binary) return response.arrayBuffer();
      var text = await response.text();
      if (text.indexOf('#EXTM3U') !== 0 || /#EXT-X-(?:KEY|SESSION-KEY|BYTERANGE):/.test(text))
        throw new Error('Unsupported or encrypted playlist');
      return {text: text, base: response.url};
    }

    function field(line, key) {
      var match = line.match(new RegExp('(?:^|[:,])' + key + '=(?:"([^"]+)"|([^,\\r\\n]+))'));
      return match && (match[1] || match[2]);
    }

    function track(url, kind, codecs) {
      var type = kind + '/mp4; codecs="' + codecs + '"';
      if (!MediaSource.isTypeSupported(type)) throw new Error('Unsupported codec');
      return {address: url, buffer: media.addSourceBuffer(type), next: null};
    }

    async function select() {
      var master = await read(address, false);
      var variants = master.text.match(/#EXT-X-STREAM-INF:[^\r\n]*\r?\n[^\r\n]+/g) || [];
      var choice, rate = Infinity;
      for (var i = 0; i < variants.length; ++i) {
        var line = variants[i].split('\n')[0].trim();
        var bitrate = Number(field(line, 'BANDWIDTH'));
        if (bitrate < rate && /avc1\./i.test(field(line, 'CODECS') || '')) {
          rate = bitrate;
          choice = variants[i];
        }
      }
      if (!choice) {
        if (variants.length) throw new Error('No H.264 rendition');
        return [track(master.base, 'video', 'avc1.42E01E,mp4a.40.2')];
      }
      var info = choice.split('\n')[0].trim();
      var url = link(master.base, choice.split('\n')[1].trim());
      var codecs = field(info, 'CODECS');
      // Some legacy packagers express profile and level in decimal.
      codecs = codecs.replace(/avc1\.(\d{1,3})\.(\d{1,3})/i,function (_,profile,level) {
        return 'avc1.' + ('0'+Number(profile).toString(16)).slice(-2) + '00' +
          ('0'+Number(level).toString(16)).slice(-2);
      });
      var group = field(info, 'AUDIO');
      var streams = master.text.match(/#EXT-X-MEDIA:[^\r\n]+/g) || [];
      for (var j = 0; group && j < streams.length; ++j) {
        var audio = streams[j];
        if (field(audio, 'TYPE') !== 'AUDIO' || field(audio, 'GROUP-ID') !== group || !field(audio, 'URI')) continue;
        var picture = codecs.match(/avc1\.[a-z0-9]+/i);
        var sound = codecs.match(/mp4a\.[\d.]+/i);
        if (!picture || !sound) throw new Error('Unsupported audio group');
        return [track(url, 'video', picture[0]),track(link(master.base,field(audio,'URI')), 'audio', sound[0])];
      }
      var mux = track(url, 'video', codecs);
      var dimensions = (field(info, 'RESOLUTION') || '').split('x');
      mux.width = Number(dimensions[0]);
      mux.height = Number(dimensions[1]);
      return [mux];
    }

    async function playlist(t) {
      var list = await read(t.address, false);
      var init = list.text.match(/#EXT-X-MAP:URI="([^"]+)"/);
      if (!init && !(t.width && t.height)) throw new Error('Unsupported HLS format');
      var counter = list.text.match(/#EXT-X-MEDIA-SEQUENCE:(\d+)/);
      var segments = list.text.match(/^ *[^#\r\n ][^\r\n]*/gm) || [];
      var first = counter ? Number(counter[1]) : 0;
      var last = first + segments.length - 1;
      if (last < first) throw new Error('Empty live window');
      return {first: first, last: last, base: list.base, init: init ? link(list.base,init[1]) : null, segments: segments};
    }

    function write(buffer, bytes, removeTo) {
      return new Promise(function (resolve, reject) {
        buffer.onupdateend = resolve;
        buffer.onerror = buffer.onabort = reject;
        if (bytes) buffer.appendBuffer(bytes);
        else buffer.remove(0,removeTo);
      });
    }

    async function append(t, list, index) {
      if (index < list.first || index > list.last) throw new Error('Live window moved');
      var url = link(list.base,list.segments[index-list.first].trim());
      var fresh = list.init && t.init !== list.init;
      var parts = await Promise.all([fresh ? read(list.init,true) : null,read(url,true)]);
      if (closed) return;
      if (!list.init) parts = TLMTransport(parts[1],t);
      var b = t.buffer;
      if (parts[0]) {
        await write(b,parts[0]);
        t.init = list.init;
      }
      if (b.buffered.length && video.currentTime - b.buffered.start(0) > 18)
        await write(b,null,video.currentTime-8);
      await write(b,parts[1]);
      t.next = index + 1;
    }

    async function advance() {
      if (!tracks) tracks = await select();
      var lists = await Promise.all(tracks.map(playlist));
      var end = lists.reduce(function (a,b) { return Math.min(a,b.last); },Infinity);
      var first = lists.reduce(function (a,b) { return Math.max(a,b.first); },0);
      var next = tracks[0].next;
      if (next !== null && next > end) { due = performance.now() + 1750; return; }
      var start = next === null || next < first || next < end-3;
      var index = start ? Math.max(first,end-1) : next;
      await Promise.all(tracks.map(function (t,i) { return append(t, lists[i], index); }));
      if (closed) return;
      if (start) {
        // Retain original audio/video timestamps, even when a broadcast has
        // been on air for hours and the first buffered timestamp isn't zero.
        var pos = 0;
        tracks.forEach(function (t) {
          var ranges = t.buffer.buffered;
          if (!ranges.length) throw new Error('Decoder returned no samples');
          pos = Math.max(pos,ranges.start(ranges.length-1));
        });
        video.currentTime = pos + .05;
      }
      due = performance.now() + 350;
    }

    video.src = objectURL;
    return {
      step: function (now) {
        if (closed || busy || now < due || media.readyState !== 'open') return;
        var b = video.buffered;
        if (b.length && b.end(b.length-1) - video.currentTime > 6.5) return;
        busy = true;
        advance().then(function () { busy = false; }, function (error) {
          if (!closed) failed(error && error.message || 'Media buffer failed');
        });
      },
      close: function () {
        closed = true;
        requests.abort();
        URL.revokeObjectURL(objectURL);
      }
    };
  }
});
