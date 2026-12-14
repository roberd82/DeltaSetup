using SharpCompress.Archives.SevenZip;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace DeltaSetup.Core;

public readonly record struct ExtractProgress(string EntryPath, int Done, int Total);

public sealed class ExtractException(string message, Exception? inner) : Exception(message, inner);

public static class ArchiveExtractor {
    public static Task ExtractAsync(string archivePath, string destinationDir,
                                    IProgress<ExtractProgress>? progress, CancellationToken ct) {
        return Task.Run(() => Extract(archivePath, destinationDir, progress, ct), ct);
    }

    private static void Extract(string archivePath, string destinationDir,
                                IProgress<ExtractProgress>? progress, CancellationToken ct) {
        if (!File.Exists(archivePath)) {
            throw new FileNotFoundException("Archive not found.", archivePath);
        }

        // SharpCompress refuses to extract into a folder that doesn't exist.
        Directory.CreateDirectory(destinationDir);

        try {
            using var archive = SevenZipArchive.OpenArchive(archivePath, ReaderOptions.ForFilePath);
            var total = archive.Entries.Count(entry => !entry.IsDirectory);
            var done = 0;
            var options = new ExtractionOptions { ExtractFullPath = true, Overwrite = true, CheckCrc = true };

            // Reading entries in order is what keeps solid 7z archives fast.
            using var reader = archive.ExtractAllEntries();

            while (reader.MoveToNextEntry()) {
                ct.ThrowIfCancellationRequested();

                if (reader.Entry.IsDirectory) {
                    continue;
                }

                progress?.Report(new ExtractProgress(reader.Entry.Key ?? "", done, total));
                reader.WriteEntryToDirectory(destinationDir, options);
                done++;
            }

            progress?.Report(new ExtractProgress("", done, total));
        } catch (Exception ex) when (ex is not OperationCanceledException) {
            throw new ExtractException($"Failed to extract {Path.GetFileName(archivePath)}.", ex);
        }
    }
}
