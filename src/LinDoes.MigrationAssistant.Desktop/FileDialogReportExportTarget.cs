using System.IO;
using System.Text;
using System.Windows;
using LinDoes.MigrationAssistant.Application;

namespace LinDoes.MigrationAssistant.Desktop;

/// <summary>
/// Writes an exported report only to a location the user explicitly chooses in the Windows save dialog.
/// </summary>
internal sealed class FileDialogReportExportTarget : IReportExportTarget
{
    public ReportExportOutcome Save(string suggestedFileName, string content)
    {
        Microsoft.Win32.SaveFileDialog dialog = new()
        {
            FileName = suggestedFileName,
            DefaultExt = ".md",
            AddExtension = true,
            Filter = "Markdown report (*.md)|*.md",
            OverwritePrompt = true,
            Title = "Export LinDoes report"
        };

        Window? owner = System.Windows.Application.Current?.MainWindow;
        bool? accepted = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        if (accepted != true)
        {
            return ReportExportOutcome.Cancelled;
        }

        try
        {
            File.WriteAllText(dialog.FileName, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return ReportExportOutcome.Saved;
        }
        catch (IOException)
        {
            return ReportExportOutcome.Failed;
        }
        catch (UnauthorizedAccessException)
        {
            return ReportExportOutcome.Failed;
        }
    }
}
