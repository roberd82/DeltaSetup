namespace DeltaSetup.Core.Tests;

public class VdfReaderTests
{
	[Fact]
	public void ParsesKeyValue_AndUnescapesBackslashes()
	{
		var ok = VdfReader.TryParseLine("\t\t\"path\"\t\t\"D:\\\\SteamLibrary\"", out string key, out string value);

		Assert.True(ok);
		Assert.Equal("path", key);
		Assert.Equal(@"D:\SteamLibrary", value);
	}

	[Theory]
	[InlineData("{")]
	[InlineData("}")]
	[InlineData("")]
	[InlineData("\t\"apps\"")]
	public void NonKeyValueLines_AreRejected(string line)
	{
		Assert.False(VdfReader.TryParseLine(line, out _, out _));
	}
}