using System.Collections.Concurrent;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;
using SpeechApp;

int checks = 0;
void Check(bool value, string description)
{
    if (!value) throw new InvalidOperationException("FAIL: " + description);
    Console.WriteLine("PASS: " + description);
    checks++;
}
using var output = new SpeechOutput();
var installed = SpeechInput.Installed();
Console.WriteLine("Voices: " + string.Join(", ", output.Voices.Select(v => v.Language)));
Console.WriteLine("Recognizers: " + string.Join(", ", installed.Select(r => r.Language)));
Check(output.Voices.Count > 0, "Installed TTS voice available");
var voice = output.Voices.FirstOrDefault(v => v.Language == "en-US") ?? throw new InvalidOperationException("Test needs en-US voice.");
var recognizer = installed.FirstOrDefault(r => r.Language == "en-US") ?? throw new InvalidOperationException("Test needs en-US recognizer.");
bool rejected = false;
try { output.Speak(" ", voice.Name, 0); } catch (ArgumentException) { rejected = true; }
Check(rejected && !output.IsBusy, "Empty TTS text rejected");
rejected = false;
try { output.Speak(new string('a', 20001), voice.Name, 0); } catch (ArgumentException) { rejected = true; }
Check(rejected && !output.IsBusy, "Oversized TTS text rejected");
rejected = false;
try { output.Speak("test", voice.Name, 11); } catch (ArgumentOutOfRangeException) { rejected = true; }
Check(rejected, "Rate bounds checked");
output.Stop(); output.TogglePause();
Check(!output.IsBusy && !output.IsPaused, "Idle stop and pause are safe");
var folder = Path.Combine(Path.GetTempPath(), "YMH219-SpeechChecks-" + Guid.NewGuid());
Directory.CreateDirectory(folder);
try
{
    string wav = Path.Combine(folder, "sample.wav");
    using (var synth = new SpeechSynthesizer())
    {
        synth.SelectVoice(voice.Name);
        synth.Rate = -1;
        synth.SetOutputToWaveFile(wav, new SpeechAudioFormatInfo(16000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
        synth.Speak("Hello. This is a speech recognition test. The weather is very nice today.");
    }
    Check(new FileInfo(wav).Length > 1000, "Real SAPI synthesis creates PCM WAV");
    using var input = new SpeechInput();
    var results = new ConcurrentQueue<RecognitionEntry>();
    input.Recognized += results.Enqueue;
    var completed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
    input.Changed += message => { if (!input.IsListening) completed.TrySetResult(message); };
    input.Start(recognizer.Id, wav);
    string status = await completed.Task.WaitAsync(TimeSpan.FromSeconds(30));
    Check(!status.Contains("hatası"), "Recognition completes without engine error");
    Check(results.Count > 0, "Real speech engine recognizes synthesized audio");
    Console.WriteLine("Recognized: " + string.Join(" ", results.Select(r => r.Text)));
    Check(results.All(r => r.Time > DateTime.Now.AddMinutes(-1) && r.Confidence >= 0 && r.Confidence <= 1), "Timestamp and confidence available");
    Check(!input.IsListening && !input.IsStopping, "Recognition returns to idle");
    rejected = false;
    try { input.Start(recognizer.Id, Path.Combine(folder, "missing.wav")); }
    catch (Exception ex) when (ex is IOException or ArgumentException or InvalidOperationException) { rejected = true; }
    Check(rejected && !input.IsListening, "Missing audio file recovers to idle");
    input.Stop();
    Check(!input.IsListening, "Idle microphone stop is safe");
    if (args.Length == 1)
    {
        File.Copy(wav, Path.GetFullPath(args[0]), true);
        Console.WriteLine("Test WAV copied to: " + Path.GetFullPath(args[0]));
    }
}
finally { Directory.Delete(folder, true); }
Console.WriteLine($"All {checks} checks passed.");
