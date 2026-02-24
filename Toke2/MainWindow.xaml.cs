using System.Windows;
using System.Windows.Input;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;
using ICSharpCode.AvalonEdit.Folding;
using ICSharpCode.AvalonEdit.Search;
using System.Xml;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace Toke2;

public partial class MainWindow : Window
{
    private const double DefaultFontSize = 16.0;
    private const double MinFontSize = 8.0;
    private const double MaxFontSize = 72.0;
    private const double FontSizeStep = 2.0;

    private FoldingManager? _headerFoldingManager;
    private FoldingManager? _payloadFoldingManager;
    private BraceFoldingStrategy _foldingStrategy = new();
    
    private IntPtr _clipboardListenerHandle = IntPtr.Zero;
    private bool _isMonitoringClipboard = false;
    private string? _lastClipboardContent = null;
    private HwndSource? _hwndSource = null;

    // P/Invoke declarations
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

    private const int WM_CLIPBOARDUPDATE = 0x031D;

    public MainWindow()
    {
        InitializeComponent();
        try
        {
            SetupSyntaxHighlighting();
            SetupFolding();
            SetupKeyboardShortcuts();
            if (HeaderEditor != null) HeaderEditor.FontSize = DefaultFontSize;
            if (PayloadEditor != null) PayloadEditor.FontSize = DefaultFontSize;
            if (SignatureEditor != null) SignatureEditor.FontSize = DefaultFontSize;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error initializing MainWindow: {ex.Message}", "Initialization Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SetupFolding()
    {
        try
        {
            if (HeaderEditor?.TextArea != null)
                _headerFoldingManager = FoldingManager.Install(HeaderEditor.TextArea);
            if (PayloadEditor?.TextArea != null)
                _payloadFoldingManager = FoldingManager.Install(PayloadEditor.TextArea);
        }
        catch
        {
            // Folding setup failed, continue without folding
        }
    }

    private void UpdateFoldings()
    {
        try
        {
            if (_headerFoldingManager != null && !string.IsNullOrEmpty(HeaderEditor.Text))
                _foldingStrategy.UpdateFoldings(_headerFoldingManager, HeaderEditor.Document);
                
            if (_payloadFoldingManager != null && !string.IsNullOrEmpty(PayloadEditor.Text))
                _foldingStrategy.UpdateFoldings(_payloadFoldingManager, PayloadEditor.Document);
        }
        catch
        {
            // Silently fail if folding update encounters an error
        }
    }

    private void SetupSyntaxHighlighting()
    {
        try
        {
            using var stream = System.Reflection.Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("Toke2.JsonSyntaxHighlighting.xshd");
            
            if (stream != null)
            {
                using var reader = new XmlTextReader(stream);
                var highlighting = HighlightingLoader.Load(reader, HighlightingManager.Instance);
                HeaderEditor.SyntaxHighlighting = highlighting;
                PayloadEditor.SyntaxHighlighting = highlighting;
            }
        }
        catch
        {
        }
    }

    private void SetupKeyboardShortcuts()
    {
        var increaseFontCommand = new RoutedCommand();
        increaseFontCommand.InputGestures.Add(new KeyGesture(Key.OemPlus, ModifierKeys.Control));
        increaseFontCommand.InputGestures.Add(new KeyGesture(Key.Add, ModifierKeys.Control));
        CommandBindings.Add(new CommandBinding(increaseFontCommand, (_, _) => IncreaseFontSize()));

        var decreaseFontCommand = new RoutedCommand();
        decreaseFontCommand.InputGestures.Add(new KeyGesture(Key.OemMinus, ModifierKeys.Control));
        decreaseFontCommand.InputGestures.Add(new KeyGesture(Key.Subtract, ModifierKeys.Control));
        CommandBindings.Add(new CommandBinding(decreaseFontCommand, (_, _) => DecreaseFontSize()));

        var searchCommand = new RoutedCommand();
        searchCommand.InputGestures.Add(new KeyGesture(Key.F, ModifierKeys.Control));
        CommandBindings.Add(new CommandBinding(searchCommand, (_, _) => OpenFindDialog()));

        var reformatCommand = new RoutedCommand();
        reformatCommand.InputGestures.Add(new KeyGesture(Key.R, ModifierKeys.Control));
        CommandBindings.Add(new CommandBinding(reformatCommand, (_, _) => ReformatPayload()));
    }

    private void IncreaseFontSize()
    {
        var newSize = HeaderEditor.FontSize + FontSizeStep;
        if (newSize <= MaxFontSize)
        {
            HeaderEditor.FontSize = newSize;
            PayloadEditor.FontSize = newSize;
            SignatureEditor.FontSize = newSize;
        }
    }

    private void DecreaseFontSize()
    {
        var newSize = HeaderEditor.FontSize - FontSizeStep;
        if (newSize >= MinFontSize)
        {
            HeaderEditor.FontSize = newSize;
            PayloadEditor.FontSize = newSize;
            SignatureEditor.FontSize = newSize;
        }
    }

    private void ReformatPayload()
    {
        if (string.IsNullOrWhiteSpace(PayloadEditor.Text))
            return;

        try
        {
            var formatted = JwtDecoder.FormatJsonString(PayloadEditor.Text);
            PayloadEditor.Text = formatted;
            UpdateFoldings();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error formatting JSON: {ex.Message}", "Formatting Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenFindDialog()
    {
        PayloadEditor.Focus();
        ICSharpCode.AvalonEdit.Search.SearchPanel.Install(PayloadEditor.TextArea);
    }

    private void PasteButton_OnClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (Clipboard.ContainsText())
            {
                var token = Clipboard.GetText();
                DecodeAndDisplayToken(token);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}\n\n{ex.StackTrace}", "Error Decoding Token", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DecodeAndDisplayToken(string token)
    {
        try
        {
            var normalizedToken = NormalizeToken(token);
            if (string.IsNullOrWhiteSpace(normalizedToken))
            {
                ClearDisplay();
                return;
            }

            var decoded = JwtDecoder.DecodeToken(normalizedToken);
            
            if (decoded != null)
            {
                if (HeaderEditor != null) HeaderEditor.Text = decoded.Header;
                if (PayloadEditor != null) PayloadEditor.Text = decoded.Payload;
                if (SignatureEditor != null) SignatureEditor.Text = decoded.Signature;
                UpdateFoldings();
            }
            else
            {
                ClearDisplay();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error decoding token: {ex.Message}", "Decoding Error", MessageBoxButton.OK, MessageBoxImage.Error);
            ClearDisplay();
        }
    }

    private string NormalizeToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return string.Empty;

        var trimmed = token.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"')
            trimmed = trimmed[1..^1];

        return trimmed
            .Replace("\n", "")
            .Replace("\r", "")
            .Replace("\t", "")
            .Replace(" ", "");
    }

    private void ClearDisplay()
    {
        if (HeaderEditor != null) HeaderEditor.Text = string.Empty;
        if (PayloadEditor != null) PayloadEditor.Text = string.Empty;
        if (SignatureEditor != null) SignatureEditor.Text = string.Empty;
    }

    private bool IsValidJwtToken(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        try
        {
            // JWT tokens have format: header.payload.signature
            // Trim whitespace and handle multiline tokens
            var cleanedText = text.Trim().Replace("\n", "").Replace("\r", "").Replace(" ", "");
            var parts = cleanedText.Split('.');
            
            // Must have exactly 3 parts
            if (parts.Length != 3)
                return false;
            
            // Each part must have content
            if (parts.Any(p => string.IsNullOrWhiteSpace(p)))
                return false;
            
            // Try to decode the parts to verify they're valid base64
            try
            {
                Convert.FromBase64String(parts[0]); // header
                Convert.FromBase64String(parts[1]); // payload
                // Don't check signature as it might be different format
            }
            catch
            {
                // If base64 decode fails, still consider it a JWT based on format
                // Some signatures might be in different formats
            }
            
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void AutoMonitorToggle_Checked(object sender, RoutedEventArgs e)
    {
        try
        {
            _isMonitoringClipboard = true;
            if (AutoMonitorToggle != null)
                AutoMonitorToggle.Content = "ON";
            
            // Ensure window is fully loaded before getting handle
            if (!this.IsLoaded)
            {
                this.Loaded += (s, args) => SetupClipboardListener();
            }
            else
            {
                SetupClipboardListener();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error starting clipboard monitoring: {ex.Message}", "Clipboard Monitoring Error", MessageBoxButton.OK, MessageBoxImage.Error);
            _isMonitoringClipboard = false;
            if (AutoMonitorToggle != null)
                AutoMonitorToggle.Content = "OFF";
            AutoMonitorToggle.IsChecked = false;
        }
    }

    private void AutoMonitorToggle_Unchecked(object sender, RoutedEventArgs e)
    {
        try
        {
            _isMonitoringClipboard = false;
            if (AutoMonitorToggle != null)
                AutoMonitorToggle.Content = "OFF";
            
            RemoveClipboardListener();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error stopping clipboard monitoring: {ex.Message}", "Clipboard Monitoring Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SetupClipboardListener()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
            {
                System.Diagnostics.Debug.WriteLine("Window handle is zero, cannot setup clipboard listener");
                return;
            }

            _clipboardListenerHandle = hwnd;
            
            // Use P/Invoke to add clipboard format listener
            bool success = AddClipboardFormatListener(hwnd);
            if (!success)
            {
                int errorCode = Marshal.GetLastWin32Error();
                System.Diagnostics.Debug.WriteLine($"AddClipboardFormatListener failed with error code: {errorCode}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Clipboard listener registered successfully");
            }

            // Also setup the HwndSource hook for additional reliability
            _hwndSource = HwndSource.FromHwnd(hwnd);
            if (_hwndSource != null)
            {
                _hwndSource.AddHook(ClipboardWndProc);
                System.Diagnostics.Debug.WriteLine("HwndSource hook added successfully");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Setup clipboard listener error: {ex.Message}");
        }
    }

    private void RemoveClipboardListener()
    {
        try
        {
            if (_hwndSource != null)
            {
                _hwndSource.RemoveHook(ClipboardWndProc);
                _hwndSource = null;
            }

            if (_clipboardListenerHandle != IntPtr.Zero)
            {
                RemoveClipboardFormatListener(_clipboardListenerHandle);
                _clipboardListenerHandle = IntPtr.Zero;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Remove clipboard listener error: {ex.Message}");
        }
    }

    private IntPtr ClipboardWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_CLIPBOARDUPDATE && _isMonitoringClipboard)
        {
            System.Diagnostics.Debug.WriteLine("Clipboard update detected");
            
            try
            {
                if (Clipboard.ContainsText())
                {
                    var clipboardText = Clipboard.GetText();
                    System.Diagnostics.Debug.WriteLine($"Clipboard text length: {clipboardText?.Length}");
                    
                    if (clipboardText == null)
                        return IntPtr.Zero;
                    
                    // Clean the text for comparison (remove whitespace)
                    var cleanedText = clipboardText.Trim().Replace("\n", "").Replace("\r", "").Replace(" ", "");
                    
                    System.Diagnostics.Debug.WriteLine($"Cleaned text length: {cleanedText.Length}");
                    System.Diagnostics.Debug.WriteLine($"Last clipboard content: {_lastClipboardContent?.Length ?? 0}");

                    // Always process clipboard updates (even if content is unchanged)
                    _lastClipboardContent = cleanedText;
                    
                    System.Diagnostics.Debug.WriteLine("Validating JWT...");
                    
                    // Only auto-decode if it looks like a JWT token
                    if (IsValidJwtToken(clipboardText))
                    {
                        System.Diagnostics.Debug.WriteLine("Valid JWT detected, decoding...");
                        // Pass the original text for decoding, not the cleaned version
                        Dispatcher.Invoke(() => DecodeAndDisplayToken(clipboardText));
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine("Not a valid JWT token");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("Clipboard does not contain text");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Clipboard monitoring error: {ex.Message}");
            }
        }

        return IntPtr.Zero;
    }
}


