using System;
using Godot;

// Sound effects generated in code instead of loaded from files, so they have no outside source.
// Each sound is made once, the first time it is needed.
public static class SfxSynth
{
	private const int MixRate = 22050;

	private static AudioStreamWav fall_whistle;
	private static AudioStreamWav thud;

	// A falling "wheee-oo": a tone sliding from high to low with a little wobble.
	public static AudioStreamWav FallWhistle() => fall_whistle ??= make_fall_whistle();

	// A short low bump for landing on the ground.
	public static AudioStreamWav Thud() => thud ??= make_thud();

	private static AudioStreamWav switch_click;
	private static AudioStreamWav wrong_buzz;
	private static AudioStreamWav gate_rumble;

	// A stone switch sinking into the floor.
	public static AudioStreamWav SwitchClick() => switch_click ??= make_switch_click();

	// Two low buzzes, for a wrong answer.
	public static AudioStreamWav WrongBuzz() => wrong_buzz ??= make_wrong_buzz();

	// A heavy gate grinding open.
	public static AudioStreamWav GateRumble() => gate_rumble ??= make_gate_rumble();

	private static readonly AudioStreamWav[] talk_blips = new AudioStreamWav[3];

	// One short blip of a voice, played while a text box types (see MessageBox).
	public static AudioStreamWav TalkBlip(TalkVoice voice) =>
		talk_blips[(int)voice] ??= make_talk_blip(voice);

	private static AudioStreamWav level_up;

	// A quick climbing fanfare that ends on a held high note, for a level-up.
	public static AudioStreamWav LevelUp() => level_up ??= make_notes(
		new[] { 523.3, 659.3, 784.0, 1046.5, 784.0, 1046.5 }, new[] { 0.07, 0.07, 0.07, 0.12, 0.07, 0.6 }, 0.2, true);

	// Plays the notes one after another. Each note starts with a soft edge and fades,
	// so they ring like a little bell. pulse = a rounder retro "chip" tone instead.
	private static AudioStreamWav make_notes(double[] frequencies, double[] lengths, double volume, bool pulse = false)
	{
		var total = 0.0;
		foreach (var length in lengths)
			total += length;

		var samples = new float[(int)(MixRate * (total + 0.05))];
		var start = 0;
		for (var n = 0; n < frequencies.Length; n++)
		{
			var count = (int)(MixRate * lengths[n]);
			var is_last = n == frequencies.Length - 1;
			var phase = 0.0;
			for (var i = 0; i < count && start + i < samples.Length; i++)
			{
				var t = (double)i / MixRate;
				// The last note gets a slight wobble and a long fade.
				var frequency = frequencies[n] * (is_last ? 1.0 + 0.006 * Math.Sin(2.0 * Math.PI * 6.0 * t) : 1.0);
				phase += 2.0 * Math.PI * frequency / MixRate;

				var tone = pulse
					? (Math.Sin(phase) >= 0.4 ? 0.6 : -0.6) * 0.5 + Math.Sin(phase) * 0.5
					: Math.Sin(phase) * 0.8 + Math.Sin(2.0 * phase) * 0.2;
				var fade = is_last ? Math.Max(0.0, 1.0 - t / lengths[n]) : Math.Exp(-t * 6.0);
				var edge = Math.Min(1.0, t / 0.004) * Math.Min(1.0, (lengths[n] - t) / 0.006);
				samples[start + i] = (float)(tone * fade * edge * volume);
			}
			start += count;
		}

		return to_wav(samples);
	}

	// Plain: a soft high tick, for signs, chests and doors.
	// OldMan: a low, buzzy square blip that sags a little in pitch.
	// Slime: a squishy "bloop" that drops from high to low.
	private static AudioStreamWav make_talk_blip(TalkVoice voice)
	{
		var (length, from_hz, to_hz, decay, volume) = voice switch
		{
			TalkVoice.OldMan => (0.07, 200.0, 165.0, 30.0, 0.16),
			TalkVoice.Slime => (0.055, 950.0, 480.0, 45.0, 0.2),
			_ => (0.035, 760.0, 720.0, 90.0, 0.13)
		};

		var samples = new float[(int)(MixRate * length)];
		var phase = 0.0;
		for (var i = 0; i < samples.Length; i++)
		{
			var t = (double)i / MixRate;
			var frequency = from_hz * Math.Pow(to_hz / from_hz, t / length);
			phase += 2.0 * Math.PI * frequency / MixRate;

			var tone = voice switch
			{
				// Half square, half sine: buzzy but not harsh.
				TalkVoice.OldMan => (Math.Sin(phase) >= 0.3 ? 0.5 : -0.5) + Math.Sin(phase) * 0.5,
				TalkVoice.Slime => Math.Sin(phase),
				_ => Math.Sin(phase) * 0.7 + (Math.Sin(phase) >= 0.0 ? 0.3 : -0.3)
			};
			var edge = Math.Min(1.0, t / 0.003) * Math.Min(1.0, (length - t) / 0.008);
			samples[i] = (float)(tone * Math.Exp(-t * decay) * edge * volume);
		}

		return to_wav(samples);
	}

	private static AudioStreamWav make_switch_click()
	{
		const double length = 0.09;
		var samples = new float[(int)(MixRate * length)];
		var phase = 0.0;

		for (var i = 0; i < samples.Length; i++)
		{
			var t = (double)i / MixRate;
			var frequency = 330.0 * Math.Pow(200.0 / 330.0, t / length);
			phase += 2.0 * Math.PI * frequency / MixRate;
			var square = Math.Sin(phase) >= 0.0 ? 1.0 : -1.0;
			samples[i] = (float)(square * Math.Exp(-t * 45.0) * 0.25);
		}

		return to_wav(samples);
	}

	private static AudioStreamWav make_wrong_buzz()
	{
		const double beep = 0.13;
		const double gap = 0.05;
		var samples = new float[(int)(MixRate * (beep * 2 + gap))];
		var phase = 0.0;

		for (var i = 0; i < samples.Length; i++)
		{
			var t = (double)i / MixRate;
			var in_second = t >= beep + gap;
			if (t >= beep && !in_second)
				continue; // the gap stays silent

			var local_t = in_second ? t - beep - gap : t;
			var frequency = in_second ? 110.0 : 140.0;
			phase += 2.0 * Math.PI * frequency / MixRate;
			var square = Math.Sin(phase) >= 0.0 ? 1.0 : -1.0;
			var volume = Math.Min(1.0, local_t / 0.005) * Math.Min(1.0, (beep - local_t) / 0.02);
			samples[i] = (float)(square * volume * 0.22);
		}

		return to_wav(samples);
	}

	private static AudioStreamWav make_gate_rumble()
	{
		const double length = 0.9;
		var samples = new float[(int)(MixRate * length)];
		var noise = new Random(11);
		var low = 0.0;
		var phase = 0.0;

		for (var i = 0; i < samples.Length; i++)
		{
			var t = (double)i / MixRate;

			// Noise with the high sounds filtered out, plus a deep hum, swelling and fading.
			low += ((noise.NextDouble() * 2.0 - 1.0) - low) * 0.04;
			phase += 2.0 * Math.PI * 48.0 / MixRate;
			var volume = Math.Min(1.0, t / 0.1) * Math.Min(1.0, (length - t) / 0.4);
			samples[i] = (float)((low * 2.5 + Math.Sin(phase) * 0.3) * volume * 0.6);
		}

		return to_wav(samples);
	}

	private static AudioStreamWav make_fall_whistle()
	{
		const double length = 0.9;
		var samples = new float[(int)(MixRate * length)];
		var phase = 0.0;

		for (var i = 0; i < samples.Length; i++)
		{
			var t = (double)i / MixRate;
			var progress = t / length;

			// Slides from 1500 Hz down to 250 Hz, evenly in pitch, with a 7 Hz wobble.
			var frequency = 1500.0 * Math.Pow(250.0 / 1500.0, progress);
			frequency *= 1.0 + 0.02 * Math.Sin(2.0 * Math.PI * 7.0 * t);
			phase += 2.0 * Math.PI * frequency / MixRate;

			// Quick fade in, slower fade out, so it does not click.
			var volume = Math.Min(1.0, t / 0.03) * Math.Min(1.0, (length - t) / 0.2);
			var tone = 0.8 * Math.Sin(phase) + 0.2 * Math.Sin(2.0 * phase);
			samples[i] = (float)(tone * volume * 0.35);
		}

		return to_wav(samples);
	}

	private static AudioStreamWav make_thud()
	{
		const double length = 0.3;
		var samples = new float[(int)(MixRate * length)];
		var phase = 0.0;
		var noise = new Random(7);

		for (var i = 0; i < samples.Length; i++)
		{
			var t = (double)i / MixRate;

			// A low tone dropping from 110 Hz to 45 Hz, plus a short burst of noise for the impact.
			var frequency = 110.0 * Math.Pow(45.0 / 110.0, t / length);
			phase += 2.0 * Math.PI * frequency / MixRate;

			var body = Math.Sin(phase) * Math.Exp(-t * 14.0);
			var crack = (noise.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 60.0);
			samples[i] = (float)((0.85 * body + 0.35 * crack) * 0.8);
		}

		return to_wav(samples);
	}

	private static AudioStreamWav to_wav(float[] samples)
	{
		var data = new byte[samples.Length * 2];
		for (var i = 0; i < samples.Length; i++)
		{
			var value = (short)Math.Clamp((int)(samples[i] * 32767f), short.MinValue, short.MaxValue);
			data[i * 2] = (byte)(value & 0xFF);
			data[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
		}

		return new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = MixRate,
			Stereo = false,
			Data = data
		};
	}
}
