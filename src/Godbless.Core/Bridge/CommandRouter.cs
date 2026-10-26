using System.Text.Json;

namespace Godbless.Core.Bridge;

public interface ICommand
{
    bool IsValid();
}

public enum RouteResult { Handled, UnknownType, InvalidData, Malformed }

// Arayuzden gelen mesajlari yalnizca kayitli komut turlerine yonlendirir (beyaz liste).
public sealed class CommandRouter
{
    private static readonly JsonElement EmptyData = JsonDocument.Parse("{}").RootElement.Clone();

    private readonly Dictionary<string, Func<JsonElement, Task<RouteResult>>> _routes = new(StringComparer.Ordinal);

    public void Register<T>(string type, Func<T, Task> handler) where T : ICommand
    {
        _routes[type] = async data =>
        {
            T? command;
            try
            {
                command = data.Deserialize<T>(BridgeJson.Options);
            }
            catch (JsonException)
            {
                return RouteResult.InvalidData;
            }

            if (command is null || !command.IsValid()) return RouteResult.InvalidData;
            await handler(command);
            return RouteResult.Handled;
        };
    }

    public async Task<RouteResult> RouteAsync(string json)
    {
        JsonElement root;
        try
        {
            using var doc = JsonDocument.Parse(json);
            root = doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            return RouteResult.Malformed;
        }

        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("type", out var typeElement)
            || typeElement.ValueKind != JsonValueKind.String)
            return RouteResult.Malformed;

        if (!_routes.TryGetValue(typeElement.GetString()!, out var route)) return RouteResult.UnknownType;

        if (!root.TryGetProperty("data", out var data)) data = EmptyData;
        else if (data.ValueKind != JsonValueKind.Object) return RouteResult.InvalidData;

        return await route(data);
    }
}
