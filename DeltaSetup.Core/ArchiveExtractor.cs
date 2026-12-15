using SharpCompress.Archives;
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
            var options = new ExtractionOptions { ExtractFullPath = true, Overwrite = true, CheckCrc = true };

            if (ArchiveFormats.IsTar(archivePath)) {
                ExtractStreamed(archivePath, destinationDir, options, progress, ct);
            } else {
                ExtractArchive(archivePath, destinationDir, options, progress, ct);
            }
        } catch (Exception ex) when (ex is not OperationCanceledException) {
            throw new ExtractException($"Failed to extract {Path.GetFileName(archivePath)}.", ex);
        }
    }

    // 7z, zip and rar: the entry list is known upfront, so progress has a total.
    private static void ExtractArchive(string archivePath, string destinationDir, ExtractionOptions options,
                                       IProgress<ExtractProgress>? progress, CancellationToken ct) {
        using var archive = ArchiveFactory.OpenArchive(archivePath, ReaderOptions.ForFilePath);
        var total = archive.Entries.Count(entry => !entry.IsDirectory);
        var done = 0;

        if (archive.Type == ArchiveType.SevenZip || archive.IsSolid) {
            // Reading entries in order is what keeps solid archives fast.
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
        } else {
            foreach (var entry in archive.Entries.Where(entry => !entry.IsDirectory)) {
                ct.ThrowIfCancellationRequested();
                progress?.Report(new ExtractProgress(entry.Key ?? "", done, total));
                entry.WriteToDirectory(destinationDir, options);
                done++;
            }
        }

        progress?.Report(new ExtractProgress("", done, total));
    }

    // tar and compressed tars: read front to back; the total isn't known until the end.
    private static void ExtractStreamed(string archivePath, string destinationDir, ExtractionOptions options,
                                        IProgress<ExtractProgress>? progress, CancellationToken ct) {
        using var stream = File.OpenRead(archivePath);
        using var reader = ReaderFactory.OpenReader(stream);
        var done = 0;

        while (reader.MoveToNextEntry()) {
            ct.ThrowIfCancellationRequested();

            if (reader.Entry.IsDirectory) {
                continue;
            }

            progress?.Report(new ExtractProgress(reader.Entry.Key ?? "", done, 0));
            reader.WriteEntryToDirectory(destinationDir, options);
            done++;
        }

        progress?.Report(new ExtractProgress("", done, done));
    }
}
