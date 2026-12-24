using System.Formats.Tar;
using System.IO.Compression;

// Puts one program into a .tar.gz, marked executable. For package.bat: Windows files have
// no executable bit for tar to take over.
if (args.Length != 3) {
	Console.Error.WriteLine("usage: PackTarball <input file> <name in the archive> <output .tar.gz>");
	return 1;
}

using var input = File.OpenRead(args[0]);
using var output = File.Create(args[2]);
using var gzip = new GZipStream(output, CompressionLevel.SmallestSize);
using var tar = new TarWriter(gzip);

tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, args[1]) {
	DataStream = input,
	Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
	       | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
	       | UnixFileMode.OtherRead | UnixFileMode.OtherExecute
});
return 0;
