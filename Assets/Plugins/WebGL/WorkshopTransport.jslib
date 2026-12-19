// Narrow fallback for clear HLS transport streams in browsers without
// native HLS. Repackages H.264 and AAC samples without a codec or a worker.
// One multiplexed programme, one access unit per video PES, ADTS audio.
mergeInto(LibraryManager.library, {
  $TLMTransport: function (raw, track) {
    var bytes = new Uint8Array(raw), clock = 90000, wrap = 8589934592;
    function check(ok) { if (!ok) throw new Error('Unsupported transport segment'); }
    check(bytes.length && bytes.length % 188 === 0 && bytes.length < 8388608);
    function time(i) {
      return (bytes[i] >> 1 & 7)*1073741824 + bytes[i+1]*4194304 +
        (bytes[i+2] & 254)*16384 + bytes[i+3]*128 + (bytes[i+4] >> 1);
    }
    function relative(value) {
      var ticks = value - track.origin;
      return ticks < -wrap/2 ? ticks + wrap : ticks;
    }

    // Strip the transport and PES headers. Timestamps are 33-bit numbers,
    // so they cannot be accumulated with JavaScript's signed bit shifts.
    function stream(id) {
      return {id:id, pid:-1, data:new Uint8Array(bytes.length), size:0, units:[], samples:[]};
    }
    var v = stream(1), a = stream(2);
    for (var i = 0; i < bytes.length; i += 188) {
      check(bytes[i] === 71 && !(bytes[i+3] & 192));
      if (!(bytes[i+3] & 16)) continue;
      var pid = (bytes[i+1]&31)*256 + bytes[i+2], end = i+188;
      var p = i+4 + ((bytes[i+3] & 32) ? bytes[i+4]+1 : 0);
      if (p >= end) continue;
      var s = pid === v.pid ? v : pid === a.pid ? a : null;
      if (bytes[i+1] & 64) {
        if (p+14 > end || bytes[p] || bytes[p+1] || bytes[p+2] !== 1) continue;
        var id = bytes[p+3];
        s = (id & 240) === 224 ? v : (id & 224) === 192 ? a : null;
        if (!s || (s.pid >= 0 && s.pid !== pid)) continue;
        s.pid = pid;
        check((bytes[p+7]&128) && p+9+bytes[p+8] <= end);
        var pts = time(p+9);
        var dts = (bytes[p+7]&64) ? time(p+14) : pts;
        s.units.push({at:s.size,dts:dts,offset:pts-dts});
        var length = (bytes[p+4]<<8) + bytes[p+5];
        s.remaining = length ? length-3-bytes[p+8] : bytes.length;
        p += 9+bytes[p+8];
      }
      if (!s) continue;
      var n = Math.min(end-p,s.remaining);
      check(n >= 0);
      s.data.set(bytes.subarray(p,p+n),s.size);
      s.size += n;
      s.remaining -= n;
    }
    check(v.units.length > 1 && a.units.length && track.width && track.height);
    if (track.origin == null) track.origin = Math.min(v.units[0].dts,a.units[0].dts);
    v.start = relative(v.units[0].dts);
    a.start = relative(a.units[0].dts);
    check(v.start >= 0 && a.start >= 0 && Math.abs(v.start-a.start) < clock);

    // Convert Annex B start codes into length-prefixed AVC samples.
    var picture = new Uint8Array(v.size+v.units.length*10);
    var sizes = new DataView(picture.buffer), used = 0, sps, pps;
    for (var j = 0; j < v.units.length; ++j) {
      var unit = v.units[j], next = v.units[j+1];
      var limit = next ? next.at : v.size;
      var nal = -1, from = used, key = false;
      for (var k = unit.at; k <= limit; ++k) {
        if (k < limit && (k+2 >= limit || v.data[k] || v.data[k+1] || v.data[k+2] !== 1)) continue;
        if (nal >= 0) {
          var to = k;
          while (to > nal && !v.data[to-1]) --to;
          var kind = v.data[nal] & 31;
          var part = v.data.subarray(nal,to);
          if (kind === 7) sps = part;
          if (kind === 8) pps = part;
          if (kind === 1 || kind === 5 || kind === 6) {
            key = key || kind === 5;
            sizes.setUint32(used,part.length);
            picture.set(part,used+4);
            used += 4+part.length;
          }
        }
        nal = k+3;
        k += 2;
      }
      var duration = next ? relative(next.dts)-relative(unit.dts) : v.samples[j-1].duration;
      check(duration > 0 && duration < clock && used > from);
      v.samples.push({duration:duration,length:used-from,key:key,offset:unit.offset});
    }
    check(v.samples[0].key);
    v.data = picture.subarray(0,used);

    // Remove ADTS headers in place. AAC-LC carries 1024 samples per frame.
    var adts = a.data, rateIndex = (adts[2] >> 2) & 15;
    var hz = [96000,88200,64000,48000,44100,32000,24000,22050,16000,12000,11025,8000][rateIndex];
    var channels = ((adts[2] & 1)<<2) + (adts[3]>>6);
    check(hz && channels && (adts[2]>>6) === 1);
    var cursor = 0, elapsed = 0;
    for (var pos = 0; pos+7 <= a.size;) {
      check(adts[pos] === 255 && (adts[pos+1]&246) === 240);
      var skip = (adts[pos+1]&1) ? 7 : 9;
      var len = ((adts[pos+3]&3)<<11) + (adts[pos+4]<<3) + (adts[pos+5]>>5);
      check(len > skip && pos+len <= a.size);
      adts.copyWithin(cursor,pos+skip,pos+len);
      var until = Math.round((a.samples.length+1)*clock*1024/hz);
      a.samples.push({duration:until-elapsed,length:len-skip,key:true,offset:0});
      elapsed = until;
      cursor += len-skip;
      pos += len;
    }
    check(cursor > 0);
    a.data = adts.subarray(0,cursor);

    // ISO base media file boxes, big endian. Only the first segment needs
    // an initialization record. Keep the two original timelines together.
    function zero(size) { return new Uint8Array(size); }
    function text(t) { return Uint8Array.from(t,function (c) { return c.charCodeAt(0); }); }
    function join() {
      var len = 0, i;
      for (i=0;i<arguments.length;++i) len += arguments[i].length;
      var out = zero(len), off = 0;
      for (i=0;i<arguments.length;++i) { out.set(arguments[i],off); off += arguments[i].length; }
      return out;
    }
    function words() {
      var out = zero(arguments.length*4), view = new DataView(out.buffer);
      for (var i=0;i<arguments.length;++i) view.setUint32(i*4,arguments[i]);
      return out;
    }
    function u16(n) { return [n>>8,n&255]; }
    function box(name) {
      var args = Array.prototype.slice.call(arguments,1);
      var n = args.reduce(function (sum,b) { return sum+b.length; },8);
      return join.apply(null,[words(n),text(name)].concat(args));
    }
    function init() {
      check(sps && sps.length >= 4 && pps);
      var matrix = words(65536,0,0,0,65536,0,0,0,1073741824);
      var codec = box('avcC',[1,sps[1],sps[2],sps[3],255,225],u16(sps.length),sps,[1],u16(pps.length),pps);
      var avc = box('avc1',words(0,1),zero(16),u16(track.width),u16(track.height),
        words(4718592,4718592,0),u16(1),zero(32),u16(24),u16(65535),codec);
      var audio = box('mp4a',words(0,1,0,0),u16(channels),u16(16),words(0,hz*65536),
        box('esds',words(0),[3,25,0,2,0,4,17,64,21],zero(11),[5,2,16+(rateIndex>>1),
          ((rateIndex&1)<<7)+(channels<<3),6,1,2]));
      function trak(id, width, height, entry) {
        var video = id === 1;
        var tkhd = box('tkhd',words(7,0,0,id,0,0,0,0,0,video ? 0 : 16777216),matrix,words(width*65536,height*65536));
        var mdhd = box('mdhd',words(0,0,0,clock,0,0x55c40000));
        var hdlr = box('hdlr',words(0,0),text(video?'vide':'soun'),zero(13));
        var header = video ? box('vmhd',words(1,0,0)) : box('smhd',words(0,0));
        var dinf = box('dinf',box('dref',words(0,1),box('url ',words(1))));
        var stbl = box('stbl',box('stsd',words(0,1),entry),box('stts',words(0,0)),box('stsc',words(0,0)),
          box('stsz',words(0,0,0)),box('stco',words(0,0)));
        return box('trak',tkhd,box('mdia',mdhd,hdlr,box('minf',header,dinf,stbl)));
      }
      var mvhd = box('mvhd',words(0,0,0,clock,0,65536,16777216,0,0),matrix,zero(24),words(3));
      var mvex = box('mvex',box('trex',words(0,1,1,0,0,0)),box('trex',words(0,2,1,0,0,0)));
      return join(box('ftyp',text('iso6'),words(1),text('iso6avc1mp41')),
        box('moov',mvhd,trak(1,track.width,track.height,avc),trak(2,0,0,audio),mvex));
    }

    function traf(s, offset) {
      var rows = zero(s.samples.length*16), view = new DataView(rows.buffer);
      s.samples.forEach(function (b,i) {
        view.setUint32(i*16,b.duration);
        view.setUint32(i*16+4,b.length);
        view.setUint32(i*16+8,b.key?0x02000000:0x01010000);
        view.setInt32(i*16+12,b.offset);
      });
      return box('traf',box('tfhd',words(0x020000,s.id)),
        box('tfdt',words(0x01000000,Math.floor(s.start/4294967296),s.start)),
        box('trun',words(0x01000f01,s.samples.length,offset),rows));
    }
    track.sequence = (track.sequence || 0)+1;
    var mfhd = box('mfhd',words(0,track.sequence));
    var offset = 8+mfhd.length+traf(v,0).length+traf(a,0).length+8;
    var moof = box('moof',mfhd,traf(v,offset),traf(a,offset+v.data.length));
    return [track.sequence === 1 ? init() : null,join(moof,
      words(v.data.length+a.data.length+8),text('mdat'),v.data,a.data)];
  }
});
