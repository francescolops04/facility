using System;
using System.IO;
using System.Runtime.InteropServices;
using FMOD;
using UnityEditor;
using UnityEngine;

namespace HorrorAudio.Editor
{
    public static class RoomImpulseCheck
    {
        const int Rate = 48000;
        [MenuItem("Horror Audio/Misura riverbero delle stanze")]
        public static void Run()
        {
            string folder = Path.GetFullPath("Automation/Acustica");
            Directory.CreateDirectory(folder);
            string impulse = Path.Combine(folder, "impulso.wav");
            using (var writer = new BinaryWriter(File.Create(impulse)))
            {
                int length = 4 * Rate;
                writer.Write("RIFF".ToCharArray()); writer.Write(36 + length * 2);
                writer.Write("WAVEfmt ".ToCharArray()); writer.Write(16);
                writer.Write((short)1); writer.Write((short)1); writer.Write(Rate); writer.Write(Rate * 2);
                writer.Write((short)2); writer.Write((short)16);
                writer.Write("data".ToCharArray()); writer.Write(length * 2);
                for (int i = 0; i < length; i++) writer.Write((short)(i == Rate / 8 ? 24000 : 0));
            }
            double corridor = Render(impulse, Path.Combine(folder, "corridoio.wav"), 2);
            double pumps = Render(impulse, Path.Combine(folder, "sala-pompe.wav"), 8);
            if (corridor <= 0 || pumps <= corridor) throw new Exception("Differenza di coda riverberante assente");
            File.WriteAllText(Path.Combine(folder, "misura.txt"),
                FormattableString.Invariant($"SUCCESS — Energia stereo da 80 a 500 ms dopo il picco diretto, normalizzata al picco al quadrato.\nCorridoio {corridor:F6}\nSala pompe {pumps:F6}\nDifferenza {10 * Math.Log10(pumps / corridor):F2} dB\n"));
        }

        static double Render(string input, string output, float z)
        {
            BeaconAcoustics.Check(Factory.System_Create(out var system));
            var path = Marshal.StringToHGlobalAnsi(output);
            try
            {
                BeaconAcoustics.Check(system.setOutput(OUTPUTTYPE.WAVWRITER_NRT));
                BeaconAcoustics.Check(system.setSoftwareFormat(Rate, SPEAKERMODE.STEREO, 0));
                BeaconAcoustics.Check(system.setDSPBufferSize(512, 4));
                BeaconAcoustics.Check(system.init(16, INITFLAGS.NORMAL, path));
                BeaconAcoustics.Check(system.getMasterChannelGroup(out var group));
                using (var effect = new BeaconAcoustics())
                {
                    effect.AttachRoom(system, group);
                    effect.UpdateRoom(z);
                    BeaconAcoustics.Check(system.createSound(input, MODE.DEFAULT, out var sound));
                    BeaconAcoustics.Check(system.playSound(sound, group, false, out _));
                    for (int i = 0; i < Rate * 5 / 512; i++) BeaconAcoustics.Check(system.update());
                    sound.release();
                }
            }
            finally { system.release(); Marshal.FreeHGlobal(path); }
            return TailEnergy(output);
        }

        static double TailEnergy(string path)
        {
            using var reader = new BinaryReader(File.OpenRead(path));
            reader.BaseStream.Position = 12;
            int format = 0, channels = 0, bits = 0;
            while (reader.BaseStream.Position + 8 <= reader.BaseStream.Length)
            {
                string id = new string(reader.ReadChars(4));
                int length = reader.ReadInt32();
                long next = reader.BaseStream.Position + length + (length & 1);
                if (id == "fmt ")
                {
                    format = reader.ReadInt16(); channels = reader.ReadInt16();
                    if (reader.ReadInt32() != Rate) throw new InvalidDataException("Frequenza WAV");
                    reader.ReadInt32(); reader.ReadInt16(); bits = reader.ReadInt16();
                    if (format == 65534 || format == -2) { reader.BaseStream.Position += 8; format = reader.ReadInt16(); }
                }
                if (id == "data")
                {
                    if (channels != 2 || !((format == 1 && bits == 16) || (format == 3 && bits == 32)))
                        throw new InvalidDataException($"WAV {format}, {channels} canali, {bits} bit");
                    var energy = new double[length / (channels * bits / 8)];
                    int peak = 0;
                    for (int i = 0; i < energy.Length; i++)
                    {
                        for (int c = 0; c < channels; c++)
                        {
                            double sample = bits == 16 ? reader.ReadInt16() / 32768d : reader.ReadSingle();
                            energy[i] += sample * sample;
                        }
                        if (energy[i] > energy[peak]) peak = i;
                    }
                    if (energy[peak] < .001 || peak + Rate / 2 >= energy.Length) throw new InvalidDataException("Impulso assente");
                    double tail = 0;
                    for (int i = peak + Rate * 80 / 1000; i < peak + Rate / 2; i++) tail += energy[i];
                    return tail / energy[peak];
                }
                reader.BaseStream.Position = next;
            }
            throw new InvalidDataException("WAV senza dati");
        }
    }
}
