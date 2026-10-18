using System.Text.Json.Serialization;

namespace InstalingBot;

[JsonSerializable(typeof(Config))]
public sealed partial class AppSerializerContext : JsonSerializerContext;
