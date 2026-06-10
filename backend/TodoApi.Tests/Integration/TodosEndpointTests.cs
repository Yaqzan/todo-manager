using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TodoApi.Contracts;
using TodoApi.Models;

namespace TodoApi.Tests.Integration;

public class TodosEndpointTests(TodoApiFactory factory) : IClassFixture<TodoApiFactory>
{
    // Mirror the API's wire format: camelCase properties and camelCase string enums.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly HttpClient _client = factory.CreateClient();

    // ------------------------------------------------------------------ Create

    [Fact]
    public async Task Post_ValidTodo_Returns201_WithLocationHeader()
    {
        var response = await _client.PostAsJsonAsync("/api/todos", new
        {
            title = "Integration-created todo",
            description = "Through the full pipeline",
            priority = "high",
            dueDate = "2026-07-01",
        }, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<TodoResponse>(Json);
        Assert.NotNull(created);
        Assert.Equal("Integration-created todo", created.Title);
        Assert.Equal(TodoPriority.High, created.Priority);
        Assert.Equal(new DateOnly(2026, 7, 1), created.DueDate);

        // The Location header must resolve to the new resource.
        Assert.NotNull(response.Headers.Location);
        var fetched = await _client.GetFromJsonAsync<TodoResponse>(response.Headers.Location, Json);
        Assert.Equal(created.Id, fetched!.Id);
    }

    [Fact]
    public async Task Post_EmptyTitle_Returns400_ValidationProblemDetails()
    {
        var response = await _client.PostAsJsonAsync("/api/todos", new { title = "" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = body.GetProperty("errors");
        Assert.True(
            errors.TryGetProperty("Title", out _) || errors.TryGetProperty("title", out _),
            $"expected a Title validation error, got: {errors}");
    }

    [Fact]
    public async Task Post_TitleOverMaxLength_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/todos",
            new { title = new string('x', 201) }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ------------------------------------------------------------------ Read

    [Fact]
    public async Task Get_UnknownId_Returns404_AsProblemJson()
    {
        var response = await _client.GetAsync($"/api/todos/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_List_FiltersSearchesAndPaginates()
    {
        // Unique tag isolates this test's data from anything else in the shared database.
        var tag = Guid.NewGuid().ToString("N");

        for (var i = 1; i <= 3; i++)
        {
            await CreateAsync($"{tag} pending {i}", "pending");
        }
        await CreateAsync($"{tag} completed", "completed");

        var page = await _client.GetFromJsonAsync<PagedResult<TodoResponse>>(
            $"/api/todos?search={tag}&status=pending&pageSize=2&page=2", Json);

        Assert.NotNull(page);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Single(page.Items);
        Assert.All(page.Items, t => Assert.Equal(TodoStatus.Pending, t.Status));
    }

    [Fact]
    public async Task Get_List_PageSizeOverLimit_Returns400()
    {
        var response = await _client.GetAsync("/api/todos?pageSize=1000");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Enums_AreSerializedAsCamelCaseStrings()
    {
        var created = await CreateAsync("enum serialization check", "inProgress");

        var raw = await _client.GetStringAsync($"/api/todos/{created.Id}");

        Assert.Contains("\"inProgress\"", raw);
        Assert.DoesNotContain("\"Status\":1", raw, StringComparison.OrdinalIgnoreCase);
    }

    // ------------------------------------------------------------------ Update

    [Fact]
    public async Task Put_TransitionToCompleted_StampsCompletedAt()
    {
        var created = await CreateAsync("complete me", "pending");

        var response = await _client.PutAsJsonAsync($"/api/todos/{created.Id}", new
        {
            title = "complete me",
            description = (string?)null,
            status = "completed",
            priority = "medium",
            dueDate = (string?)null,
        }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<TodoResponse>(Json);
        Assert.NotNull(updated);
        Assert.Equal(TodoStatus.Completed, updated.Status);
        Assert.NotNull(updated.CompletedAt);
    }

    [Fact]
    public async Task Put_UnknownId_Returns404()
    {
        var response = await _client.PutAsJsonAsync($"/api/todos/{Guid.NewGuid()}", new
        {
            title = "ghost",
            description = (string?)null,
            status = "pending",
            priority = "low",
            dueDate = (string?)null,
        }, Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ------------------------------------------------------------------ Delete

    [Fact]
    public async Task Delete_RemovesTodo_ThenSubsequentCallsReturn404()
    {
        var created = await CreateAsync("delete me", "pending");

        var first = await _client.DeleteAsync($"/api/todos/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);

        var get = await _client.GetAsync($"/api/todos/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);

        var second = await _client.DeleteAsync($"/api/todos/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    // ------------------------------------------------------------------ Health

    [Fact]
    public async Task Health_Returns200()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    private async Task<TodoResponse> CreateAsync(string title, string status)
    {
        var response = await _client.PostAsJsonAsync("/api/todos", new { title, status }, Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TodoResponse>(Json))!;
    }
}
