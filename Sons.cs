using System;
using System.IO;
using System.Media;
using System.Text;

internal sealed class Sons : IDisposable
{
    public const int Count = 10;
    public const int DefaultVolume = 100;
    private readonly SoundPlayer player = new SoundPlayer();
    private MemoryStream audio;

    public static string Name(int index)
    {
        return string.Format("Alarm{0:00}.wav", index + 1);
    }

    public void Load(int index, int volume)
    {
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media", Name(index));
        Load(path, volume);
    }

    public void Load(string path, int volume)
    {
        byte[] wave = File.ReadAllBytes(path);
        ScaleSamples(wave, volume);

        Stop();
        player.Stream = null;
        if (audio != null)
            audio.Dispose();
        audio = new MemoryStream(wave, false);
        player.Stream = audio;
        player.Load();
    }

    internal static void ScaleSamples(byte[] wave, int volume)
    {
        using (var reader = new BinaryReader(new MemoryStream(wave, false)))
        {
            if (wave.Length < 12 || ReadTag(reader) != "RIFF")
                throw new InvalidDataException("O som precisa estar no formato WAV.");
            reader.ReadUInt32();
            if (ReadTag(reader) != "WAVE")
                throw new InvalidDataException("O som precisa estar no formato WAV.");

            bool pcm16 = false;
            while (reader.BaseStream.Position + 8 <= wave.Length)
            {
                string tag = ReadTag(reader);
                uint size = reader.ReadUInt32();
                long start = reader.BaseStream.Position;
                long end = start + size;
                if (end > wave.Length)
                    break;
                if (tag == "fmt " && size >= 16)
                    pcm16 = reader.ReadUInt16() == 1 && BitConverter.ToUInt16(wave, (int)start + 14) == 16;
                if (tag == "data" && pcm16 && size % 2 == 0)
                {
                    for (int offset = (int)start; offset < end; offset += 2)
                    {
                        int sample = BitConverter.ToInt16(wave, offset) * volume / DefaultVolume;
                        wave[offset] = (byte)sample;
                        wave[offset + 1] = (byte)(sample >> 8);
                    }
                    return;
                }
                reader.BaseStream.Position = end + (size & 1);
            }
        }
        throw new InvalidDataException("O som precisa estar no formato WAV PCM de 16 bits.");
    }

    private static string ReadTag(BinaryReader reader)
    {
        return Encoding.ASCII.GetString(reader.ReadBytes(4));
    }

    public void Play(bool loop)
    {
        if (loop)
            player.PlayLooping();
        else
            player.Play();
    }

    public void Stop()
    {
        player.Stop();
    }

    public void Dispose()
    {
        player.Dispose();
        if (audio != null)
            audio.Dispose();
    }
}
