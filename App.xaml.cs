using Generator_sprawdzianów.Services;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace Generator_sprawdzianów
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // -------------------------------
            // FONTY (Twoje ustawienia)
            // -------------------------------
            QuestPDF.Settings.License = LicenseType.Community;

            var fontPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Fonts",
                "Inter-ExtraLight.ttf");

            using var stream = File.OpenRead(fontPath);
            FontManager.RegisterFont(stream);

            GlobalFontSettings.FontResolver = CustomFontResolver.Instance;
            GlobalFontSettings.DefaultFontEncoding = PdfFontEncoding.Unicode;

            // -------------------------------
            // SKRÓT CTRL+SHIFT+SPACJA → NBSP
            // -------------------------------
            EventManager.RegisterClassHandler(typeof(TextBox),
                UIElement.PreviewKeyDownEvent,
                new KeyEventHandler(HandleNbspShortcut));

            EventManager.RegisterClassHandler(typeof(RichTextBox),
                UIElement.PreviewKeyDownEvent,
                new KeyEventHandler(HandleNbspShortcut));
        }

        private void HandleNbspShortcut(object sender, KeyEventArgs e)
        {
            // Ctrl + Shift + Space
            if (e.Key == Key.Space &&
                Keyboard.Modifiers.HasFlag(ModifierKeys.Control) &&
                Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                const string nbsp = "\u00A0";

                if (sender is TextBox tb)
                {
                    int pos = tb.CaretIndex;
                    tb.Text = tb.Text.Insert(pos, nbsp);
                    tb.CaretIndex = pos + 1;
                    e.Handled = true;
                }
                else if (sender is RichTextBox rtb)
                {
                    rtb.CaretPosition.InsertTextInRun(nbsp);
                    e.Handled = true;
                }
            }
        }
    }
}
