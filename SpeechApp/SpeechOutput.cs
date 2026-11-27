using System.Speech.Synthesis;

namespace SpeechApp;

public sealed record VoiceOption(string Name, string Language)
{
    public override string ToString() => $"{Name} ({Language})";
}

public sealed class SpeechOutput : IDisposable
{
    private readonly SpeechSynthesizer synthesizer = new();
    private Prompt? active;
    public bool IsBusy { get; private set; }
    public bool IsPaused { get; private set; }
    public event Action<string>? Changed;
    public IReadOnlyList<VoiceOption> Voices => synthesizer.GetInstalledVoices()
        .Where(v => v.Enabled).Select(v => new VoiceOption(v.VoiceInfo.Name, v.VoiceInfo.Culture.Name)).ToArray();

    public SpeechOutput()
    {
        synthesizer.SpeakCompleted += (_, e) =>
        {
            if (!ReferenceEquals(active, e.Prompt)) return;
            active = null;
            IsBusy = IsPaused = false;
            Changed?.Invoke(e.Error != null ? "Seslendirme hatası: " + e.Error.Message : e.Cancelled ? "Seslendirme durduruldu." : "Seslendirme tamamlandı.");
        };
    }

    public void Speak(string text, string voice, int rate)
    {
        if (IsBusy) throw new InvalidOperationException("Önce mevcut seslendirmeyi durdurun.");
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Seslendirilecek bir metin yazın.");
        if (text.Length > 20000) throw new ArgumentException("Metin en fazla 20000 karakter olabilir.");
        if (rate is < -10 or > 10) throw new ArgumentOutOfRangeException(nameof(rate));
        synthesizer.SelectVoice(voice);
        synthesizer.Rate = rate;
        synthesizer.SetOutputToDefaultAudioDevice();
        active = new Prompt(text);
        IsBusy = true;
        IsPaused = false;
        try { synthesizer.SpeakAsync(active); }
        catch { active = null; IsBusy = false; throw; }
        Changed?.Invoke("Metin seslendiriliyor.");
    }

    public void TogglePause()
    {
        if (!IsBusy) return;
        if (IsPaused) synthesizer.Resume(); else synthesizer.Pause();
        IsPaused = !IsPaused;
        Changed?.Invoke(IsPaused ? "Seslendirme duraklatıldı." : "Metin seslendiriliyor.");
    }

    public void Stop()
    {
        if (!IsBusy) return;
        active = null;
        synthesizer.SpeakAsyncCancelAll();
        if (IsPaused) synthesizer.Resume();
        IsBusy = IsPaused = false;
        Changed?.Invoke("Seslendirme durduruldu.");
    }

    public void Dispose()
    {
        active = null;
        synthesizer.Dispose();
    }
}
