#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace LastMinute
{
    internal sealed class RadioPlayback : IDisposable
    {
        const int Samples = RadioStream.Samples;
        readonly AudioSource source;
        readonly RadioStream frames = new RadioStream();
        readonly UnityWebRequest stream;
        readonly string file = Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N")+".mp3");
        readonly float[] stereo = new float[Samples*2];
        readonly float[] ring = new float[4*Samples];
        UnityWebRequest decoder;
        AudioClip output;
        int read, written;
        volatile int queued;
        volatile int played;

        public string Error { get; private set; }

        public RadioPlayback(AudioSource speaker, string url)
        {
            source = speaker;
            stream = new UnityWebRequest(url,UnityWebRequest.kHttpVerbGET,frames,null);
            stream.SendWebRequest();
        }

        public double Poll(float level, float pan)
        {
            source.volume = level;
            if (stream.isDone)
            {
                Error = stream.error ?? "End of transmission";
                return -1;
            }
            try
            {
                if (decoder != null && decoder.isDone)
                {
                    if (decoder.result != UnityWebRequest.Result.Success)
                        throw new IOException(decoder.error);
                    var block = DownloadHandlerAudioClip.GetContent(decoder);
                    try
                    {
                        if (!block || block.channels != 2 || block.frequency != RadioStream.Frequency ||
                            block.samples < Samples + RadioStream.Lead*RadioStream.FrameSamples ||
                            !block.GetData(stereo,RadioStream.Lead*RadioStream.FrameSamples))
                            throw new IOException("Unsupported MP3 block");
                        // The producer only writes whole free slots. The audio
                        // callback cannot read a slot until queued is published.
                        for (int i=0; i<Samples; i++)
                            ring[written+i] = (stereo[2*i]+stereo[2*i+1])*.5f;
                        written = (written+Samples)%ring.Length;
                        lock (ring) queued += Samples;
                    }
                    finally
                    {
                        if (block) Object.Destroy(block);
                        ClearBlock();
                    }
                }
                if (!output && queued >= 2*Samples)
                {
                    output = AudioClip.Create("Transistor",RadioStream.Frequency*4,1,RadioStream.Frequency,true,Read);
                    source.clip = output;
                    source.loop = true;
                    source.Play();
                }
                // A short-lived local file is the input to Unity's own MPEG
                // decoder. Only one exists, and it is deleted after decoding.
                if (decoder == null && queued <= ring.Length-Samples && frames.WriteBlock(file))
                {
                    decoder = UnityWebRequestMultimedia.GetAudioClip(new Uri(file).AbsoluteUri,AudioType.MPEG);
                    decoder.SendWebRequest();
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                Error = ex.Message;
                return -1;
            }
            return played/(double)RadioStream.Frequency;
        }

        // Unity's PCM callback never touches the network, disk or scene.
        void Read(float[] data)
        {
            lock (ring)
            {
                int n = Math.Min(queued,data.Length);
                int first = Math.Min(n,ring.Length-read);
                Array.Copy(ring,read,data,0,first);
                if (first < n) Array.Copy(ring,0,data,first,n-first);
                if (n < data.Length) Array.Clear(data,n,data.Length-n);
                read = (read+n)%ring.Length;
                queued -= n;
                played += n;
            }
        }

        public void Pause(bool pause)
        {
            if (!output) return;
            if (pause) source.Pause();
            else source.UnPause();
        }

        void ClearBlock()
        {
            decoder?.Dispose();
            decoder = null;
            try { File.Delete(file); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void Dispose()
        {
            stream.Dispose();
            ClearBlock();
            if (source)
            {
                source.Stop();
                source.clip = null;
            }
            if (output) Object.Destroy(output);
        }
    }
}
#endif
