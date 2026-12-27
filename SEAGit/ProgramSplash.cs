using System.Diagnostics;

namespace SEAGit;

/// <summary>
/// The splash screen with the softwareplus.ai band (Ron, 2026-12-27): shown for at least three seconds when the program is
/// started by itself, never when a file or a partner program's link opened it. The picture is drawn by
/// docs\program-splash\make_program_splash.py in the portfolio folder. The WinForms model; Gamify+ has the WPF one.
/// It has its own thread, so it is drawn while the main window is still being made.
/// </summary>
internal sealed class ProgramSplash
{
    /// <summary>The shortest time the picture is on the screen (Ron, 2026-12-27).</summary>
    private static readonly TimeSpan Shortest = TimeSpan.FromSeconds(3);

    private readonly Stopwatch _shown = Stopwatch.StartNew();
    private readonly Form _form;

    private ProgramSplash(Form form) => _form = form;

    /// <summary>Shows the picture. Null when it cannot be shown: the program then starts without a splash.</summary>
    public static ProgramSplash? Show(string resource)
    {
        byte[] picture;
        using (Stream? stream = typeof(ProgramSplash).Assembly.GetManifestResourceStream(resource))
        {
            if (stream is null) return null;
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            picture = copy.ToArray();
        }

        Form? form = null;
        using var drawn = new ManualResetEvent(false);
        var thread = new Thread(() =>
        {
            try
            {
                using var bytes = new MemoryStream(picture);
                using var image = new Bitmap(bytes);
                using var splash = new Form
                {
                    FormBorderStyle = FormBorderStyle.None,
                    AutoScaleMode = AutoScaleMode.None,
                    StartPosition = FormStartPosition.CenterScreen,
                    ShowInTaskbar = false,
                    ClientSize = image.Size,
                    BackgroundImage = image,
                    BackgroundImageLayout = ImageLayout.Zoom,
                    AccessibleName = "Starting",
                };
                splash.Shown += (_, _) => { splash.Update(); form = splash; drawn.Set(); };
                Application.Run(splash);
            }
            catch (Exception ex) when (ex is ArgumentException or System.ComponentModel.Win32Exception or ObjectDisposedException)
            {
                // No picture is not a reason to stop the program.
            }
        }) { IsBackground = true, Name = "Splash" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return drawn.WaitOne(TimeSpan.FromSeconds(2)) && form is not null ? new ProgramSplash(form) : null;
    }

    /// <summary>Waits for what is left of the three seconds, then takes the picture away as <paramref name="main"/> appears.</summary>
    public void StayUntil(Form main)
    {
        ArgumentNullException.ThrowIfNull(main);
        TimeSpan left = Shortest - _shown.Elapsed;
        if (left > TimeSpan.Zero) Thread.Sleep(left);

        // Posted rather than on Shown, so the picture is gone before any message the main window shows as it opens.
        if (main.IsHandleCreated) main.BeginInvoke(() => Leave(main));
        else main.HandleCreated += Created;

        void Created(object? sender, EventArgs e)
        {
            main.HandleCreated -= Created;
            main.BeginInvoke(() => Leave(main));
        }
    }

    private void Leave(Form main)
    {
        Close();
        main.Activate();
    }

    /// <summary>Takes the picture away now, for a start that failed.</summary>
    public void Close()
    {
        try { _form.BeginInvoke(_form.Close); }
        catch (InvalidOperationException) { /* already gone */ }
    }
}
