using System.Text.Json.Serialization;

namespace DeltaPatcherCLI;

[JsonSerializable(typeof(List<string>))]
internal partial class ScriptListContext : JsonSerializerContext;
