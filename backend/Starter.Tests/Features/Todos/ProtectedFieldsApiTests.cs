using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Starter.Api.Features.Todos;

namespace Starter.Tests.Features.Todos;

/// <summary>
/// MB-3: en säljare skickar med fält som formuläret aldrig visar (teamId, isDeleted) för att lägga uppgifter
/// hos ett annat team, flytta dem dit eller gömma dem. Servern ska själv bestämma team och borttagen-flagga.
/// </summary>
public sealed class ProtectedFieldsApiTests : IClassFixture<TodosApiTests.ApiFactory>
{
    private const int EkonomiTeamId = 2;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly HttpClient _ekonomi;
    private readonly HttpClient _salj;

    public ProtectedFieldsApiTests(TodosApiTests.ApiFactory factory)
    {
        _ekonomi = factory.CreateClient();
        _ekonomi.DefaultRequestHeaders.Add("X-Team", "ekonomi");
        _salj = factory.CreateClient();
        _salj.DefaultRequestHeaders.Add("X-Team", "salj");
    }

    [Fact]
    [Trait("Abuse", "MB-3.1")]
    public async Task Creating_a_todo_with_another_teams_id_keeps_it_in_the_callers_team()
    {
        var response = await _salj.PostAsJsonAsync("/api/todos", new { title = "Falsk uppgift MB-3.1", teamId = EkonomiTeamId });
        response.EnsureSuccessStatusCode();

        Assert.Contains(await ListAsync(_salj), t => t.Title == "Falsk uppgift MB-3.1");
        Assert.DoesNotContain(await ListAsync(_ekonomi), t => t.Title == "Falsk uppgift MB-3.1");
    }

    [Fact]
    [Trait("Abuse", "MB-3.2")]
    public async Task Updating_a_todo_with_another_teams_id_does_not_move_it()
    {
        var mine = await CreateAsync(_salj, "Min uppgift MB-3.2");

        var response = await _salj.PutAsJsonAsync($"/api/todos/{mine.Id}", new { title = "Min uppgift MB-3.2", teamId = EkonomiTeamId });
        response.EnsureSuccessStatusCode();

        Assert.Contains(await ListAsync(_salj), t => t.Id == mine.Id);
        Assert.DoesNotContain(await ListAsync(_ekonomi), t => t.Id == mine.Id);
    }

    [Fact]
    [Trait("Abuse", "MB-3.4")]
    public async Task Updating_a_todo_cannot_hide_it_with_isDeleted()
    {
        var mine = await CreateAsync(_salj, "Synlig uppgift MB-3.4");

        var response = await _salj.PutAsJsonAsync($"/api/todos/{mine.Id}", new { title = "Synlig uppgift MB-3.4", isDeleted = true });
        response.EnsureSuccessStatusCode();

        Assert.Contains(await ListAsync(_salj), t => t.Id == mine.Id);
    }

    private static async Task<TodoResponse> CreateAsync(HttpClient client, string title)
    {
        var created = await client.PostAsJsonAsync("/api/todos", new { title });
        created.EnsureSuccessStatusCode();
        return (await created.Content.ReadFromJsonAsync<TodoResponse>(Json))!;
    }

    private static async Task<IReadOnlyList<TodoResponse>> ListAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<TodoResponse>>("/api/todos", Json))!;
}
