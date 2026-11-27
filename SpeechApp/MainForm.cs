using System.Runtime.InteropServices;
using System.Text;

namespace SpeechApp;

public sealed class MainForm : Form
{
    private SpeechOutput? output;
    private readonly SpeechInput input = new();
    private readonly ComboBox voices = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340, AccessibleName = "Ses seçimi" };
    private readonly ComboBox recognizers = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 450, AccessibleName = "Tanıma dili" };
    private readonly NumericUpDown rate = new() { Minimum = -10, Maximum = 10, Value = 0, Width = 60, AccessibleName = "Okuma hızı" };
    private readonly TextBox textToSpeak = new() { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, MaxLength = 20000, AccessibleName = "Seslendirilecek metin" };
    private readonly TextBox transcript = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, AccessibleName = "Tanınan konuşma" };
    private readonly ListBox entries = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true, IntegralHeight = false, AccessibleName = "Tanıma geçmişi" };
    private readonly Label outputStatus = new() { Text = "Hazır.", Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly Label inputStatus = new() { Text = "Mikrofon kapalı.", Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly Label languageNote = new() { Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly ProgressBar level = new() { Width = 140, Height = 24, AccessibleName = "Ses seviyesi" };
    private readonly Button speak = MakeButton("Başlat");
    private readonly Button pause = MakeButton("Duraklat");
    private readonly Button stopSpeech = MakeButton("Durdur");
    private readonly Button clearText = MakeButton("Temizle");
    private readonly Button listen = MakeButton("Mikrofonu Başlat");
    private readonly Button stopListening = MakeButton("Durdur");
    private readonly Button clearTranscript = MakeButton("Temizle");
    private readonly Button saveTranscript = MakeButton("TXT Kaydet");
    private readonly Button loadWave = MakeButton("WAV Aç");
    private bool disposed;

    public MainForm()
    {
        Text = "YMH219 — Konuşma ve Metin";
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(980, 700);
        MinimumSize = new Size(920, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(241, 245, 249);
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(20, 10) };
        var tts = new TabPage("Metinden Sese");
        var stt = new TabPage("Konuşmadan Metne");
        tabs.TabPages.AddRange([tts, stt]);
        Controls.Add(tabs);

        var outputLayout = CreateLayout(50, 44, 56, -1, 55, 38);
        outputLayout.Controls.Add(Heading("Metni seslendir"), 0, 0);
        outputLayout.Controls.Add(new Label { Text = "Bir ses seçin ve metni o sesin dilinde yazın. Başlat'a basınca seslendirilir.", Dock = DockStyle.Fill }, 0, 1);
        var outputOptions = Toolbar(new Label { Text = "Ses", AutoSize = true }, voices, new Label { Text = "Hız", AutoSize = true }, rate);
        outputLayout.Controls.Add(outputOptions, 0, 2);
        textToSpeak.PlaceholderText = "Seslendirilecek metni buraya yazın…";
        outputLayout.Controls.Add(textToSpeak, 0, 3);
        outputLayout.Controls.Add(Toolbar(speak, pause, stopSpeech, clearText), 0, 4);
        outputLayout.Controls.Add(outputStatus, 0, 5);
        tts.Controls.Add(outputLayout);

        var inputLayout = CreateLayout(50, 60, 48, 60, -1, 120, 40);
        inputLayout.Controls.Add(Heading("Konuşmayı yazıya çevir"), 0, 0);
        inputLayout.Controls.Add(languageNote, 0, 1);
        inputLayout.Controls.Add(Toolbar(new Label { Text = "Dil", AutoSize = true }, recognizers), 0, 2);
        inputLayout.Controls.Add(Toolbar(listen, stopListening, clearTranscript, saveTranscript, loadWave, level), 0, 3);
        inputLayout.Controls.Add(transcript, 0, 4);
        inputLayout.Controls.Add(entries, 0, 5);
        inputLayout.Controls.Add(inputStatus, 0, 6);
        stt.Controls.Add(inputLayout);

        speak.Click += (_, _) => Execute(() =>
        {
            if (voices.SelectedItem is not VoiceOption voice || output == null) throw new InvalidOperationException("Kullanılabilir ses bulunamadı.");
            output.Speak(textToSpeak.Text, voice.Name, (int)rate.Value);
        }, outputStatus);
        pause.Click += (_, _) => Execute(() => output?.TogglePause(), outputStatus);
        stopSpeech.Click += (_, _) => Execute(() => output?.Stop(), outputStatus);
        clearText.Click += (_, _) => Execute(() => { output?.Stop(); textToSpeak.Clear(); outputStatus.Text = "Metin temizlendi."; }, outputStatus);
        listen.Click += (_, _) => Execute(() =>
        {
            if (recognizers.SelectedItem is not RecognizerOption selected) throw new InvalidOperationException("Windows'ta konuşma tanıma dili bulunamadı.");
            input.Start(selected.Id);
        }, inputStatus);
        stopListening.Click += (_, _) => Execute(input.Stop, inputStatus);
        clearTranscript.Click += (_, _) => { transcript.Clear(); entries.Items.Clear(); inputStatus.Text = "Metin temizlendi. Mikrofon kapalı."; RefreshButtons(); };
        saveTranscript.Click += (_, _) => SaveText();
        loadWave.Click += (_, _) => OpenWave();
        textToSpeak.TextChanged += (_, _) => RefreshButtons();
        input.Recognized += entry => Ui(() =>
        {
            if (entries.Items.Count >= 1000) entries.Items.RemoveAt(0);
            entries.Items.Add(entry);
            entries.TopIndex = entries.Items.Count - 1;
            transcript.AppendText(entry.Text + Environment.NewLine);
            if (transcript.TextLength > 100000) transcript.Text = transcript.Text[^80000..];
            RefreshButtons();
        });
        input.Changed += message => Ui(() => { inputStatus.Text = message; RefreshButtons(); });
        input.LevelChanged += value => Ui(() => level.Value = Math.Clamp(value, 0, 100));
        Shown += (_, _) => InitializeSpeech();
        RefreshButtons();
    }

    private void InitializeSpeech()
    {
        Execute(() =>
        {
            output = new SpeechOutput();
            output.Changed += message => Ui(() => { outputStatus.Text = message; RefreshButtons(); });
            voices.Items.AddRange(output.Voices.Cast<object>().ToArray());
            if (voices.Items.Count > 0) voices.SelectedIndex = 0;
            else outputStatus.Text = "Windows'ta kullanılabilir ses bulunamadı.";
        }, outputStatus);
        Execute(() =>
        {
            recognizers.Items.AddRange(SpeechInput.Installed().Cast<object>().ToArray());
            if (recognizers.Items.Count > 0) recognizers.SelectedIndex = 0;
            bool turkish = recognizers.Items.Cast<RecognizerOption>().Any(r => r.Language.StartsWith("tr"));
            languageNote.Text = recognizers.Items.Count == 0
                ? "Konuşma tanıma motoru bulunamadı. Windows'ta desteklenen bir konuşma dili kurulmalıdır."
                : "Yalnızca seçili dilde konuşun. Mikrofon, Başlat düğmesiyle açılır.\n" + (turkish ? "Türkçe tanıma motoru mevcut." : "Bu bilgisayarda Türkçe tanıma motoru yok. Listeden kurulu bir dil seçin.");
        }, inputStatus);
        RefreshButtons();
    }

    private void OpenWave()
    {
        using var dialog = new OpenFileDialog { Filter = "PCM WAV dosyası (*.wav)|*.wav", Title = "Konuşma içeren WAV dosyasını seçin" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        Execute(() =>
        {
            if (recognizers.SelectedItem is not RecognizerOption selected) throw new InvalidOperationException("Tanıma dili seçin.");
            input.Start(selected.Id, dialog.FileName);
        }, inputStatus);
    }

    private void SaveText()
    {
        using var dialog = new SaveFileDialog { Filter = "Metin dosyası (*.txt)|*.txt", DefaultExt = "txt", FileName = "konusma-metni.txt" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        Execute(() =>
        {
            File.WriteAllText(dialog.FileName, transcript.Text, Encoding.UTF8);
            inputStatus.Text = "Metin kaydedildi.";
        }, inputStatus);
    }

    private void Execute(Action action, Label status)
    {
        try { action(); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or IOException or UnauthorizedAccessException or COMException or System.Security.SecurityException or NotSupportedException)
        {
            status.Text = "İşlem yapılamadı: " + ex.Message;
            MessageBox.Show(this, "İşlem tamamlanamadı. Ses aygıtını, mikrofon erişimini ve seçili dilin kurulumunu kontrol edin.\n\n" + ex.Message,
                "Ses işlemi hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { RefreshButtons(); }
    }

    private void RefreshButtons()
    {
        bool speaking = output?.IsBusy == true;
        bool listening = input.IsListening;
        speak.Enabled = output != null && voices.SelectedItem != null && !speaking && !listening && !string.IsNullOrWhiteSpace(textToSpeak.Text);
        pause.Enabled = stopSpeech.Enabled = speaking;
        pause.Text = output?.IsPaused == true ? "Devam Et" : "Duraklat";
        voices.Enabled = rate.Enabled = !speaking;
        clearText.Enabled = textToSpeak.TextLength > 0;
        listen.Enabled = loadWave.Enabled = recognizers.SelectedItem != null && !speaking && !listening;
        stopListening.Enabled = listening && !input.IsStopping;
        recognizers.Enabled = !listening;
        clearTranscript.Enabled = saveTranscript.Enabled = !listening && transcript.TextLength > 0;
        inputStatus.ForeColor = listening ? Color.DarkGreen : Color.FromArgb(51, 65, 85);
    }

    private void Ui(Action action)
    {
        if (disposed || !IsHandleCreated) return;
        try { BeginInvoke((Action)(() => { if (!disposed) action(); })); }
        catch (InvalidOperationException) { }
    }

    private static Button MakeButton(string text) => new() { Text = text, AutoSize = true, MinimumSize = new Size(95, 34) };
    private static Label Heading(string text) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", 22, FontStyle.Bold) };
    private static FlowLayoutPanel Toolbar(params Control[] controls)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 5, 0, 0) };
        panel.Controls.AddRange(controls);
        return panel;
    }
    private static TableLayoutPanel CreateLayout(params int[] heights)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), ColumnCount = 1, RowCount = heights.Length };
        foreach (int height in heights) panel.RowStyles.Add(new RowStyle(height < 0 ? SizeType.Percent : SizeType.Absolute, height < 0 ? 100 : height));
        return panel;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed)
        {
            disposed = true;
            input.Dispose();
            output?.Dispose();
        }
        base.Dispose(disposing);
    }
}
