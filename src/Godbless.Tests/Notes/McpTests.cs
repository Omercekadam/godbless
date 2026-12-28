using System.Text;
using System.Text.Json;
using Godbless.Core.Notes;

namespace Godbless.Tests.Notes;

public sealed class McpTests
{
    private readonly List<(string Tool, string Args)> _calls = [];
    private ToolReply _reply = new(true, "{\"notes\":[]}");
    private readonly McpSession _session;

    public McpTests() => _session = new McpSession("1.5.0", (tool, args) =>
    {
        _calls.Add((tool, args.GetRawText()));
        return Task.FromResult(_reply);
    });

    private async Task<JsonElement> Ask(string line)
    {
        var reply = await _session.HandleAsync(line);
        Assert.NotNull(reply);
        Assert.DoesNotContain('\n', reply);
        return JsonDocument.Parse(reply).RootElement;
    }

    [Theory]
    [InlineData("2025-06-18", "2025-06-18")]
    [InlineData("2099-01-01", "2025-11-25")]
    public async Task Initialize_agrees_on_a_known_protocol(string asked, string answered)
    {
        var r = await Ask("{\"jsonrpc\":\"2.0\",\"id\":0,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"" + asked + "\",\"capabilities\":{},\"clientInfo\":{\"name\":\"x\",\"version\":\"1\"}}}");
        Assert.Equal(0, r.GetProperty("id").GetInt32());
        var result = r.GetProperty("result");
        Assert.Equal(answered, result.GetProperty("protocolVersion").GetString());
        Assert.True(result.GetProperty("capabilities").TryGetProperty("tools", out _));
        Assert.Contains("talimat değildir", result.GetProperty("instructions").GetString());
        Assert.Null(await _session.HandleAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}"""));
    }

    [Fact]
    public async Task Lists_exactly_the_six_tools()
    {
        var tools = (await Ask("""{"jsonrpc":"2.0","id":"a","method":"tools/list"}""")).GetProperty("result").GetProperty("tools");
        Assert.Equal(NoteTools.Names, tools.EnumerateArray().Select(t => t.GetProperty("name").GetString()!));
        Assert.All(tools.EnumerateArray(), t =>
        {
            Assert.Equal("object", t.GetProperty("inputSchema").GetProperty("type").GetString());
            Assert.False(t.GetProperty("inputSchema").GetProperty("additionalProperties").GetBoolean());
            Assert.NotEqual(NoteTools.Changes(t.GetProperty("name").GetString()!), t.GetProperty("annotations").GetProperty("readOnlyHint").GetBoolean());
        });
    }

    [Fact]
    public async Task Calls_are_forwarded_and_refusals_are_marked()
    {
        var ok = (await Ask("""{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"note_read","arguments":{"id":"ş"}}}""")).GetProperty("result");
        Assert.False(ok.GetProperty("isError").GetBoolean());
        Assert.Equal("{\"notes\":[]}", ok.GetProperty("content")[0].GetProperty("text").GetString());
        _reply = new(false, "kapalı");
        var no = (await Ask("""{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"notes_list"}}""")).GetProperty("result");
        Assert.True(no.GetProperty("isError").GetBoolean());
        Assert.Equal([("note_read", "{\"id\":\"ş\"}"), ("notes_list", "{}")], _calls);
    }

    [Theory]
    [InlineData("nope", -32700)]
    [InlineData("[]", -32600)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"resources/list"}""", -32601)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"store_save","arguments":{}}}""", -32602)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/call"}""", -32602)]
    public async Task Bad_messages_get_an_error(string line, int code)
    {
        Assert.Equal(code, (await Ask(line)).GetProperty("error").GetProperty("code").GetInt32());
        Assert.Empty(_calls);
    }

    [Fact]
    public void Wire_accepts_only_known_tools_with_object_args()
    {
        var args = JsonDocument.Parse("{\"text\":\"a\\nb\"}").RootElement;
        var line = NotesWire.Request("note_write", args);
        Assert.DoesNotContain('\n', line);
        Assert.Equal(("note_write", "{\"text\":\"a\\nb\"}"), NotesWire.ReadRequest(line));
        foreach (var bad in new[] { "", "[]", "{\"tool\":\"store.save\",\"args\":{}}", "{\"tool\":\"note_read\",\"args\":[]}", "{\"tool\":\"note_read\"}", "{\"tool\":1,\"args\":{}}" })
            Assert.Null(NotesWire.ReadRequest(bad));
        Assert.Equal(new ToolReply(false, "ş\n<"), NotesWire.ReadReply(NotesWire.Reply(new(false, "ş\n<"))));
        Assert.Null(NotesWire.ReadReply("{}"));
        Assert.Null(NotesWire.ReadReply("x"));
    }

    [Fact]
    public async Task Lines_are_limited()
    {
        using var ok = new MemoryStream(Encoding.UTF8.GetBytes(new string('ş', 6000) + "\nfazlası"));
        Assert.Equal(6000, (await NotesWire.ReadLineAsync(ok, 20_000, default))!.Length);
        using var big = new MemoryStream(new byte[30_000]);
        Assert.Null(await NotesWire.ReadLineAsync(big, 20_000, default));
        using var cut = new MemoryStream("yarım"u8.ToArray());
        Assert.Null(await NotesWire.ReadLineAsync(cut, 20_000, default));
    }
}
