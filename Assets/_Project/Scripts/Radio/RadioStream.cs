#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine.Networking;

namespace LastMinute
{
    // Unity can decode finite MP3 clips but cannot open an endless Shoutcast
    // response as a clip. Keep a bounded window of complete MPEG-1 Layer III
    // frames from a single GET. No playlist, HTML, ICY tags or free-format MP3.
    internal sealed class RadioStream : DownloadHandlerScript
    {
        public const int Frequency = 44100, FrameSamples = 1152, Stride = 30, Lead = 7;
        public const int Samples = FrameSamples*Stride;
        const int Frames = Stride+Lead+5;
        static readonly int[] Rates = {0,32,40,48,56,64,80,96,112,128,160,192,224,256,320,0};
        readonly byte[] bytes = new byte[192*1024];
        readonly int[] offsets = new int[Frames+1];
        int count;

        public RadioStream() : base(new byte[64*1024]) { }

        // Unity calls this on the main thread. In a long pause, discard the
        // oldest bytes and sync to a fresh frame instead of growing a queue.
        protected override bool ReceiveData(byte[] data, int length)
        {
            if (length <= 0) return true;
            if (count + length > bytes.Length)
            {
                int keep = bytes.Length-length;
                Buffer.BlockCopy(bytes,count-keep,bytes,0,keep);
                count = keep;
            }
            Buffer.BlockCopy(data,0,bytes,count,length);
            count += length;
            return true;
        }

        int FrameSize(int at)
        {
            // 44.1 kHz stereo without a separate CRC, as transmitted by all
            // three stations. Reject an incompatible stream before decoding.
            if (bytes[at] != 255 || bytes[at+1] != 251 || (bytes[at+2]&12) != 0 ||
                (bytes[at+3]&192) == 192) return 0;
            int rate = Rates[bytes[at+2]>>4];
            return rate < 128 ? 0 : 144000*rate/Frequency + ((bytes[at+2]>>1)&1);
        }

        void Consume(int length)
        {
            count -= length;
            Buffer.BlockCopy(bytes,length,bytes,0,count);
        }

        public bool WriteBlock(string path)
        {
            if (count < Frames*417) return false;
            int start = 0;
            while (start+4 <= count)
            {
                int size = FrameSize(start);
                if (size == 0) { start++; continue; }
                // Shoutcast may send many seconds of history at connection.
                // Discard the excess before the first sound reaches the bench.
                if (count-start > size*FrameBudget) { start += size; continue; }
                offsets[0] = start;
                int frame = 0;
                for (; frame<Frames; ++frame)
                {
                    int at = offsets[frame];
                    if (at+4 > count) break;
                    int length = FrameSize(at);
                    if (length == 0) { start = at+1; break; }
                    offsets[frame+1] = at+length;
                }
                if (frame < Frames && start != offsets[0]) continue;
                if (frame < Frames || offsets[frame] > count) break;

                // Reset the first three frames' side information, keeping their
                // original main data. Preserve 240 bytes of history on frame 3
                // so even 128 kbps frames can reference a full 511-byte reservoir.
                // None of this decoder warm-up reaches the speaker.
                for (int i=0; i<3; i++) Array.Clear(bytes,offsets[i]+4,32);
                bytes[offsets[2]+4] = 120;
                using (var file = new FileStream(path,FileMode.Create,FileAccess.Write,FileShare.None))
                    file.Write(bytes,start,offsets[Frames]-start);
                Consume(offsets[Stride]);
                return true;
            }
            if (start > 0) Consume(start);
            return false;
        }

        const int FrameBudget = 6*Stride;
    }
}
#endif
