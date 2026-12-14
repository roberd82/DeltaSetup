using System;
using System.IO;
using System.IO.Compression;

if (args.Length != 2) {
	Console.Error.WriteLine("usage: PackPatcher <input exe> <output .br>");
	return 1;
}

using var input = File.OpenRead(args[0]);
using var output = File.Create(args[1]);
using var brotli = new BrotliStream(output, CompressionLevel.SmallestSize);
input.CopyTo(brotli);
return 0;